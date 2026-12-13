using E_Commerce.Application.Customers.Commands.CreateCustomer;
using E_Commerce.Application.Customers.Commands.UpdateCustomer;
using E_Commerce.Application.Customers.Queries;
using E_Commerce.Application.IntegrationTests.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestPlatform.CommunicationUtilities.DataCollection;
using System;
using System.Collections.Generic;
using System.Text;

namespace E_Commerce.Application.IntegrationTests
{
    public class CustomerTests : BaseIntegrationTest
    {
        private readonly CancellationToken ct= new CancellationToken();
        public CustomerTests(IntegrationTestWebAppFactory factory) : base(factory)
        {
        }
        [Fact]
        public async Task CreateCustomer_WhenNameIsEmpty_ShouldFail()
        {
            //arrange
            var command = new CreateCustomerCommand("", "abood@gmail.com",false);
            //act
            var act = async () =>
            {
                 await Sender.Send(command, ct);
            };
            //assert
            var exception = await Assert.ThrowsAsync<ValidationException>(act);
            Assert.Contains("Customer name is required", exception.Message);
        }
        [Fact]
        public async Task CreateCustomer_WhenEmailIsEmpty_ShouldFail()
        {
            //arrange
            var command = new CreateCustomerCommand("abood", "", false);
            //act
            var act = async () =>
            {
                await Sender.Send(command, ct);
            };
            //assert
            var exception = await Assert.ThrowsAsync<ValidationException>(act);
            Assert.Contains("Customer email is invalid.", exception.Message);
        }
        [Fact]
        public async Task CreateCustomer_ShouldSaveCustomer_WhenDataIsValid()
        {
            // Arrange
            var email = "test@test.com";
            var command = new CreateCustomerCommand("Abood", email, true);

            // Act
            var result = await Sender.Send(command);

            // Assert
            Assert.False(result.IsError);
            var customer = await dbContext.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == result.Value.Id);

            Assert.NotNull(customer);
            Assert.Equal("Abood", customer.Name);
            Assert.Equal(email, customer.Email);
            Assert.True(customer.IsVip);
        }
        ///////////////////
        [Fact]
        public async Task UpdateCustomer_EmptyName_ShouldFail()
        {
            // arrange
            var command = new UpdateCustomerCommand(Guid.NewGuid(), "", "email@gmail.com", true);

            // act
            var act = async () => await Sender.Send(command, ct);

            // assert
            var exception = await Assert.ThrowsAsync<ValidationException>(act);
            Assert.Contains("Customer name is required", exception.Message);
        }
        [Fact]
        public async Task UpdateCustomer_EmptyEmail_ShouldFail()
        {
            // arrange
            var command = new UpdateCustomerCommand(Guid.NewGuid(), "abood", "", true);

            // act
            var act = async () => await Sender.Send(command, ct);

            // assert
            var exception = await Assert.ThrowsAsync<ValidationException>(act);
            Assert.Contains("Customer email is invalid.", exception.Message);
        }
        [Fact]
        public async Task UpdateCustomer_NotFoundCustomer_ShouldFail()
        {
            // arrange
            var command = new UpdateCustomerCommand(Guid.NewGuid(), "abood", "abood@gmail.com", true);

            // act
            var result= await Sender.Send(command, ct);

            // assert
            Assert.False(result.IsSuccess);
            Assert.Contains("not found", result.TopError.Description);
        }
        [Fact]
        public async Task UpdateCustomer_ValidData_CustomerDto()
        {
            // arrange
            
            var result1=await Sender.Send(new CreateCustomerCommand("customer1","customer1@gmail.com",true), ct);
            var guid=result1.Value.Id;
            var command = new UpdateCustomerCommand(guid, "abood", "abood@gmail.com", true);

            // act
            var result2= await Sender.Send(command, ct);

            // assert
            Assert.Equal("abood", result2.Value.Name);
            Assert.Equal("abood@gmail.com", result2.Value.Email);


        }
        //////////
        [Fact]
        public async Task GetCustomerById_NotFound_CustomerNotFound()
        {
            // arrange
            var command = new GetCustomerQuery(Guid.NewGuid());

            // act
            var result = await Sender.Send(command, ct);

            // assert
            Assert.False(result.IsSuccess);
            Assert.Contains("not found", result.TopError.Description);
        }
        //////////
        [Fact]
        public async Task GetCustomerById_ValidData_CustomerDto()
        {
            // arrange
            var result1 = await Sender.Send(new CreateCustomerCommand("customer1", "customer2@gmail.com", true), ct);
            var guid = result1.Value.Id;
            var command = new GetCustomerQuery(guid);
            

            // act
            var result2 = await Sender.Send(command, ct);

            // assert
            Assert.True(result2.IsSuccess);
            Assert.Equal("customer1", result2.Value.Name);
            Assert.Equal("customer2@gmail.com", result2.Value.Email);

        }

    }
}
