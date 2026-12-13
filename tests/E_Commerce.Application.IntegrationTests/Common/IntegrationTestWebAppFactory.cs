using E_Commerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace E_Commerce.Application.IntegrationTests.Common
{
    public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly MsSqlContainer _dbContainer =
            new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
                .WithDatabase("Asal_E_CommerceSystem")
                .WithPassword("abood.a1")
                .Build();

        public async Task InitializeAsync()
        {
            await _dbContainer.StartAsync();

            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // startup settings: run before Program.cs reads the configuration
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", _dbContainer.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", "localhost:6379"); 

            // service replacements: run after Program.cs
            builder.ConfigureTestServices(services =>
            {
                // no Redis container here → use an in-memory cache instead (no 5 s timeouts)
                services.RemoveAll<IDistributedCache>();
                services.AddDistributedMemoryCache();
            });
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await _dbContainer.DisposeAsync();
        }
    }
}