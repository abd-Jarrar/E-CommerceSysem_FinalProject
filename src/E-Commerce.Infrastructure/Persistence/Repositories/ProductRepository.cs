using E_Commerce.Application.Abstractions;
using E_Commerce.Application.Products.Queries.SearchProducts;
using E_Commerce.Domain.Products;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Infrastructure.Persistence.Repositories
{
    public sealed class ProductRepository(AppDbContext db) : IProductRepository
    {
        public async Task AddProductAsync(Product product, CancellationToken ct)
        {
            await db.Products.AddAsync(product,ct);
        }
        public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await db.Products.FirstOrDefaultAsync(c=>c.Id==id,ct);
        }
        public async Task<bool> IncreaseStAsync(Guid id, int quantity, CancellationToken ct)
        {
            var affected = await db.Products
                .Where(p => p.Id == id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.AvailableStock, p => p.AvailableStock + quantity),
                    ct);

            return affected > 0;
        }
        public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(SearchProductsQuery query, CancellationToken ct)
        {
            var products = db.Products.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.SearchText))
                products = products.Where(p => p.Name.Contains(query.SearchText));

            if (query.MinPrice is not null)
                products = products.Where(p => p.Price >= query.MinPrice);

            if (query.MaxPrice is not null)
                products = products.Where(p => p.Price <= query.MaxPrice);

            if (query.IsActive is not null)
                products = products.Where(p => p.IsActive == query.IsActive);

            var totalCount = await products.CountAsync(ct);

            var desc = query.Direction == SortDirection.Descending;

            IOrderedQueryable<Product> sorted = query.SortBy switch
            {
                ProductSortField.Price => desc
                    ? products.OrderByDescending(p => p.Price)
                    : products.OrderBy(p => p.Price),

                ProductSortField.Stock => desc
                    ? products.OrderByDescending(p => p.AvailableStock)
                    : products.OrderBy(p => p.AvailableStock),

                _ => desc
                    ? products.OrderByDescending(p => p.Name)
                    : products.OrderBy(p => p.Name)
            };

            var items = await sorted
                .ThenBy(p => p.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(ct);

            return (items, totalCount);
        }
        public async Task<bool> SkuExistsAsync(string sku, CancellationToken ct)
        {
            return await db.Products.AnyAsync(p => p.Sku == sku, ct);
        }
        public async Task<bool> TryDecreasAsync(Guid id, int quantity, CancellationToken ct)
        {
            var affected = await db.Products
                .Where(p => p.Id == id && p.AvailableStock >= quantity)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(p => p.AvailableStock, p => p.AvailableStock - quantity),
                    ct);

            return affected > 0;
        }
        
    }
}
