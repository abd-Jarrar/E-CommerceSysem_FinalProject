using E_Commerce.Infrastructure.Persistence;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.IntegrationTests.Common
{
    public abstract class BaseIntegrationTestWithRedis : IClassFixture<IntegrationTestWebAppFactoryWithRedis>, IAsyncLifetime
    {
        private readonly AsyncServiceScope _scope;
        protected readonly ISender Sender;
        protected readonly AppDbContext dbContext;
        protected readonly IDistributedCache DistributedCache;

        protected readonly IntegrationTestWebAppFactoryWithRedis Factory;

        protected BaseIntegrationTestWithRedis(IntegrationTestWebAppFactoryWithRedis factory)
        {
            Factory = factory;
            _scope = factory.Services.CreateAsyncScope();
            Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
            dbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
            DistributedCache = _scope.ServiceProvider.GetRequiredService<IDistributedCache>();

        }
        protected async Task<TResponse> SendInNewScope<TResponse>(IRequest<TResponse> request)
        {
            await using var scope = Factory.Services.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            return await sender.Send(request);
        }

        public Task InitializeAsync()
        {
             return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await _scope.DisposeAsync();
        }
        


    }
}
