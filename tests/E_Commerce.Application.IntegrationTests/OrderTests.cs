using E_Commerce.Application.Customers.Commands.CreateCustomer;
using E_Commerce.Application.IntegrationTests.Common;
using E_Commerce.Application.Orders.Commands.CancelOrder;
using E_Commerce.Application.Orders.Commands.CreateOrder;
using E_Commerce.Application.Products.Commands.CreateProduct;
using E_Commerce.Domain.Orders;
using E_Commerce.Domain.Products;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.IntegrationTests
{
    public class OrderTests : BaseIntegrationTestWithRedis
    {
        private readonly CancellationToken ct = new CancellationToken();

        public OrderTests(IntegrationTestWebAppFactoryWithRedis factory) : base(factory)
        {
        
        }
        [Fact]
        public async Task CreateOrder_ValidData_CreatesOrderAndDecreasesStock()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];

            var customer = await Sender.Send(
                new CreateCustomerCommand($"customer-{tag}", $"{tag}@test.com", false), ct);
            Assert.True(customer.IsSuccess, customer.IsSuccess ? null : customer.TopError.Description);

            var product = await Sender.Send(
                new CreateProductCommand($"product-{tag}", $"sku-{tag}", 10, 25.5m), ct);   
            Assert.True(product.IsSuccess, product.IsSuccess ? null : product.TopError.Description);

            var command = new CreateOrderCommand(
                customer.Value.Id,
                [new OrderLine(product.Value.Id, 3)]);

            // act
            var result = await Sender.Send(command, ct);

            // assert: the returned DTO
            Assert.True(result.IsSuccess, result.IsSuccess ? null : result.TopError.Description);
            Assert.Equal(customer.Value.Id, result.Value.CustomerId);
            var item = Assert.Single(result.Value.Items);
            Assert.Equal(product.Value.Id, item.ProductId);
            Assert.Equal(3, item.Quantity);
            Assert.Equal(25.5m, item.UnitPrice);

            // assert: the order is saved in the database
            var savedOrder = await dbContext.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == result.Value.Id, ct);

            Assert.NotNull(savedOrder);
            Assert.Single(savedOrder.Items);

            // assert: stock went from 10 to 7
            var savedProduct = await dbContext.Products
                .AsNoTracking()
                .FirstAsync(p => p.Id == product.Value.Id, ct);

            Assert.Equal(7, savedProduct.AvailableStock);
        }
        [Fact]
        public async Task CreateOrder_InsufficientStock_ReturnsErrorAndDoesNotChangeStock()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];

            var customer = await Sender.Send(
                new CreateCustomerCommand($"customer-{tag}", $"{tag}@test.com", false), ct);
            Assert.True(customer.IsSuccess, customer.IsSuccess ? null : customer.TopError.Description);

            var product = await Sender.Send(
                new CreateProductCommand($"product-{tag}", $"sku-{tag}", 5, 10m), ct);   // stock = 5
            Assert.True(product.IsSuccess, product.IsSuccess ? null : product.TopError.Description);

            var command = new CreateOrderCommand(
                customer.Value.Id,
                [new OrderLine(product.Value.Id, 6)]);   // asking for 6

            // act
            var result = await Sender.Send(command, ct);

            // assert: the correct error
            Assert.False(result.IsSuccess);
            var expected = ProductErrors.InsufficientStock(product.Value.Id);
            Assert.Equal(expected.Code, result.TopError.Code);
            Assert.Equal(expected.Description, result.TopError.Description);

            // assert: stock unchanged
            var savedProduct = await dbContext.Products
                .AsNoTracking()
                .FirstAsync(p => p.Id == product.Value.Id, ct);
            Assert.Equal(5, savedProduct.AvailableStock);

            // assert: no order was saved for this customer
            var orderCount = await dbContext.Orders
                .AsNoTracking()
                .CountAsync(o => o.CustomerId == customer.Value.Id, ct);
            Assert.Equal(0, orderCount);
        }

        //////////////////////////////

        [Fact]
        public async Task CancelOrder_OrderNotFound_ReturnsNotFoundError()
        {
            // arrange
            var orderId = Guid.NewGuid();
            var command = new CancelOrderCommand(orderId);

            // act
            var result = await Sender.Send(command, ct);

            // assert
            Assert.False(result.IsSuccess);
            Assert.Equal(OrderErrors.NotFound(orderId), result.TopError);
        }

        [Fact]
        public async Task CancelOrder_ValidOrder_CancelsOrderAndRestoresStock()
        {
            // arrange
            var tag = Guid.NewGuid().ToString("N")[..8];

            var customer = await Sender.Send(
                new CreateCustomerCommand($"customer-{tag}", $"{tag}@test.com", false), ct);

            var product = await Sender.Send(
                new CreateProductCommand($"product-{tag}", $"sku-{tag}", 10, 20m), ct);   // stock = 10

            var order = await Sender.Send(
                new CreateOrderCommand(customer.Value.Id, [new OrderLine(product.Value.Id, 4)]), ct);   // stock → 6

            var command = new CancelOrderCommand(order.Value.Id);

            // act
            var result = await Sender.Send(command, ct);

            // assert: success
            Assert.True(result.IsSuccess, result.IsSuccess ? null : result.TopError.Description);

            // assert: stock restored from 6 back to 10
            var savedProduct = await dbContext.Products
                .AsNoTracking()
                .FirstAsync(p => p.Id == product.Value.Id, ct);
            Assert.Equal(10, savedProduct.AvailableStock);

            // assert: order is cancelled in the database
            var savedOrder = await dbContext.Orders
                .AsNoTracking()
                .FirstAsync(o => o.Id == order.Value.Id, ct);
            Assert.Equal(OrderStatus.Cancelled, savedOrder.Status);
        }



        [Fact]
        public async Task CreateOrder_ConcurrentOrders_DoNotOversell()
        {
            // arrange
            const int stock = 5;
            const int buyers = 20;
            var tag = Guid.NewGuid().ToString("N")[..8];

            var customer = await Sender.Send(
                new CreateCustomerCommand($"customer-{tag}", $"{tag}@test.com", false), ct);
            Assert.True(customer.IsSuccess, customer.IsSuccess ? null : customer.TopError.Description);

            var product = await Sender.Send(
                new CreateProductCommand($"product-{tag}", $"sku-{tag}", stock, 10m), ct);
            Assert.True(product.IsSuccess, product.IsSuccess ? null : product.TopError.Description);

            var command = new CreateOrderCommand(customer.Value.Id, [new OrderLine(product.Value.Id, 1)]);

            // act: start all requests without waiting, each in its own scope
            var tasks = Enumerable.Range(0, buyers)
                .Select(_ => SendInNewScope(command))
                .ToList();

            try
            {
                await Task.WhenAll(tasks);
            }
            catch
            {
                var errors = tasks
                    .Where(t => t.IsFaulted)
                    .Select(t => t.Exception!.InnerException!.Message);
                Assert.Fail("Unexpected exceptions:\n" + string.Join("\n", errors));
            }

            var results = tasks.Select(t => t.Result).ToList();

            // assert: exactly `stock` orders succeeded
            Assert.Equal(stock, results.Count(r => r.IsSuccess));

            // all the others failed because of stock
            var expectedError = ProductErrors.InsufficientStock(product.Value.Id);
            Assert.All(results.Where(r => !r.IsSuccess),
                r => Assert.Equal(expectedError.Code, r.TopError.Code));

            // the database agrees: stock is 0 (not negative)
            var savedProduct = await dbContext.Products
                .AsNoTracking()
                .FirstAsync(p => p.Id == product.Value.Id, ct);
            Assert.Equal(0, savedProduct.AvailableStock);

            // and exactly `stock` orders were saved
            var orderCount = await dbContext.Orders
                .AsNoTracking()
                .CountAsync(o => o.CustomerId == customer.Value.Id, ct);
            Assert.Equal(stock, orderCount);
        }
    }
}

