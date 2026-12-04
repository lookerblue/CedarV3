using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace CedarWeb.Client.Services;

/// <summary>
/// Ensures the browser sends credentials (the auth cookie) with every request,
/// so the same-origin API controllers can authenticate the caller.
/// </summary>
public sealed class CookieHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}
