using System.Net;
using System.Net.Sockets;
using TypingNeko.Infrastructure.Hypothesis;

namespace TypingNeko.Application.Tests;

public sealed class SafeSourcePageFetcherTests
{
    [Theory]
    [InlineData("https://example.test/page", true)]
    [InlineData("http://example.test/page", true)]
    [InlineData("http://example.test:8080/page", false)]
    [InlineData("https://example.test:8443/page", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("https://user:pass@example.test/page", false)]
    [InlineData("//example.test/page", false)]
    public void SourceUriPolicyAllowsOnlyAbsoluteHttpAndHttpsOnDefaultPorts(string value, bool expected)
    {
        Assert.Equal(expected, SourceUriPolicy.TryValidate(value, out _));
    }

    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("1.1.1.1", true)]
    [InlineData("0.1.2.3", false)]
    [InlineData("10.2.3.4", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("127.0.0.1", false)]
    [InlineData("169.254.1.1", false)]
    [InlineData("172.20.1.2", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("192.0.2.1", false)]
    [InlineData("198.18.0.1", false)]
    [InlineData("198.51.100.1", false)]
    [InlineData("203.0.113.1", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("255.255.255.255", false)]
    [InlineData("2001:4860:4860::8888", true)]
    [InlineData("::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("fc00::1", false)]
    [InlineData("ff02::1", false)]
    [InlineData("2001:db8::1", false)]
    [InlineData("::ffff:127.0.0.1", false)]
    public void PublicAddressPolicyRejectsNonGlobalDestinations(string value, bool expected)
    {
        Assert.Equal(expected, SourceUriPolicy.IsPublicAddress(IPAddress.Parse(value)));
    }

    [Fact]
    public async Task RejectsMixedDnsAnswersToPreventRebindingToPrivateAddress()
    {
        var resolve = SourceContextTestFixtures.DnsAnswers(IPAddress.Parse("8.8.8.8"), IPAddress.Parse("10.0.0.4"));
        var answers = await resolve("mixed.example.test", CancellationToken.None);

        Assert.Throws<HttpRequestException>(() => SourceUriPolicy.ValidateResolvedAddresses(answers));
    }

    [Fact]
    public async Task RejectsRedirectToPrivateAddressWithoutFollowingIt()
    {
        var handler = new SourceContextTestHandler((_, _) => Task.FromResult(
            SourceContextTestFixtures.Redirect(new Uri("http://127.0.0.1/admin"))));
        using var client = new HttpClient(handler);
        var provider = new SourcePageProvider(client, new SourceSentenceExtractor());

        var result = await provider.ResolveSentenceAsync(
            new Uri("https://public.example.test/article"), "word", null, null);

        Assert.False(result.IsAvailable);
        Assert.Single(handler.RequestedUris);
    }

    [Fact]
    public async Task RejectsMoreThanThreeRedirects()
    {
        var redirectNumber = 0;
        var handler = new SourceContextTestHandler((request, _) => Task.FromResult(
            SourceContextTestFixtures.Redirect(new Uri(request.RequestUri!, $"step-{Interlocked.Increment(ref redirectNumber)}"))));
        using var client = new HttpClient(handler);
        var provider = new SourcePageProvider(client, new SourceSentenceExtractor());

        var result = await provider.ResolveSentenceAsync(
            new Uri("https://public.example.test/start"), "word", null, null);

        Assert.False(result.IsAvailable);
        Assert.Equal(4, handler.RequestedUris.Count);
    }

    [Fact]
    public async Task MapsSocketFailuresToUnavailableContext()
    {
        var handler = new SourceContextTestHandler((_, _) =>
            throw new SocketException((int)SocketError.HostNotFound));
        using var client = new HttpClient(handler);
        var provider = new SourcePageProvider(client, new SourceSentenceExtractor());

        var result = await provider.ResolveSentenceAsync(
            new Uri("https://public.example.test/article"), "word", null, null);

        Assert.False(result.IsAvailable);
    }

    [Fact]
    public async Task LimitsEachResolutionToFourConcurrentPageFetches()
    {
        var active = 0;
        var maximum = 0;
        var handler = new SourceContextTestHandler(async (_, cancellationToken) =>
        {
            var current = Interlocked.Increment(ref active);
            int seen;
            do
            {
                seen = maximum;
                if (current <= seen) break;
            } while (Interlocked.CompareExchange(ref maximum, current, seen) != seen);

            try
            {
                await Task.Delay(40, cancellationToken);
                return SourceContextTestFixtures.Html("<p>word here.</p>");
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        });
        using var client = new HttpClient(handler);
        var provider = new SourcePageProvider(client, new SourceSentenceExtractor());
        var requests = Enumerable.Range(0, 8)
            .Select(index => new SourceQuoteRequest(index.ToString(), new Uri($"https://site{index}.example.test/page"), "word", null, null))
            .ToArray();

        var results = await provider.ResolveSentencesAsync(requests);

        Assert.Equal(8, results.Count);
        Assert.InRange(maximum, 2, 4);
    }

    [Fact]
    public async Task RejectsOversizedResponseAndUnexpectedContentEncoding()
    {
        var oversizedHandler = new SourceContextTestHandler((_, _) => Task.FromResult(
            SourceContextTestFixtures.Html($"<p>{new string('a', 2 * 1024 * 1024)}</p>")));
        using var oversizedClient = new HttpClient(oversizedHandler);
        var oversized = await new SourcePageProvider(oversizedClient, new SourceSentenceExtractor())
            .ResolveSentenceAsync(new Uri("https://public.example.test/article"), "a", null, null);
        Assert.False(oversized.IsAvailable);

        var encodedHandler = new SourceContextTestHandler((_, _) =>
        {
            var response = SourceContextTestFixtures.Html("<p>word here.</p>");
            response.Content.Headers.ContentEncoding.Add("gzip");
            return Task.FromResult(response);
        });
        using var encodedClient = new HttpClient(encodedHandler);
        var encoded = await new SourcePageProvider(encodedClient, new SourceSentenceExtractor())
            .ResolveSentenceAsync(new Uri("https://public.example.test/article"), "word", null, null);
        Assert.False(encoded.IsAvailable);
    }
}
