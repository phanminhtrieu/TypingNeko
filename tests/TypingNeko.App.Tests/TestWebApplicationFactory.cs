using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using TypingNeko.App.Authentication;
using TypingNeko.Application.Services;

namespace TypingNeko.App.Tests;

internal sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "TypingNeko.Tests", Guid.NewGuid().ToString("N"));

    public TestWebApplicationFactory()
    {
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(contentRoot);
        builder.UseEnvironment("Testing");
        builder.UseContentRoot(contentRoot);
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "test-client-id",
                ["Authentication:Google:ClientSecret"] = "test-client-secret"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthenticationHandler.TestScheme;
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.TestScheme;
                options.DefaultChallengeScheme = TestAuthenticationHandler.TestScheme;
                options.DefaultSignInScheme = TestAuthenticationHandler.TestScheme;
                options.DefaultSignOutScheme = TestAuthenticationHandler.TestScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.TestScheme,
                _ => { });
        });
    }
}

internal sealed class CookieAuthenticationWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "TypingNeko.CookieTests", Guid.NewGuid().ToString("N"));

    public CookieAuthenticationWebApplicationFactory()
    {
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(contentRoot);
        builder.UseEnvironment("Development");
        builder.UseContentRoot(contentRoot);
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "cookie-test-client-id",
                ["Authentication:Google:ClientSecret"] = "cookie-test-client-secret"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter, CookieIssuerStartupFilter>();
            services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
            {
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                    new OpenIdConnectConfiguration
                    {
                        Issuer = "https://accounts.google.test",
                        AuthorizationEndpoint = "https://accounts.google.test/o/oauth2/v2/auth",
                        TokenEndpoint = "https://accounts.google.test/token",
                        JwksUri = "https://accounts.google.test/keys"
                    });
            });
        });
    }
}

internal sealed class CookieIssuerStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            if (context.Request.Path != "/__test/signin")
            {
                await nextMiddleware();
                return;
            }

            var workspaces = context.RequestServices.GetRequiredService<GoogleWorkspaceService>();
            var countService = context.RequestServices.GetRequiredService<VocabularyCountService>();
            var countOptions = context.RequestServices.GetRequiredService<IOptions<RoomCountCookieOptions>>().Value;
            var subject = context.Request.Query["subject"].FirstOrDefault() ?? "cookie-test-subject";
            var email = $"{subject}@typingneko.test";
            var workspace = await workspaces.GetOrCreateAsync(subject, email, true, null);
            var claims = new List<Claim>
            {
                new("sub", subject),
                new("email", email),
                new("email_verified", "true"),
                new(ClaimTypes.Name, subject),
                new(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim, workspace.Id.ToString())
            };
            var activeCounts = await countService.GetAllActiveCountsAsync(workspace.Id);
            try
            {
                claims.Add(new Claim(
                    RoomVocabularyCountSnapshot.ClaimType,
                    new RoomVocabularyCountSnapshot(countOptions.Version, activeCounts)
                        .Encode(countOptions.MaximumProtectedCookieBytes)));
            }
            catch (InvalidOperationException)
            {
                // Oversized snapshots are intentionally omitted.
            }

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            var properties = new AuthenticationProperties
            {
                IsPersistent = true
            };
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
        });

        next(app);
    };
}

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string TestScheme = "Test";
    public const string UserHeader = "X-Test-Google-Subject";
    public const string EmailHeader = "X-Test-Google-Email";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var subject) || string.IsNullOrWhiteSpace(subject))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new("sub", subject.ToString()),
            new("email_verified", "true"),
            new(ClaimTypes.Name, subject.ToString())
        };
        if (Request.Headers.TryGetValue(EmailHeader, out var email) && !string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim("email", email.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, TestScheme));
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, TestScheme)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

}
