using E_Commerce.Application.Customers.Queries;
using E_Commerce.Application.Orders.Commands.CancelOrder;
using E_Commerce.Application.Orders.Commands.CreateOrder;
using E_Commerce.Application.Orders.Queries.GetOrder;
using E_Commerce.Application.Orders.Queries.SearchOrder;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrderController(ISender sender) : ApiController
    {
        [HttpGet("{id:guid}")]
        public  async Task<IActionResult> GetById(Guid id,CancellationToken ct)
        {
            var result = await sender.Send(new GetOrderQuery(id), ct);
            return result.Match(
            order => Ok(order),
            errors => Problem(errors));
        }
        [HttpPost("{id:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        {
            var result = await sender.Send(new CancelOrderCommand(id), ct);
            return result.Match(
                _ => NoContent(),
                errors => Problem(errors));
        }
        [HttpPost]
        public async Task<IActionResult> Create(CreateOrderCommand command, CancellationToken ct)
        {
            var result = await sender.Send(command, ct);

            return result.Match(
                order => CreatedAtAction(nameof(GetById), new { id = order.Id }, order),
                errors => Problem(errors));
        }
        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] SearchOrdersQuery query, CancellationToken ct)
        {
            var result = await sender.Send(query, ct);

            return result.Match(
                orders => Ok(orders),
                errors => Problem(errors));
        }

    }
}
