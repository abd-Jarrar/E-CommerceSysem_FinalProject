using Autofac.Extras.Moq;
using E_Commerce.Application.Abstractions;
using E_Commerce.Application.Orders.Commands.CancelOrder;
using E_Commerce.Application.Products.Caching;
using E_Commerce.Domain.Orders;
using E_Commerce.Domain.Products;
using Moq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace E_Commerce.Application.UnitTests.Orders.Commands
{
    public class CancelOrderCommandHandlerTests
    {
        private readonly CancellationToken ct = CancellationToken.None;
        [Fact]
        public async Task CancelOrderCommandHandler_NotFoundCustomer_NotFound()
        {
            //arrange
            Guid guid= Guid.NewGuid();
            var request = new CancelOrderCommand(guid);
            using var mock = AutoMock.GetLoose();
            mock.Mock<IOrderRepository>()
                .Setup(x => x.GetByIdAsync(request.OrderId, ct))
                .ReturnsAsync(default(Order));
            var handler = mock.Create<CancelOrderCommandHandler>();
            //act
            var result = await handler.Handle(request, ct);
            //assert
            Assert.Contains(OrderErrors.NotFound(request.OrderId), result.Errors);

        }
        [Fact]
        public async Task CancelOrderCommandHandler_CompleteddOrder_CannotCancelCompleted()
        {
            //arrange
            var order = Order.Create(Guid.NewGuid()).Value;
            order.AddItem(
                Guid.NewGuid(),
                "Test Product",
                quantity: 2,
                unitPrice: 10m);

            var completedOrderResult = order.Complete();
            Assert.False(completedOrderResult.IsError);
            var request = new CancelOrderCommand(order.Id);
            using var mock = AutoMock.GetLoose();
            mock.Mock<IOrderRepository>()
                .Setup(x => x.GetByIdAsync(request.OrderId, ct))
                .ReturnsAsync(order);
            var handler = mock.Create<CancelOrderCommandHandler>();
            //act
            var result = await handler.Handle(request, ct);
            //assert
            Assert.Contains(OrderErrors.CannotCancelCompleted, result.Errors);

        }

        [Fact]
        public async Task CancelOrderCommandHandler_AlreadyCancelledOrder_AlreadyCancelled()
        {
            //arrange
            var order = Order.Create(Guid.NewGuid()).Value;
            

            var cancelledOrderResult = order.Cancel();
            Assert.False(cancelledOrderResult.IsError);
            var request = new CancelOrderCommand(order.Id);
            using var mock = AutoMock.GetLoose();
            mock.Mock<IOrderRepository>()
                .Setup(x => x.GetByIdAsync(request.OrderId, ct))
                .ReturnsAsync(order);
            var handler = mock.Create<CancelOrderCommandHandler>();
            //act
            var result = await handler.Handle(request, ct);
            //assert
            Assert.Contains(OrderErrors.AlreadyCancelled, result.Errors);

        }
        [Fact]
        public async Task CancelOrderCommandHandler_ValidOrder_RestoresStockAndCommits()
        {
            //arrange
            var order = Order.Create(Guid.NewGuid()).Value;

            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            order.AddItem(productId1, "Product 1", 2, 10m);
            order.AddItem(productId2, "Product 2", 3, 20m);

            var request = new CancelOrderCommand(order.Id);

            using var mock = AutoMock.GetLoose();

            mock.Mock<IOrderRepository>()
                .Setup(x => x.GetByIdAsync(request.OrderId, ct))
                .ReturnsAsync(order);

            mock.Mock<IProductRepository>()
                .Setup(x => x.IncreaseStAsync(productId1, 2, ct))
                .ReturnsAsync(true);

            mock.Mock<IProductRepository>()
                .Setup(x => x.IncreaseStAsync(productId2, 3, ct))
                .ReturnsAsync(true);

            var handler = mock.Create<CancelOrderCommandHandler>();

            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.False(result.IsError);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.BeginTransactionAsync(ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.CommitTransactionAsync(ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
                    Times.Never);

            mock.Mock<IProductRepository>()
                .Verify(x => x.IncreaseStAsync(productId1, 2, ct), Times.Once);

            mock.Mock<IProductRepository>()
                .Verify(x => x.IncreaseStAsync(productId2, 3, ct), Times.Once);

        }

        [Fact]
        public async Task CancelOrderCommandHandler_StockRestorationFails_RollsBack()
        {
            //arrange
            var order = Order.Create(Guid.NewGuid()).Value;

            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            order.AddItem(productId1, "Product 1", 2, 10m);
            order.AddItem(productId2, "Product 2", 3, 20m);

            var request = new CancelOrderCommand(order.Id);

            using var mock = AutoMock.GetLoose();

            mock.Mock<IOrderRepository>()
                .Setup(x => x.GetByIdAsync(request.OrderId, ct))
                .ReturnsAsync(order);

            mock.Mock<IProductRepository>()
                .Setup(x => x.IncreaseStAsync(productId1, 2, ct))
                .ReturnsAsync(true);

            mock.Mock<IProductRepository>()
                .Setup(x => x.IncreaseStAsync(productId2, 3, ct))
                .ReturnsAsync(false);

            var handler = mock.Create<CancelOrderCommandHandler>();

            //act
            var result = await handler.Handle(request, ct);

            //assert
            Assert.True(result.IsError);

            Assert.Contains(
                ProductErrors.StockRestoreFailed(productId2),
                result.Errors);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.BeginTransactionAsync(ct), Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.RollbackTransactionAsync(CancellationToken.None),
                    Times.Once);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.SaveChangesAsync(ct), Times.Never);

            mock.Mock<IUnitOfWork>()
                .Verify(x => x.CommitTransactionAsync(ct), Times.Never);

           
        }
    }
}
