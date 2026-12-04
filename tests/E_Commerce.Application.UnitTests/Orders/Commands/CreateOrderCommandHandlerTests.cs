using Autofac.Extras.Moq;
using E_Commerce.Application.Abstractions;
using E_Commerce.Application.Orders.Commands.CancelOrder;
using E_Commerce.Application.Orders.Commands.CreateOrder;
using E_Commerce.Application.Products.Caching;
using E_Commerce.Domain.Customers;
using E_Commerce.Domain.Orders;
using E_Commerce.Domain.Products;
using Microsoft.Extensions.Caching.Hybrid;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.UnitTests.Orders.Commands
{
    public class CreateOrderCommandHandlerTests
    {
        private readonly CancellationToken ct = CancellationToken.None;
        [Fact]
        public async Task CreateOrderCommandHandler_CustomerDoesNotExist_NotFound()
        {
            //arrange
            var customerId = Guid.NewGuid();
            var items = new List<OrderLine>
                {
                    new(Guid.NewGuid(), 2),
                    new(Guid.NewGuid(), 3)
                };
            var request = new CreateOrderCommand(customerId, items);
            using var mock = AutoMock.GetLoose();

            mock.Mock<ICustomerRepository>()
                .Setup(x => x.GetByIdAsync(customerId, ct))
                .ReturnsAsync(default(Customer));

            var handler = mock.Create<CreateOrderCommandHandler>();
            //act
            var result = await handler.Handle(request, ct);
            //assert
            Assert.Contains(
                CustomerErrors.NotFound(customerId),
                result.Errors);

        }

        [Fact]
        public async Task CreateOrderCommandHandler_ProductDoesNotExist_NotFound()
        {
            //arrange
            var customerId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var items = new List<OrderLine>
                {
                    new(productId, 2)
                };

            var request = new CreateOrderCommand(customerId, items);
            var customer = Customer.Create("cusomer", "customer@gmail.com", true).Value;

            using var mock = AutoMock.GetLoose();

            mock.Mock<ICustomerRepository>()
                .Setup(x => x.GetByIdAsync(customerId, ct))
                .ReturnsAsync(customer);

            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(productId, ct))
                .ReturnsAsync(default(Product));
            var handler = mock.Create<CreateOrderCommandHandler>();

            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.True(result.IsError);
            Assert.Contains(ProductErrors.NotFound(productId),result.Errors);

            
        }

        [Fact]
        public async Task CreateOrderCommandHandler_ValidOrder_OrderDto()
        {
            //arrange
            var customerId = Guid.NewGuid();
            var product1 = Product.Create("sku1", "product1", 1.99m, 10).Value;
            var product2 = Product.Create("sku2", "product2", 2.99m, 20).Value;
            var items = new List<OrderLine>
                {
                    new(product1.Id, 2),
                    new(product2.Id, 3)
                };

            var request = new CreateOrderCommand(customerId, items);
            var customer = Customer.Create("cusomer", "customer@gmail.com", true).Value;
            using var mock = AutoMock.GetLoose();

            mock.Mock<ICustomerRepository>()
                .Setup(x => x.GetByIdAsync(customerId, ct))
                .ReturnsAsync(customer);

            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(product1.Id, ct))
                .ReturnsAsync(product1);

            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(product2.Id, ct))
                .ReturnsAsync(product2);

            mock.Mock<IProductRepository>()
                .Setup(x => x.TryDecreasAsync(product1.Id, 2, ct))
                .ReturnsAsync(true);

            mock.Mock<IProductRepository>()
                .Setup(x => x.TryDecreasAsync(product2.Id, 3, ct))
                .ReturnsAsync(true);

            var handler = mock.Create<CreateOrderCommandHandler>();

            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.False(result.IsError);
            Assert.NotNull(result.Value);

            mock.Mock<IProductRepository>()
                .Verify(x => x.TryDecreasAsync(product1.Id, 2, ct), Times.Once);

            mock.Mock<IProductRepository>()
                .Verify(x => x.TryDecreasAsync(product2.Id, 3, ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.BeginTransactionAsync(ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.CommitTransactionAsync(ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
                    Times.Never);

        }

        [Fact]
        public async Task CreateOrderCommandHandler_InvalidQuantity_InvalidQuantity()
        {
            //arrange
            var customerId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var items = new List<OrderLine>
                {
                    new(productId, 0)
                };

            var request = new CreateOrderCommand(customerId, items);
            var customer = Customer.Create("cusomer", "customer@gmail.com", true).Value;
            var product = Product.Create("sku", "product", 1.99m, 10).Value;

            using var mock = AutoMock.GetLoose();
            mock.Mock<ICustomerRepository>()
                .Setup(x => x.GetByIdAsync(customerId, ct))
                .ReturnsAsync(customer);
            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(productId, ct))
                .ReturnsAsync(product);
            var handler = mock.Create<CreateOrderCommandHandler>();
            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.True(result.IsError);

            Assert.Contains(
                OrderErrors.InvalidQuantity,
                result.Errors);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.BeginTransactionAsync(ct), Times.Never);

            
            mock.Mock<IProductRepository>()
                .Verify(x => x.TryDecreasAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>(),
                    ct), Times.Never);

            mock.Mock<IOrderRepository>()
                .Verify(x => x.AddAsync(It.IsAny<Order>(), ct), Times.Never);

        }

        [Fact]
        public async Task CreateOrderCommandHandler_InsufficientStock_RollsBack()
        {
            //arrange
            var customerId = Guid.NewGuid();
            var product1 = Product.Create("sku1", "product1", 1.99m, 10).Value;
            var product2 = Product.Create("sku2", "product2", 2.99m, 20).Value;
            var items = new List<OrderLine>
                {
                    new(product1.Id, 2),
                    new(product2.Id, 3)
                };

            var request = new CreateOrderCommand(customerId, items);
            var customer = Customer.Create("cusomer", "customer@gmail.com", true).Value;
            using var mock = AutoMock.GetLoose();

            mock.Mock<ICustomerRepository>()
                .Setup(x => x.GetByIdAsync(customerId, ct))
                .ReturnsAsync(customer);

            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(product1.Id, ct))
                .ReturnsAsync(product1);

            mock.Mock<IProductRepository>()
                .Setup(x => x.GetByIdAsync(product2.Id, ct))
                .ReturnsAsync(product2);


            mock.Mock<IProductRepository>()
                .Setup(x => x.TryDecreasAsync(product1.Id, 2, ct))
                .ReturnsAsync(true);

            mock.Mock<IProductRepository>()
                .Setup(x => x.TryDecreasAsync(product2.Id, 3, ct))
                .ReturnsAsync(false);

            var handler = mock.Create<CreateOrderCommandHandler>();

            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.True(result.IsError);

            Assert.Contains(
                ProductErrors.InsufficientStock(product2.Id),
                result.Errors);

           
            mock.Mock<IUnitOfWork>()
                .Verify(x => x.RollbackTransactionAsync(CancellationToken.None),
                    Times.Once);


            mock.Mock<IUnitOfWork>()
                .Verify(x => x.SaveChangesAsync(ct), Times.Never);

            mock.Mock<IProductRepository>()
                .Verify(x => x.TryDecreasAsync(product1.Id, 2, ct), Times.Once);

            mock.Mock<IProductRepository>()
                .Verify(x => x.TryDecreasAsync(product2.Id, 3, ct), Times.Once);
        }
    }
}
