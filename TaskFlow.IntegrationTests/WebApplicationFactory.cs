
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions; // <- needed for RemoveAll<T>()
using Microsoft.Data.Sqlite;                               // <- for SqliteConnection
using TaskFlow.Web.Data;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _keepAlive; // keep the in-memory DB alive

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable("ADMIN_EMAIL", "admin@test.local");
        Environment.SetEnvironmentVariable("ADMIN_PASSWORD", "P@ssw0rd!");
        Environment.SetEnvironmentVariable("MODERATOR_EMAIL", "moderator@test.local");
        Environment.SetEnvironmentVariable("MODERATOR_PASSWORD", "P@ssw0rd!");

        builder.ConfigureServices(services =>
        {
            // Remove any AppDbContext registrations and options
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<IDbContextFactory<AppDbContext>>();

            // Create ONE shared in-memory SQLite connection and keep it open
            _keepAlive = new SqliteConnection("DataSource=:memory:");
            _keepAlive.Open();

            services.AddDbContext<AppDbContext>(opts =>
            {
                opts.UseSqlite(_keepAlive);
            });

            // Test auth scheme
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                options.DefaultChallengeScheme    = TestAuthHandler.Scheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.Scheme, _ => { });

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
        });

        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _keepAlive?.Dispose(); // close DB when factory is disposed
        Environment.SetEnvironmentVariable("ADMIN_EMAIL", null);
        Environment.SetEnvironmentVariable("ADMIN_PASSWORD", null);
        Environment.SetEnvironmentVariable("MODERATOR_EMAIL", null);
        Environment.SetEnvironmentVariable("MODERATOR_PASSWORD", null);
    }
}

