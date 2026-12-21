namespace Backend.Common;

// B-06: API yanıtlarına tarayıcı tabanlı saldırıları zorlaştıran güvenlik başlıkları ekler.
// Bu başlıklar API için; arayüzü (React) sunan sunucu kendi CSP'sini ayrıca vermelidir (bkz. docs/guvenlik/BULGULAR.md).
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        Apply(context);

        // UseExceptionHandler yanıtı Clear() eder ve başlıkları siler; yanıt başlarken yeniden uygula
        // ki 403 / 400 / 500 yanıtlarında da başlıklar bulunsun.
        context.Response.OnStarting(() =>
        {
            Apply(context);
            return Task.CompletedTask;
        });

        return next(context);
    }

    private static void Apply(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Tarayıcının içerik türünü tahmin etmesini engeller (yüklenen dosyanın betik gibi çalıştırılması).
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

        // Kimlikli yanıtlar (kişisel veri) paylaşılan önbelleklerde / geçmişte kalmasın; alt katman
        // kendi Cache-Control'ünü koyduysa ona dokunma.
        if (!headers.ContainsKey("Cache-Control"))
        {
            headers.CacheControl = "no-store";
        }

        // Swagger arayüzü (yalnız geliştirmede açık) kendi betiklerini yükler; katı CSP onu bozar.
        // Gerçek API yanıtları ise HTML / betik sunmaz, bu yüzden her şeyi yasaklayan politika uygundur.
        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
        }
    }
}
