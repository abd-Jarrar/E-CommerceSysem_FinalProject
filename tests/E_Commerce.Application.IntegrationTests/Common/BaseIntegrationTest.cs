using E_Commerce.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.IntegrationTests.Common
{
    public abstract class BaseIntegrationTest : IClassFixture<IntegrationTestWebAppFactory>
    {
        private readonly IServiceScope _scope;
        protected readonly ISender Sender;
        protected readonly AppDbContext dbContext;
        protected readonly IntegrationTestWebAppFactory Factory;
        protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
        {
            Factory = factory;
            _scope = factory.Services.CreateScope();
            Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
            dbContext=_scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
        }
        protected async Task<TResponse> SendInNewScope<TResponse>(IRequest<TResponse> request)
        {
            using var scope = Factory.Services.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            return await sender.Send(request);
        }
        public void Dispose() => _scope.Dispose();

    }
}
