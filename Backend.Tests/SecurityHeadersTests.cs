using Backend.Common;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Backend.Tests;

// B-06 (docs/guvenlik/BULGULAR.md): API yanıtlarında hiçbir güvenlik başlığı yoktu.
public class SecurityHeadersTests
{
    private static async Task<HttpContext> RunAsync(string path = "/api/tasks", Action<HttpContext>? downstream = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        var middleware = new SecurityHeadersMiddleware(ctx =>
        {
            downstream?.Invoke(ctx);
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);
        return context;
    }

    [Fact]
    public async Task ApiResponse_GetsAllSecurityHeaders()
    {
        var headers = (await RunAsync()).Response.Headers;

        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
        Assert.Equal("no-referrer", headers["Referrer-Policy"]);
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", headers["Content-Security-Policy"]);
        Assert.Equal("camera=(), microphone=(), geolocation=()", headers["Permissions-Policy"]);
        Assert.Equal("no-store", headers["Cache-Control"]);
    }

    [Fact]
    public async Task SwaggerUi_KeepsItsScriptsWorking_ByNotGettingTheStrictCsp()
    {
        var headers = (await RunAsync("/swagger/index.html")).Response.Headers;

        Assert.False(headers.ContainsKey("Content-Security-Policy"));
        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
    }

    [Fact]
    public async Task DownstreamCacheControl_IsNotOverwritten()
    {
        var context = await RunAsync(downstream: ctx => ctx.Response.Headers.CacheControl = "private, max-age=60");

        Assert.Equal("private, max-age=60", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task ServerHeader_IsNotAdded()
    {
        var headers = (await RunAsync()).Response.Headers;

        Assert.False(headers.ContainsKey("Server"));
    }
}
