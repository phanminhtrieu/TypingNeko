using Microsoft.EntityFrameworkCore;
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

builder.Services.AddDbContext<TypingNekoDbContext>(options => options.UseSqlite(connectionString));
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

app.MapPost("/api/hypothesis/sync", async (HypothesisSyncService sync, IConfiguration config) =>
{
    var result = await sync.SyncAsync(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        config["Hypothesis:ApiToken"],
        config["Hypothesis:GroupId"]);
    return result.Status == "failed" ? Results.Json(result, statusCode: 502) : Results.Ok(result);
});

app.MapGet("/api/vocabulary", async (Guid learnerId, string? query, bool activeOnly, VocabularyService service) =>
    Results.Ok(await service.SearchAsync(learnerId, query, activeOnly)));

app.MapPatch("/api/vocabulary/{id:guid}", async (Guid id, bool? isActive, bool? isPhraseConfirmed, VocabularyService service) =>
{
    await service.UpdateAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"), id, isActive, isPhraseConfirmed);
    return Results.NoContent();
});

app.Run();
