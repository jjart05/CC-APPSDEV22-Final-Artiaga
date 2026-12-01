using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SentimentDashboardUI;
using SentimentDashboardUI.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base address — HTTP profile avoids browser trust prompts on self-signed HTTPS.
const string apiBase = "http://localhost:5257/";

builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<AuthorizedHttpHandler>();

builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<AuthorizedHttpHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler)
    {
        BaseAddress = new Uri(apiBase)
    };
});

builder.Services.AddScoped<FeedbackApiClient>();

await builder.Build().RunAsync();
