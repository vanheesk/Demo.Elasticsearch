using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Configuration;
using Demo.ElasticSearch.Web;
using Demo.ElasticSearch.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseAddress = ResolveApiBaseAddress(builder.Configuration["ApiBaseUrl"], builder.HostEnvironment.BaseAddress);
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = apiBaseAddress });
builder.Services.AddScoped<RentalApiClient>();

await builder.Build().RunAsync();

static Uri ResolveApiBaseAddress(string? configuredApiBaseUrl, string appBaseAddress)
{
    // Absolute URL (e.g. "http://localhost:8081/") is used as-is for local dev.
    if (!string.IsNullOrWhiteSpace(configuredApiBaseUrl)
        && Uri.TryCreate(configuredApiBaseUrl, UriKind.Absolute, out var absoluteConfiguredUri))
    {
        return absoluteConfiguredUri;
    }

    // Otherwise resolve against the app origin so requests stay same-origin
    // (Docker: nginx proxies "/api/" to the BFF), never producing a file:// URI.
    var appBaseUri = new Uri(appBaseAddress, UriKind.Absolute);
    return string.IsNullOrWhiteSpace(configuredApiBaseUrl)
        ? appBaseUri
        : new Uri(appBaseUri, configuredApiBaseUrl);
}
