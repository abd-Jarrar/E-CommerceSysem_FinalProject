using E_Commerce.Application.IntegrationTests.Common;
using E_Commerce.Application.Products.Caching;
using E_Commerce.Application.Products.Commands.CreateProduct;
using E_Commerce.Application.Products.Commands.DeleteProduct;
using E_Commerce.Application.Products.Commands.IncreaseStock;
using E_Commerce.Application.Products.Commands.UpdateProduct;
using E_Commerce.Application.Products.Queries.GetProduct;
using E_Commerce.Application.Products.Queries.SearchProducts;
using E_Commerce.Domain.Common.Results;
using E_Commerce.Domain.Products;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.IntegrationTests
{
    public class ProductTests : BaseIntegrationTestWithRedis
    {
        private readonly CancellationToken ct = new CancellationToken();

        public ProductTests(IntegrationTestWebAppFactoryWithRedis factory) : base(factory)
        {
        }
        [Fact]
        public async Task GetProduct_EmptyId_ValidationException()
        {
            //arrange
            var command = new GetProductQuery(Guid.Empty);
            //act
            var act = async () => await Sender.Send(command, ct);
            //assert
            var exception = await Assert.ThrowsAsync<ValidationException>(act);
            Assert.Contains("Product id is required.", exception.Message);
        }
        [Fact]
        public async Task GetProduct_NotFound_NotFound()
        {
            //arrange
            var guid = Guid.NewGuid();
            var command = new GetProductQuery(guid);
            //act
            var result= await Sender.Send(command, ct);
            //assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ProductErrors.NotFound(guid),result.TopError);
        }
        [Fact]
        public async Task GetProduct_ValidData_CustomerDto()
        {
            //arrange
            var result1 = await Sender.Send(new CreateProductCommand("product1", "sku1", 1, 2.9m));
            var guid = result1.Value.Id;
            var command = new GetProductQuery(guid);
            //act
            var result2 = await Sender.Send(command, ct);
            //assert
            Assert.True(result2.IsSuccess);
            Assert.Equal("product1", result2.Value.Name);
            Assert.Equal("sku1", result2.Value.SKU);
            Assert.Equal(1, result2.Value.Quantity);
            Assert.Equal(2.9m, result2.Value.Price);


        }
        ////////////////////////
        [Fact]
        public async Task SearchProducts_BySearchText_ReturnsOnlyMatchingProducts()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];

            await Sender.Send(new CreateProductCommand($"laptop-{tag}-1", $"sku-{tag}-1", 5, 1000m), ct);
            await Sender.Send(new CreateProductCommand($"laptop-{tag}-2", $"sku-{tag}-2", 3, 1200m), ct);
            await Sender.Send(new CreateProductCommand($"phone-{Guid.NewGuid():N}", $"sku-{Guid.NewGuid():N}", 10, 500m), ct);

            var query = new SearchProductsQuery(SearchText: $"laptop-{tag}", Page: 1, PageSize: 10);

            // act
            var result = await Sender.Send(query, ct);

            // assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value.TotalCount);
            Assert.Equal(2, result.Value.Items.Count);
            Assert.All(result.Value.Items, p => Assert.Contains($"laptop-{tag}", p.Name));
        }
        [Fact]
        public async Task SearchProducts_SecondPage_ReturnsRemainingItems()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];

            for (var i = 1; i <= 3; i++)
            {
                await Sender.Send(new CreateProductCommand($"item-{tag}-{i}", $"sku-{tag}-{i}", i, 10m * i), ct);
            }

            var query = new SearchProductsQuery(
                SearchText: $"item-{tag}",
                SortBy: ProductSortField.Name,
                Direction: SortDirection.Ascending,
                Page: 2,
                PageSize: 2);

            // act
            var result = await Sender.Send(query, ct);

            // assert
            Assert.True(result.IsSuccess);
            Assert.Equal(3, result.Value.TotalCount);
            var item = Assert.Single(result.Value.Items);
            Assert.Equal($"item-{tag}-3", item.Name);
        }

        /////////////////////////////////////////
        [Fact]
        public async Task CreateProduct_SKUExists_ReturnError()
        {
            //arrange
            var result1= await Sender.Send(new CreateProductCommand("name1","sku1",1,2.9m) , ct);
            var command = new CreateProductCommand("name2", "sku1", 2, 2.9m);
            //act
            var result2=await Sender.Send(command, ct);
            //assert
            Assert.True(result1.IsError);
            Assert.Equal(ProductErrors.SKUExists, result1.TopError);

        }
        
        [Fact]
        public async Task CreateProduct_ValidData_ProductDto()
        {
            //arrange
            var command = new CreateProductCommand("name3", "sku3", 2, 2.9m);
            //act
            var result2 = await Sender.Send(command, ct);
            //assert
            Assert.True(result2.IsSuccess);
            Assert.Equal("name3",result2.Value.Name);
            Assert.Equal("sku3", result2.Value.SKU);


        }
        //////////////////////

        [Fact]
        public async Task DeleteProduct_ProductDoesntExist_ProductNotFound()
        {
            //arrange
            var guid = Guid.NewGuid();
            var command = new DeleteProductCommand(guid);
            //act
            var result= await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsError);
            Assert.Equal(ProductErrors.NotFound(guid), result.TopError);
        }
        [Fact]
        public async Task DeleteProduct_ValidProduct_ProductDto()
        {
            //arrange
            var result1 = await Sender.Send(new CreateProductCommand("product1", "randomsku1", 1, 1.9m));
            var command = new DeleteProductCommand(result1.Value.Id);
            //act
            var result = await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsSuccess);
            Assert.Equal("product1", result.Value.Name);
            Assert.Equal(1.9m, result.Value.Price);
        }

        /////////////

        [Fact]
        public async Task IncreaseStock_ProductDoesntExist_ProductNotFound()
        {
            //arrange
            var guid = Guid.NewGuid();
            var command = new IncreaseStockCommand(guid,2);
            //act
            var result = await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsError);
            Assert.Equal(ProductErrors.NotFound(guid), result.TopError);
        }

        [Fact]
        public async Task IncreaseStock_ValidProduct_ProductDto()
        {
            //arrange
            var result1 = await Sender.Send(new CreateProductCommand("product1", "randomsku", 1, 1.9m));
            int oldStock = result1.Value.Quantity;
            var command = new IncreaseStockCommand(result1.Value.Id,3);
            //act
            var result = await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsSuccess);
            Assert.Equal(oldStock+3, result.Value.Quantity);
        }


        /////////
        [Fact]
        public async Task UpdateProduct_ProductDoesntExist_ProducntNotFound()
        {
            //arrange
            var guid = Guid.NewGuid();
            var command = new UpdateProductCommand(guid, "newName",2.99m);
            //act
            var result = await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsError);
            Assert.Equal(ProductErrors.NotFound(guid), result.TopError);
        }
        [Fact]
        public async Task UpdateProduct_ValidProduct_ProductDto()
        {
            //arrange
            var result1 = await Sender.Send(new CreateProductCommand("product1", "randomsku5", 1, 1.9m));
            var command = new UpdateProductCommand(result1.Value.Id, "newName",2.99m);
            //act
            var result = await Sender.Send(command, ct);
            //assert
            Assert.True(result.IsSuccess);
            Assert.Equal("newName",result.Value.Name);
            Assert.Equal(2.99m, result.Value.Price);

        }


        ///// ───────────── Cache ─────────────

        [Fact]
        public async Task GetProduct_FirstCall_IsCacheMiss_LoadsFromDbAndFillsCache()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];
            var created = await Sender.Send(new CreateProductCommand($"product-{tag}", $"sku-{tag}", 10, 20m), ct);
            Assert.True(created.IsSuccess, created.IsSuccess ? null : created.TopError.Description);
            var id = created.Value.Id;
            var key = ProductCacheKeys.ToCacheKey(id);
            Assert.Null(await DistributedCache.GetAsync(key, ct));   // not cached yet

            // act
            var result = await Sender.Send(new GetProductQuery(id), ct);

            // assert
            Assert.True(result.IsSuccess);              
            Assert.NotNull(await DistributedCache.GetAsync(key, ct)); // now cached
        }

        [Fact]
        public async Task GetProduct_SecondCall_IsCacheHit_ReturnsCachedValue()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];
            var created = await Sender.Send(new CreateProductCommand($"product-{tag}", $"sku-{tag}", 10, 20m), ct);
            var id = created.Value.Id;

            await Sender.Send(new GetProductQuery(id), ct);   

            
            await dbContext.Products
                .Where(p => p.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.AvailableStock, 999), ct);

            // act
            var result = await Sender.Send(new GetProductQuery(id), ct);   // 2nd call

            
            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value.Quantity);
        }

        [Fact]
        public async Task UpdateProduct_InvalidatesCache_NextGetReturnsNewData()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];
            var created = await Sender.Send(new CreateProductCommand($"old-{tag}", $"sku-{tag}", 10, 20m), ct);
            Assert.True(created.IsSuccess, created.IsSuccess ? null : created.TopError.Description);
            var id = created.Value.Id;
            var key = ProductCacheKeys.ToCacheKey(id);

            await Sender.Send(new GetProductQuery(id), ct);   
            Assert.NotNull(await DistributedCache.GetAsync(key, ct));

            // act: update through the app (should clear the cache)
            var updated = await Sender.Send(new UpdateProductCommand(id, $"new-{tag}", 30m), ct);
            Assert.True(updated.IsSuccess, updated.IsSuccess ? null : updated.TopError.Description);

            // assert: the entry was removed from Redis
            Assert.Null(await DistributedCache.GetAsync(key, ct));

            // and the next read returns the new data, not the old cached data
            var result = await Sender.Send(new GetProductQuery(id), ct);
            Assert.Equal($"new-{tag}", result.Value.Name);
            Assert.Equal(30m, result.Value.Price);
        }

    }
}
