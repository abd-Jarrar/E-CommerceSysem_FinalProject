using E_Commerce.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Infrastructure.Persistence.Configuration
{
    internal class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products", t =>
            t.HasCheckConstraint("CK_Products_AvailableStock_NonNegative", "[AvailableStock] >= 0"));

            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id).ValueGeneratedNever();

            builder.Property(p => p.Sku).IsRequired().HasMaxLength(64);
            builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
            builder.Property(p => p.Price).HasPrecision(18, 2);
            builder.Property(p => p.AvailableStock).IsRequired();
            builder.Property(p => p.IsActive).IsRequired();
            builder.Property(p => p.RowVersion).IsRowVersion();

            builder.HasIndex(p => p.Sku).IsUnique();
        }
    }
}
