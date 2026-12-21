using Microsoft.EntityFrameworkCore;

namespace Backend.Common;

/// <summary>Maps expected exceptions to an HTTP status and (optional) error body.</summary>
public static class ApiErrorMapper
{
    public static bool TryMap(Exception? exception, out int statusCode, out ApiErrorBody? body)
    {
        switch (exception)
        {
            case ForbiddenException:
                (statusCode, body) = (StatusCodes.Status403Forbidden, null);
                return true;
            case ValidationException validation:
                (statusCode, body) = (StatusCodes.Status400BadRequest, ApiErrorBody.FromValidation(validation));
                return true;
            // Two requests touched the same row at once (e.g. update vs delete). Without this the
            // client got a bare 500 (found by the ZAP active scan, see docs/guvenlik/BULGULAR.md B-13).
            case DbUpdateConcurrencyException:
                (statusCode, body) = (
                    StatusCodes.Status409Conflict,
                    ApiErrorBody.Create(
                        "conflict.concurrent",
                        "The record was changed or deleted by another operation at the same time. Refresh the page and try again."));
                return true;
            default:
                (statusCode, body) = (0, null);
                return false;
        }
    }
}
