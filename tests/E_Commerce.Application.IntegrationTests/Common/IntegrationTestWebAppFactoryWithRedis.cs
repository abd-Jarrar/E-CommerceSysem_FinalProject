using E_Commerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace E_Commerce.Application.IntegrationTests.Common
{
    public class IntegrationTestWebAppFactoryWithRedis : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly MsSqlContainer _dbContainer =
            new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
                .WithDatabase("Asal_E_CommerceSystem")
                .WithPassword("abood.a1")
                .Build();
        private readonly RedisContainer _redisContainer= new RedisBuilder("redis:7-alpine")
                .Build();
        public async  Task InitializeAsync()
        {
            await Task.WhenAll(_dbContainer.StartAsync(), _redisContainer.StartAsync());
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", _dbContainer.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", _redisContainer.GetConnectionString());
           
        }
        async Task  IAsyncLifetime.DisposeAsync()
        {
            await _dbContainer.DisposeAsync();
            await _redisContainer.DisposeAsync();
        }
    }
}
