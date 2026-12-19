using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class SourcePageProvider(HttpClient httpClient, SourceSentenceExtractor extractor) : ISourcePageProvider
{
    private const int MaximumResponseBytes = 2 * 1024 * 1024;
    private static readonly TimeSpan PerSourceTimeout = TimeSpan.FromSeconds(5);
    private const int MaximumRedirects = 3;
    private static readonly SemaphoreSlim GlobalFetchSlots = new(8, 8);

    public async Task<SourceSentenceResult> ResolveSentenceAsync(
        Uri sourceUri,
        string exact,
        string? prefix,
        string? suffix,
        CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString("N");
        var results = await ResolveSentencesAsync([new SourceQuoteRequest(id, sourceUri, exact, prefix, suffix)], cancellationToken);
        return results.GetValueOrDefault(id, SourceSentenceResult.Unavailable);
    }

    public async Task<IReadOnlyDictionary<string, SourceSentenceResult>> ResolveSentencesAsync(
        IReadOnlyCollection<SourceQuoteRequest> requests,
        CancellationToken cancellationToken = default)
    {
        var results = new System.Collections.Concurrent.ConcurrentDictionary<string, SourceSentenceResult>(StringComparer.Ordinal);
        var validGroups = requests
            .Where(x => SourceUriPolicy.TryValidate(x.SourceUri) && !string.IsNullOrWhiteSpace(x.Exact))
            .GroupBy(x => CanonicalFetchUri(x.SourceUri), StringComparer.Ordinal)
            .ToArray();

        await Parallel.ForEachAsync(validGroups, new ParallelOptions
        {
            MaxDegreeOfParallelism = 4,
            CancellationToken = cancellationToken
        }, async (group, token) =>
        {
            try
            {
                var html = await FetchHtmlAsync(group.First().SourceUri, token);
                foreach (var request in group)
                {
                    results[request.AnnotationId] = html is null
                        ? SourceSentenceResult.Unavailable
                        : extractor.Extract(html, request.Exact, request.Prefix, request.Suffix);
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException or TaskCanceledException or SocketException)
            {
                foreach (var request in group) results[request.AnnotationId] = SourceSentenceResult.Unavailable;
            }
        });

        foreach (var request in requests)
            results.TryAdd(request.AnnotationId, SourceSentenceResult.Unavailable);
        return results;
    }

    private async Task<string?> FetchHtmlAsync(Uri sourceUri, CancellationToken cancellationToken)
    {
        await GlobalFetchSlots.WaitAsync(cancellationToken);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(PerSourceTimeout);
            var currentUri = sourceUri;
            for (var redirectCount = 0; ; redirectCount++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, currentUri)
                {
                    Version = HttpVersion.Version11,
                    VersionPolicy = HttpVersionPolicy.RequestVersionExact
                };
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xhtml+xml", 0.9));
                request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("identity"));
                request.Headers.UserAgent.ParseAdd("TypingNeko-Context/1.0");

                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                if (IsRedirect(response.StatusCode))
                {
                    if (redirectCount >= MaximumRedirects || response.Headers.Location is null) return null;
                    var destination = response.Headers.Location.IsAbsoluteUri
                        ? response.Headers.Location
                        : new Uri(currentUri, response.Headers.Location);
                    if (!SourceUriPolicy.TryValidate(destination) ||
                        (currentUri.Scheme == Uri.UriSchemeHttps && destination.Scheme == Uri.UriSchemeHttp)) return null;
                    currentUri = destination;
                    continue;
                }

                if (!response.IsSuccessStatusCode || !IsHtml(response.Content.Headers.ContentType?.MediaType) ||
                    HasNonIdentityContentEncoding(response.Content.Headers.ContentEncoding) ||
                    response.Content.Headers.ContentLength is > MaximumResponseBytes) return null;

                var bytes = await ReadLimitedAsync(response, timeout.Token);
                return bytes is null ? null : DecodeUtf8(bytes);
            }
        }
        finally
        {
            GlobalFetchSlots.Release();
        }
    }

    private static string CanonicalFetchUri(Uri uri)
    {
        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        return builder.Uri.AbsoluteUri;
    }

    private static async Task<byte[]?> ReadLimitedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        while (true)
        {
            var read = await stream.ReadAsync(chunk, cancellationToken);
            if (read == 0) break;
            if (buffer.Length + read > MaximumResponseBytes) return null;
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    private static string? DecodeUtf8(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static bool IsHtml(string? mediaType) =>
        string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase);

    private static bool HasNonIdentityContentEncoding(ICollection<string> encodings) =>
        encodings.Any(encoding => !string.Equals(encoding, "identity", StringComparison.OrdinalIgnoreCase));

    private static bool IsRedirect(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or HttpStatusCode.RedirectMethod or
            HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
}
