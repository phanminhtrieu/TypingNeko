using System.Net;

namespace TypingNeko.Application.Tests;

internal sealed class SourceContextTestHandler(
    Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
{
    public List<Uri?> RequestedUris { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestedUris.Add(request.RequestUri);
        return await responder(request, cancellationToken);
    }
}

internal static class SourceContextTestFixtures
{
    public static Func<string, CancellationToken, ValueTask<IPAddress[]>> DnsAnswers(
        params IPAddress[] addresses)
    {
        return (_, _) => ValueTask.FromResult(addresses);
    }

    public static HttpResponseMessage Html(string html, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(html, System.Text.Encoding.UTF8, "text/html")
        };
    }

    public static HttpResponseMessage Redirect(Uri location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Redirect);
        response.Headers.Location = location;
        return response;
    }

    public static string Page(string body) => $"<!doctype html><html><head><title>Fixture</title></head><body>{body}</body></html>";
}
