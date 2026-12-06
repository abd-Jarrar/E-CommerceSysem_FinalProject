using E_Commerce.Application.Abstractions;
using E_Commerce.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Infrastructure.Persistence.Repositories
{
    public sealed class CustomerRepository(AppDbContext db) : ICustomerRepository
    {
        public async Task AddAsync(Customer customer, CancellationToken ct)
        {
            await db.Customers.AddAsync(customer, ct);
        }

        public async Task<bool> EmailExistsAsync(string email, CancellationToken ct)
        {
            var em = email.Trim().ToLowerInvariant();
            return await db.Customers.AsNoTracking().AnyAsync(c=>c.Email == em,ct);
        }

        public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await db.Customers.FirstOrDefaultAsync(c=>c.Id == id,ct);
        }
    }
}
