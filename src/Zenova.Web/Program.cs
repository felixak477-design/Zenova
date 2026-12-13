using Zenova.Core.Services;
using Zenova.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register Zenova.Core services as singletons for the interactive prototype
builder.Services.AddSingleton<AuthAndProfileService>();
builder.Services.AddSingleton<FeedAndThoughtService>();
builder.Services.AddSingleton<MessagingAndSocialService>();

var app = builder.Build();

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
