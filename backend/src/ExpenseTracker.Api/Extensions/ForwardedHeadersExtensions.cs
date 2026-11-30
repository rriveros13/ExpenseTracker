using Microsoft.AspNetCore.HttpOverrides;

namespace ExpenseTracker.Api.Extensions;

internal static class ForwardedHeadersExtensions
{
    /// <summary>
    /// The API runs behind nginx. Reading the client address from X-Forwarded-For makes per-IP rate limits apply to
    /// real clients instead of to the proxy.
    /// </summary>
    public static IServiceCollection AddForwardedHeadersFromProxy(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // Only the last hop (appended by nginx) is used, so a client-supplied X-Forwarded-For value is ignored.
            options.ForwardLimit = 1;

            // In docker-compose the API is reachable only through nginx, so the proxy's address is not pinned.
            // A deployment where the API is directly reachable must list its proxies here instead.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
}
