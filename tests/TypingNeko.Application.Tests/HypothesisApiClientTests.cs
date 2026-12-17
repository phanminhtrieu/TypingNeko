using System.Net;
using System.Text;
using TypingNeko.Infrastructure.Hypothesis;

namespace TypingNeko.Application.Tests;

public sealed class HypothesisApiClientTests
{
    [Fact]
    public async Task ProfileRequests_UsePerRequestBearerCredentialsWithoutSharedHeaderMutation()
    {
        var handler = new AuthorizationCaptureHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://hypothes.is/api/") };
        var client = new HypothesisApiClient(http);

        var firstUser = await client.GetAuthenticatedUserIdAsync("first-user-token");
        var secondUser = await client.GetAuthenticatedUserIdAsync("second-user-token");

        Assert.Equal("acct:first@example.org", firstUser);
        Assert.Equal("acct:second@example.org", secondUser);
        Assert.Equal(["first-user-token", "second-user-token"], handler.AuthorizationParameters);
        Assert.Null(http.DefaultRequestHeaders.Authorization);
    }

    private sealed class AuthorizationCaptureHandler : HttpMessageHandler
    {
        public List<string?> AuthorizationParameters { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            AuthorizationParameters.Add(request.Headers.Authorization?.Parameter);
            var userId = request.Headers.Authorization?.Parameter == "first-user-token"
                ? "acct:first@example.org"
                : "acct:second@example.org";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"{{\"userid\":\"{userId}\"}}", Encoding.UTF8, "application/json")
            });
        }
    }
}
