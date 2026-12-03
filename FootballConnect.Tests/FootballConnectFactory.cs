using FootballConnect.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FootballConnect.Tests;

public class FootballConnectFactory : WebApplicationFactory<Program>
{
    internal const string AdminEmail = "admin@example.com";
    internal const string AdminPassword = "TestAdmin123!";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public FootballConnectFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "FootballConnect-Integration-Test-Key-123456789",
                ["Jwt:Issuer"] = "FootballConnect",
                ["Jwt:Audience"] = "FootballConnectClient",
                ["Jwt:ExpirationMinutes"] = "60",
                ["Admin:Email"] = AdminEmail,
                ["Admin:Password"] = AdminPassword
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
