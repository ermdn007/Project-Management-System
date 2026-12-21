using Microsoft.EntityFrameworkCore;

namespace Backend.Common;

/// <summary>Maps expected exceptions to an HTTP status and (optional) user-facing message.</summary>
public static class ApiErrorMapper
{
    public static bool TryMap(Exception? exception, out int statusCode, out string? message)
    {
        switch (exception)
        {
            case ForbiddenException:
                (statusCode, message) = (StatusCodes.Status403Forbidden, null);
                return true;
            case ValidationException validation:
                (statusCode, message) = (StatusCodes.Status400BadRequest, validation.Message);
                return true;
            // Two requests touched the same row at once (e.g. update vs delete). Without this the
            // client got a bare 500 (found by the ZAP active scan, see docs/guvenlik/BULGULAR.md B-13).
            case DbUpdateConcurrencyException:
                (statusCode, message) = (StatusCodes.Status409Conflict, "Kayıt aynı anda başka bir işlemle değiştirildi veya silindi. Sayfayı yenileyip tekrar dene.");
                return true;
            default:
                (statusCode, message) = (0, null);
                return false;
        }
    }
}
