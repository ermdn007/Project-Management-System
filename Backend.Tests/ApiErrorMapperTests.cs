using Backend.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

// ZAP aktif taraması (B-13): eşzamanlı güncelleme + silme 500 veriyordu.
public class ApiErrorMapperTests
{
    [Fact]
    public void ConcurrencyConflict_BecomesConflict409WithMessage()
    {
        Assert.True(ApiErrorMapper.TryMap(new DbUpdateConcurrencyException("x"), out var status, out var message));
        Assert.Equal(409, status);
        Assert.False(string.IsNullOrWhiteSpace(message));
    }

    [Fact]
    public void Forbidden_Is403WithoutBody_AndValidation_Is400WithMessage()
    {
        Assert.True(ApiErrorMapper.TryMap(new ForbiddenException(), out var forbidden, out var forbiddenMessage));
        Assert.Equal(403, forbidden);
        Assert.Null(forbiddenMessage);

        Assert.True(ApiErrorMapper.TryMap(new ValidationException("Geçersiz."), out var invalid, out var invalidMessage));
        Assert.Equal(400, invalid);
        Assert.Equal("Geçersiz.", invalidMessage);
    }

    [Fact]
    public void UnexpectedException_IsNotMapped_SoItStaysA500()
    {
        Assert.False(ApiErrorMapper.TryMap(new InvalidOperationException("beklenmeyen"), out _, out _));
        Assert.False(ApiErrorMapper.TryMap(null, out _, out _));
    }
}
