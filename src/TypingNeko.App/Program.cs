using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Npgsql;
using TypingNeko.App.Authentication;
using TypingNeko.App.Components;
using TypingNeko.Application.Contracts;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto |
                               ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.Configure<HttpsRedirectionOptions>(options => options.HttpsPort = 443);

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var googleRedirectUri = builder.Configuration["Authentication:Google:RedirectUri"];
var rememberedSignInLifetime = TimeSpan.FromDays(30);
const string selectGoogleAccountCookieName = "TypingNeko.SelectGoogleAccount";
const string selectGoogleAccountPropertyName = "TypingNeko.SelectGoogleAccount";
var googleConfigured = !string.IsNullOrWhiteSpace(googleClientId) &&
                       !string.IsNullOrWhiteSpace(googleClientSecret);

if (builder.Environment.IsProduction() && !googleConfigured)
{
    throw new InvalidOperationException("Production requires Google OAuth client ID and client secret configuration.");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();

var authenticationBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = googleConfigured
        ? OpenIdConnectDefaults.AuthenticationScheme
        : CookieAuthenticationDefaults.AuthenticationScheme;
});

authenticationBuilder.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.Cookie.Name = "TypingNeko.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = rememberedSignInLifetime;
    options.SlidingExpiration = false;
    options.LoginPath = "/auth/login";
});

if (googleConfigured)
{
    authenticationBuilder.AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = "https://accounts.google.com";
        options.ClientId = googleClientId!;
        options.ClientSecret = googleClientSecret!;
        options.CallbackPath = "/signin-oidc";
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        options.UsePkce = true;
        options.SaveTokens = false;
        options.MapInboundClaims = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("email");
        options.Scope.Add("profile");
        options.TokenValidationParameters.NameClaimType = "name";
        options.Events.OnRedirectToIdentityProvider = context =>
        {
            if (context.Properties.Items.TryGetValue(selectGoogleAccountPropertyName, out var selectAccount) &&
                string.Equals(selectAccount, "true", StringComparison.Ordinal))
            {
                context.ProtocolMessage.Prompt = "select_account";
            }

            if (!string.IsNullOrWhiteSpace(googleRedirectUri))
            {
                context.ProtocolMessage.RedirectUri = googleRedirectUri;
            }

            return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(subject))
            {
                context.Fail("Google did not provide a stable account subject.");
                return;
            }

            var workspaces = context.HttpContext.RequestServices.GetRequiredService<GoogleWorkspaceService>();
            var counts = context.HttpContext.RequestServices.GetRequiredService<VocabularyCountService>();
            var countOptions = context.HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<RoomCountCookieOptions>>().Value;
            var email = context.Principal?.FindFirst("email")?.Value;
            var emailVerified = string.Equals(context.Principal?.FindFirst("email_verified")?.Value, "true", StringComparison.OrdinalIgnoreCase);
            var workspace = await workspaces.GetOrCreateAsync(subject, email, emailVerified, context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Google:LegacyDataOwnerEmail"]);

            if (context.Principal?.Identity is ClaimsIdentity identity)
            {
                identity.AddClaim(new Claim(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim, workspace.Id.ToString()));
                var activeCounts = await counts.GetAllActiveCountsAsync(workspace.Id);
                try
                {
                    var encoded = new RoomVocabularyCountSnapshot(countOptions.Version, activeCounts)
                        .Encode(countOptions.MaximumProtectedCookieBytes);
                    identity.AddClaim(new Claim(RoomVocabularyCountSnapshot.ClaimType, encoded));
                }
                catch (InvalidOperationException)
                {
                    // Oversized snapshots are intentionally omitted and resolved from authoritative storage.
                }
            }
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            context.Response.Redirect("/sign-in/error");
            return Task.CompletedTask;
        };
    });
}

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)
        .Build());

if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<Microsoft.AspNetCore.Components.Server.CircuitOptions>(options =>
        options.DetailedErrors = true);
}

var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDirectory);
var connectionString = $"Data Source={Path.Combine(dataDirectory, "typingneko.db")}";
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtectionKeysPath = Path.Combine(dataDirectory, "DataProtectionKeys");
}
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .SetApplicationName("TypingNeko")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
var certificateBase64 = builder.Configuration["DataProtection:CertificateBase64"];
var certificatePath = builder.Configuration["DataProtection:CertificatePath"];
if (!string.IsNullOrWhiteSpace(certificateBase64) || !string.IsNullOrWhiteSpace(certificatePath))
{
    var certificatePassword = builder.Configuration["DataProtection:CertificatePassword"];
    if (string.IsNullOrWhiteSpace(certificatePassword))
    {
        throw new InvalidOperationException("DataProtection:CertificatePassword is required when a Data Protection certificate is configured.");
    }

    var certificate = !string.IsNullOrWhiteSpace(certificateBase64)
        ? X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(certificateBase64), certificatePassword)
        : X509CertificateLoader.LoadPkcs12FromFile(certificatePath!, certificatePassword);
    if (!certificate.HasPrivateKey)
    {
        throw new InvalidOperationException("The Data Protection certificate must include its private key.");
    }
    dataProtectionBuilder.ProtectKeysWithCertificate(certificate);
}
else if (builder.Environment.IsProduction())
{
    throw new InvalidOperationException(
    "Production requires DataProtection:CertificateBase64 or DataProtection:CertificatePath and a protected key ring for stored Hypothesis credentials.");
}

var neonDatabaseUrl = builder.Configuration["DATABASE_URL"];
if (string.IsNullOrWhiteSpace(neonDatabaseUrl))
{
    neonDatabaseUrl = builder.Configuration["NEKO_DB_DATABASE_URL"];
}

if (string.IsNullOrWhiteSpace(neonDatabaseUrl))
{
    builder.Services.AddDbContext<TypingNekoDbContext>(options => options.UseSqlite(connectionString));
}
else
{
    var postgresConnectionString = BuildNeonConnectionString(neonDatabaseUrl);
    builder.Services.AddDbContext<TypingNekoDbContext>(options =>
        options.UseNpgsql(postgresConnectionString, postgres =>
            postgres.MigrationsAssembly("TypingNeko.Infrastructure.PostgresMigrations")));
}

builder.Services.AddHttpClient<HypothesisApiClient>(client =>
{
    client.BaseAddress = new Uri("https://hypothes.is/api/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton<SourceSentenceExtractor>();
builder.Services.AddHttpClient<ISourcePageProvider, SourcePageProvider>(client =>
{
    client.Timeout = Timeout.InfiniteTimeSpan;
}).ConfigurePrimaryHttpMessageHandler(SafeSourceHttpHandler.Create);
builder.Services.AddScoped<GoogleWorkspaceService>();
builder.Services.AddScoped<CurrentWorkspaceAccessor>();
builder.Services.AddScoped<HypothesisAccountService>();
builder.Services.AddScoped<VocabularyTagService>();
builder.Services.AddTransient<IClaimsTransformation, GoogleWorkspaceClaimsTransformation>();
builder.Services.AddScoped<HypothesisSyncService>();
builder.Services.AddScoped<VocabularyContextService>();
builder.Services.AddScoped<AnnotationCommentService>();
builder.Services.AddScoped<VocabularyService>();
builder.Services.AddScoped<VocabularyCountService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DailyPracticeCalendar>();
builder.Services.AddScoped<DailyPracticeService>();
builder.Services.AddScoped<PracticeSessionService>();
builder.Services.AddScoped<PracticeProgressService>();
builder.Services.AddScoped<RoomVocabularyCountTicketRefresher>();
builder.Services.AddScoped<TypingNeko.App.Services.RoomListCacheService>();

builder.Services.Configure<RoomCountCookieOptions>(
    builder.Configuration.GetSection(RoomCountCookieOptions.SectionName));

builder.Services.AddMemoryCache();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
    await db.Database.MigrateAsync();

    var legacyLearnerId = Learner.LegacyLearnerId;
    var legacyLearner = await db.Learners.FindAsync(legacyLearnerId);
    if (legacyLearner is not null)
    {
        var configuredGroupId = app.Configuration["Hypothesis:GroupId"];
        var legacyGroupId = HypothesisRoom.LegacyGroupId;
        var targetGroupId = string.IsNullOrWhiteSpace(configuredGroupId) ? legacyGroupId : configuredGroupId.Trim();
        var room = await db.HypothesisRooms.FindAsync(legacyLearnerId, targetGroupId);
        if (room is null)
        {
            room = new HypothesisRoom
            {
                LearnerId = legacyLearnerId,
                GroupId = targetGroupId,
                Name = targetGroupId == legacyGroupId ? "Legacy vocabulary" : targetGroupId
            };
            db.HypothesisRooms.Add(room);
        }

        await db.VocabularyEntries
            .Where(x => x.LearnerId == legacyLearnerId && x.GroupId == legacyGroupId && targetGroupId != legacyGroupId)
            .ExecuteUpdateAsync(updates => updates.SetProperty(x => x.GroupId, targetGroupId));
        await db.HypothesisAnnotations
            .Where(x => x.LearnerId == legacyLearnerId && x.GroupId == legacyGroupId && targetGroupId != legacyGroupId)
            .ExecuteUpdateAsync(updates => updates.SetProperty(x => x.GroupId, targetGroupId));
        await db.SaveChangesAsync();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/auth/login", async (HttpContext httpContext, GoogleWorkspaceService workspaces, VocabularyCountService countService, Microsoft.Extensions.Options.IOptions<RoomCountCookieOptions> countOptions, IConfiguration config, string? returnUrl) =>
{
    if (app.Environment.IsDevelopment() && !googleConfigured)
    {
        var subject = "development-google-subject";
        var email = "local@typingneko.test";
        var workspace = await workspaces.GetOrCreateAsync(subject, email, true, config["Google:LegacyDataOwnerEmail"]);
        var claims = new List<Claim>
        {
            new("sub", subject),
            new("email", email),
            new("email_verified", "true"),
            new(ClaimTypes.Name, "Local Developer"),
            new(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim, workspace.Id.ToString())
        };
        var activeCounts = await countService.GetAllActiveCountsAsync(workspace.Id);
        try
        {
            var encoded = new RoomVocabularyCountSnapshot(countOptions.Value.Version, activeCounts)
                .Encode(countOptions.Value.MaximumProtectedCookieBytes);
            claims.Add(new Claim(RoomVocabularyCountSnapshot.ClaimType, encoded));
        }
        catch (InvalidOperationException)
        {
            // Oversized snapshots are omitted and resolved authoritatively.
        }
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true
            });
        return Results.Redirect(SafeReturnUrl(returnUrl));
    }

    var selectAccount = httpContext.Request.Cookies.ContainsKey(selectGoogleAccountCookieName);
    if (selectAccount)
    {
        httpContext.Response.Cookies.Delete(selectGoogleAccountCookieName, new CookieOptions
        {
            Path = "/auth/login"
        });
    }

    var properties = new AuthenticationProperties
    {
        RedirectUri = SafeReturnUrl(returnUrl),
        IsPersistent = true
    };
    if (selectAccount)
    {
        properties.Items[selectGoogleAccountPropertyName] = "true";
    }

    return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
}).AllowAnonymous();

app.MapPost("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    httpContext.Response.Cookies.Append(selectGoogleAccountCookieName, "1", new CookieOptions
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = !app.Environment.IsDevelopment() || httpContext.Request.IsHttps,
        MaxAge = TimeSpan.FromDays(30),
        Path = "/auth/login"
    });
    return Results.Redirect("/");
});

app.MapGet("/api/hypothesis/connection", async (ClaimsPrincipal user, HypothesisAccountService accounts) =>
    Results.Ok(await accounts.GetStatusAsync(GetWorkspaceId(user))))
    .RequireAuthorization();

app.MapPut("/api/hypothesis/connection", async Task<IResult> (ConnectHypothesisRequest request, ClaimsPrincipal user, HypothesisAccountService accounts) =>
{
    try
    {
        return Results.Ok(await accounts.ConnectAsync(GetWorkspaceId(user), request.ApiKey));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.BadRequest(new { message = "Hypothesis did not verify that API key." });
    }
    catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
    {
        return Results.BadRequest(new { message = "Hypothesis rejected that API key." });
    }
    catch (HttpRequestException)
    {
        return Results.Json(new { message = "Hypothesis could not be reached. Your existing connection, if any, is unchanged." }, statusCode: StatusCodes.Status502BadGateway);
    }
})
    .RequireAuthorization();

app.MapDelete("/api/hypothesis/connection", async Task<IResult> (ClaimsPrincipal user, HypothesisAccountService accounts) =>
{
    await accounts.DisconnectAsync(GetWorkspaceId(user));
    return Results.NoContent();
})
    .RequireAuthorization();

app.MapGet("/api/vocabulary-tags", async (ClaimsPrincipal user, VocabularyTagService tags) =>
    Results.Ok(await tags.GetTagsAsync(GetWorkspaceId(user))))
    .RequireAuthorization();

app.MapPost("/api/vocabulary-tags", async Task<IResult> (UpdateVocabularyTagRequest request, ClaimsPrincipal user, VocabularyTagService tags) =>
{
    try
    {
        return Results.Ok(await tags.AddAsync(GetWorkspaceId(user), request.Name));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .RequireAuthorization();

app.MapPut("/api/vocabulary-tags/{index:int}", async Task<IResult> (int index, UpdateVocabularyTagRequest request, ClaimsPrincipal user, VocabularyTagService tags) =>
{
    try
    {
        return Results.Ok(await tags.UpdateAsync(GetWorkspaceId(user), index, request.Name));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .RequireAuthorization();

app.MapDelete("/api/vocabulary-tags/{index:int}", async Task<IResult> (int index, ClaimsPrincipal user, VocabularyTagService tags) =>
{
    try
    {
        return Results.Ok(await tags.DeleteAsync(GetWorkspaceId(user), index));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .RequireAuthorization();

app.MapGet("/api/hypothesis/rooms", async (
    ClaimsPrincipal user,
    HypothesisSyncService sync,
    HypothesisAccountService accounts,
    Microsoft.Extensions.Options.IOptions<RoomCountCookieOptions> countOptions) =>
{
    var learnerId = GetWorkspaceId(user);
    IReadOnlyDictionary<string, int>? cachedCounts = null;
    var claim = user.FindFirst(RoomVocabularyCountSnapshot.ClaimType)?.Value;
    if (RoomVocabularyCountSnapshot.TryDecode(claim, countOptions.Value.Version, out var snapshot) && snapshot is not null)
        cachedCounts = snapshot.Counts;

    var result = await sync.GetRoomsAsync(
        learnerId,
        await accounts.GetActiveCredentialAsync(learnerId),
        cachedActiveCounts: cachedCounts);
    return Results.Ok(result);
}).RequireAuthorization();

app.MapPost("/api/hypothesis/rooms/{groupId}/sync", async (
    HttpContext httpContext,
    ClaimsPrincipal user,
    string groupId,
    HypothesisSyncService sync,
    HypothesisAccountService accounts,
    VocabularyCountService counts,
    RoomVocabularyCountTicketRefresher refresher) =>
{
    var learnerId = GetWorkspaceId(user);
    var result = await sync.SyncRoomAsync(
        learnerId,
        await accounts.GetActiveCredentialAsync(learnerId),
        groupId);

    if (result.Status is "success" or "empty")
    {
        var roomCounts = await counts.GetAllActiveCountsAsync(learnerId);
        await refresher.RefreshAsync(httpContext, user, roomCounts);
    }

    var activeCount = result.Status is "success" or "empty"
        ? await counts.GetActiveCountAsync(learnerId, groupId)
        : (int?)null;
    return result.Status == "failed"
        ? Results.Json(result, statusCode: 502)
        : Results.Ok(new { result, activeCount });
}).RequireAuthorization();

app.MapGet("/api/vocabulary", async (ClaimsPrincipal user, string groupId, string? query, bool activeOnly, VocabularyService service) =>
    Results.Ok(await service.SearchAsync(GetWorkspaceId(user), groupId, query, activeOnly)))
    .RequireAuthorization();

app.MapPatch("/api/vocabulary/{id:guid}", async (
    HttpContext httpContext,
    ClaimsPrincipal user,
    Guid id,
    string groupId,
    bool? isActive,
    bool? isPhraseConfirmed,
    VocabularyService service,
    VocabularyCountService counts,
    RoomVocabularyCountTicketRefresher refresher) =>
{
    var learnerId = GetWorkspaceId(user);
    await service.UpdateAsync(learnerId, groupId, id, isActive, isPhraseConfirmed);

    var activeCount = (int?)null;
    if (isActive is not null)
    {
        var roomCounts = await counts.GetAllActiveCountsAsync(learnerId);
        await refresher.RefreshAsync(httpContext, user, roomCounts);
        activeCount = roomCounts.TryGetValue(groupId, out var count) ? count : 0;
    }

    return Results.Ok(new { activeCount });
}).RequireAuthorization();

app.Run();

static string BuildNeonConnectionString(string databaseUrl)
{
    if (!Uri.TryCreate(databaseUrl, UriKind.Absolute, out var databaseUri) ||
        (databaseUri.Scheme != "postgres" && databaseUri.Scheme != "postgresql"))
    {
        throw new InvalidOperationException("DATABASE_URL must be a PostgreSQL connection URL.");
    }

    var credentials = databaseUri.UserInfo.Split(':', 2);
    if (credentials.Length != 2 || string.IsNullOrWhiteSpace(databaseUri.Host))
    {
        throw new InvalidOperationException("DATABASE_URL must include PostgreSQL host and credentials.");
    }

    return new NpgsqlConnectionStringBuilder
    {
        Host = databaseUri.Host,
        Port = databaseUri.IsDefaultPort ? 5432 : databaseUri.Port,
        Database = Uri.UnescapeDataString(databaseUri.AbsolutePath.TrimStart('/')),
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = Uri.UnescapeDataString(credentials[1]),
        SslMode = SslMode.Require,
        Pooling = true
    }.ConnectionString;
}

static Guid GetWorkspaceId(ClaimsPrincipal principal)
    => Guid.TryParse(principal.FindFirst(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)?.Value, out var id)
        ? id
        : throw new UnauthorizedAccessException("The authenticated account has no TypingNeko workspace.");

static string SafeReturnUrl(string? returnUrl)
    => !string.IsNullOrWhiteSpace(returnUrl) &&
    returnUrl.StartsWith("/", StringComparison.Ordinal) &&
       !returnUrl.StartsWith("//", StringComparison.Ordinal) &&
       !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
        ? returnUrl
        : "/";

public partial class Program { }

public sealed record ConnectHypothesisRequest(string ApiKey);
public sealed record UpdateVocabularyTagRequest(string Name);
