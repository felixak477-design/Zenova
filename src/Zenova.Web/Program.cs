using Microsoft.EntityFrameworkCore;
using Zenova.Core.Data;
using Zenova.Core.Services;
using Zenova.Web.Components;
using Zenova.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Configure SQLite database (creates zenova.db automatically)
builder.Services.AddDbContextFactory<ZenovaDbContext>(options =>
    options.UseSqlite("Data Source=zenova.db"));

builder.Services.AddSingleton<ZenovaPersistenceService>();
builder.Services.AddSingleton<AuthAndProfileService>();
builder.Services.AddSingleton<FeedAndThoughtService>();
builder.Services.AddSingleton<MessagingAndSocialService>();
builder.Services.AddScoped<MediaUploadService>();

var app = builder.Build();

// Ensure zenova.db tables and starter songs exist on startup
using (var scope = app.Services.CreateScope())
{
    var persistence = scope.ServiceProvider.GetRequiredService<ZenovaPersistenceService>();
    await persistence.InitializeDatabaseAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
