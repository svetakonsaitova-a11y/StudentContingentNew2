using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using StudentContingent.Client;
using StudentContingent.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// адрес API берём из wwwroot/appsettings.json
var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    var clientAddress = new Uri(builder.HostEnvironment.BaseAddress);
    apiBaseUrl = new UriBuilder(clientAddress.Scheme, clientAddress.Host,
        clientAddress.Scheme == "https" ? 7080 : 5080).Uri.ToString();
}
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddScoped<ContingentApi>();

await builder.Build().RunAsync();
