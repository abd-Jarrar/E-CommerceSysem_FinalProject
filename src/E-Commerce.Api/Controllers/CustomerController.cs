using E_Commerce.Application.Customers.Commands.CreateCustomer;
using E_Commerce.Application.Customers.Commands.UpdateCustomer;
using E_Commerce.Application.Customers.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers
{
    [ApiController]
    [Route("api/customers")]
    public class CustomerController(ISender sender) : ApiController
    {
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id,CancellationToken ct)
        {
            var result = await sender.Send(new GetCustomerQuery(id), ct);
            return result.Match(
            customer => Ok(customer),
            errors => Problem(errors));
        }
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, UpdateCustomerCommand request, CancellationToken ct)
        {
            var command = new UpdateCustomerCommand(id, request.Name, request.Email, request.IsVip);

            var result = await sender.Send(command, ct);

            return result.Match(
                customer => Ok(customer),
                errors => Problem(errors));

        }
        [HttpPost]
        public async Task<IActionResult> Create(CreateCustomerCommand command, CancellationToken ct)
        {
            var result = await sender.Send(command, ct);

            return result.Match(
                customer => CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer),
                errors => Problem(errors));
        }
    }
}
