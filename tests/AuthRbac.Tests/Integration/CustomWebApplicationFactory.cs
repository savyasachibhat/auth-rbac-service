using AuthRbac.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AuthRbac.Tests.Integration;

// Swaps SQL Server for a uniquely-named InMemory database per factory instance, so each test
// class/method gets an isolated, pre-seeded (roles/permissions/admin user) database to run against.
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"AuthRbacTests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();

            // AddDbContext stores its configuration via IDbContextOptionsConfiguration<T> too - removing
            // only DbContextOptions<T> leaves the original UseSqlServer() call registered alongside ours,
            // which throws "multiple database providers registered" at resolution time.
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}
