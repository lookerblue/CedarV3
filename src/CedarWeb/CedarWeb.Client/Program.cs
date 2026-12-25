using CedarWeb.Client.Components.CdMessage;
using CedarWeb.Client.Components.CdModal;
using CedarWeb.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();

builder.Services.AddTransient<CookieHandler>();
builder.Services.AddHttpClient<UserApiClient>(client =>
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<CookieHandler>();
builder.Services.AddHttpClient<RoleApiClient>(client =>
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<CookieHandler>();

builder.Services.AddSingleton<CdMessageServiceOptions>();
builder.Services.AddSingleton<CdMessageService>();
builder.Services.AddSingleton<CdModalStackService>();

await builder.Build().RunAsync();
