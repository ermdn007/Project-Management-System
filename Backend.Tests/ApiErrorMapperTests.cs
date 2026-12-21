using Backend.Common;
using Backend.Modules.Auth;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

// ZAP aktif taraması (B-13): eşzamanlı güncelleme + silme 500 veriyordu.
public class ApiErrorMapperTests
{
    [Fact]
    public void ConcurrencyConflict_BecomesConflict409WithCode()
    {
        Assert.True(ApiErrorMapper.TryMap(new DbUpdateConcurrencyException("x"), out var status, out var body));
        Assert.Equal(409, status);
        Assert.NotNull(body);
        Assert.Equal("conflict.concurrent", body!.Code);
        Assert.False(string.IsNullOrWhiteSpace(body.Message));
        Assert.Null(body.Args);
    }

    [Fact]
    public void Forbidden_Is403WithoutBody()
    {
        Assert.True(ApiErrorMapper.TryMap(new ForbiddenException(), out var forbidden, out var forbiddenBody));
        Assert.Equal(403, forbidden);
        Assert.Null(forbiddenBody);
    }

    [Fact]
    public void ValidationException_Becomes400WithCodeMessageAndArgs()
    {
        var exception = new ValidationException(
            "account.passwordTooShort",
            "Password must be at least 10 characters.",
            new { min = 10 });

        Assert.True(ApiErrorMapper.TryMap(exception, out var invalid, out var body));
        Assert.Equal(400, invalid);
        Assert.NotNull(body);
        Assert.Equal("account.passwordTooShort", body!.Code);
        Assert.Equal("Password must be at least 10 characters.", body.Message);
        Assert.NotNull(body.Args);
        Assert.Equal(10, body.Args!["min"]);
    }

    [Fact]
    public void UnexpectedException_IsNotMapped_SoItStaysA500()
    {
        Assert.False(ApiErrorMapper.TryMap(new InvalidOperationException("unexpected"), out _, out _));
        Assert.False(ApiErrorMapper.TryMap(null, out _, out _));
    }

    [Fact]
    public void AccountInputValidator_ShortPassword_ThrowsWithCodeAndMinArg()
    {
        var ex = Assert.Throws<ValidationException>(() => AccountInputValidator.ValidatePassword("short"));
        Assert.Equal("account.passwordTooShort", ex.Code);
        Assert.NotNull(ex.Args);
        Assert.Equal(AccountInputValidator.MinPasswordLength, ex.Args!["min"]);
    }
}
