using E_Commerce.Application.Abstractions;
using E_Commerce.Application.Orders.Queries.SearchOrder;
using E_Commerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Infrastructure.Persistence.Repositories
{
    public sealed class OrderRepository(AppDbContext db) : IOrderRepository
    {
        public async Task AddAsync(Order order, CancellationToken ct)
        {
            await db.AddAsync(order, ct);
        }

        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await db.Orders.Include(o=>o.Items).FirstOrDefaultAsync(o=>o.Id== id,ct);
        }

        public async Task<(IReadOnlyList<Order> Items, int TotalCount)> SearchAsync(SearchOrdersQuery query, CancellationToken ct)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            var orders = db.Orders.AsNoTracking();

            if (query.CustomerId is { } customerId)
                orders = orders.Where(o => o.CustomerId == customerId);

            if (query.Status is { } status)
                orders = orders.Where(o => o.Status == status);

            if (query.FromUtc is { } from)
                orders = orders.Where(o => o.CreatedAtUtc >= from);

            if (query.ToUtc is { } to)
                orders = orders.Where(o => o.CreatedAtUtc <= to);

            var total = await orders.CountAsync(ct);

            var items = await orders
                .OrderByDescending(o => o.CreatedAtUtc)
                .ThenBy(o => o.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(o => o.Items)
                .AsSplitQuery()
                .ToListAsync(ct);

            return (items, total);
        }
    }
}
