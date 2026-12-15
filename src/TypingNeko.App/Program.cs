using Microsoft.EntityFrameworkCore;
using Npgsql;
using TypingNeko.App.Components;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<Microsoft.AspNetCore.Components.Server.CircuitOptions>(options =>
        options.DetailedErrors = true);
}

var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDirectory);
var connectionString = $"Data Source={Path.Combine(dataDirectory, "typingneko.db")}";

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
builder.Services.AddScoped<HypothesisSyncService>();
builder.Services.AddScoped<VocabularyService>();
builder.Services.AddScoped<PracticeSessionService>();
builder.Services.AddScoped<PracticeProgressService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
    await db.Database.MigrateAsync();

    const string learnerIdText = "11111111-1111-1111-1111-111111111111";
    var learnerId = Guid.Parse(learnerIdText);
    if (!await db.Learners.AnyAsync(x => x.Id == learnerId))
    {
        db.Learners.Add(new Learner { Id = learnerId, DisplayName = "Local Learner" });
        await db.SaveChangesAsync();
    }

    var configuredGroupId = app.Configuration["Hypothesis:GroupId"];
    var legacyGroupId = TypingNeko.Domain.Entities.HypothesisRoom.LegacyGroupId;
    var targetGroupId = string.IsNullOrWhiteSpace(configuredGroupId) ? legacyGroupId : configuredGroupId.Trim();
    var room = await db.HypothesisRooms.FindAsync(learnerId, targetGroupId);
    if (room is null)
    {
        room = new TypingNeko.Domain.Entities.HypothesisRoom
        {
            LearnerId = learnerId,
            GroupId = targetGroupId,
            Name = targetGroupId == legacyGroupId ? "Legacy vocabulary" : targetGroupId
        };
        db.HypothesisRooms.Add(room);
    }

    await db.VocabularyEntries
        .Where(x => x.LearnerId == learnerId && x.GroupId == legacyGroupId && targetGroupId != legacyGroupId)
        .ExecuteUpdateAsync(updates => updates.SetProperty(x => x.GroupId, targetGroupId));
    await db.HypothesisAnnotations
        .Where(x => x.LearnerId == learnerId && x.GroupId == legacyGroupId && targetGroupId != legacyGroupId)
        .ExecuteUpdateAsync(updates => updates.SetProperty(x => x.GroupId, targetGroupId));
    await db.SaveChangesAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/api/hypothesis/rooms", async (HypothesisSyncService sync, IConfiguration config) =>
{
    var result = await sync.GetRoomsAsync(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        config["Hypothesis:ApiToken"]);
    return Results.Ok(result);
});

app.MapPost("/api/hypothesis/rooms/{groupId}/sync", async (string groupId, HypothesisSyncService sync, IConfiguration config) =>
{
    var result = await sync.SyncRoomAsync(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        config["Hypothesis:ApiToken"],
        groupId);
    return result.Status == "failed" ? Results.Json(result, statusCode: 502) : Results.Ok(result);
});

app.MapGet("/api/vocabulary", async (Guid learnerId, string groupId, string? query, bool activeOnly, VocabularyService service) =>
    Results.Ok(await service.SearchAsync(learnerId, groupId, query, activeOnly)));

app.MapPatch("/api/vocabulary/{id:guid}", async (Guid id, string groupId, bool? isActive, bool? isPhraseConfirmed, VocabularyService service) =>
{
    await service.UpdateAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"), groupId, id, isActive, isPhraseConfirmed);
    return Results.NoContent();
});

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
