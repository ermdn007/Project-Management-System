using Backend.Data;
using Backend.Modules.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

// A fresh, isolated Sqlite in-memory database per test. The connection must stay open for
// the DbContext's whole lifetime — closing it destroys the in-memory database (Sqlite's
// ":memory:" is scoped to the connection, not the process). AppDisposable wraps both so a
// test can dispose one object and get both cleaned up.
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    public AppDbContext Db { get; }

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}

public class FakeCurrentUserService : ICurrentUserService
{
    public int UserId { get; set; }
    public Role Role { get; set; } = Role.Admin;
    public bool IsAdmin => Role == Role.Admin;
    public bool IsFullAccess => Role == Role.TamYetki;
    public bool IsWorkAccess => Role == Role.CalismaYetkisi;
    public bool IsVisitor => Role == Role.Ziyaretci;
    public bool CanManageContent => IsAdmin || IsFullAccess;
}

public static class TestConfig
{
    // Matches the shape AuthService reads via config.GetSection("Jwt") — a throwaway key,
    // never used outside this in-memory test run.
    public static IConfiguration Jwt() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-only-signing-key-not-used-anywhere-else-32chars",
            ["Jwt:Issuer"] = "ProjeTakipSistemiTests",
            ["Jwt:Audience"] = "ProjeTakipSistemiTests",
        })
        .Build();
}
