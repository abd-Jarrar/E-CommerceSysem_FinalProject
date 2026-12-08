using E_Commerce.Application.Products.Commands.CreateProduct;
using E_Commerce.Application.Products.Commands.DeleteProduct;
using E_Commerce.Application.Products.Commands.IncreaseStock;
using E_Commerce.Application.Products.Commands.UpdateProduct;
using E_Commerce.Application.Products.Queries.GetProduct;
using E_Commerce.Application.Products.Queries.SearchProducts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductController(ISender sender) :ApiController
    {
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id,CancellationToken ct)
        {
            var result = await sender.Send(new GetProductQuery(id), ct);
            return result.Match(
                product => Ok(product),
                errors => Problem(errors));
        }
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var result = await sender.Send(new DeleteProductCommand(id), ct);
            return result.Match(
                product => Ok(product),
                errors => Problem(errors));
        }
        [HttpPost]
        public async Task<IActionResult> Create(CreateProductCommand command,CancellationToken ct)
        {
            var result = await sender.Send(command, ct);
            return result.Match(
                product => CreatedAtAction(nameof(GetById), new { id = product.Id }, product),
                errors => Problem(errors));

        }
        [HttpPut("{id:guid}/increase-stock")]
        public async Task<IActionResult> IncreaseStock(Guid id,IncreaseStockCommand command,CancellationToken ct)
        {
            var result = await sender.Send(new IncreaseStockCommand(id, command.Quantity));
            return result.Match(
                product => Ok(product),
                errors => Problem(errors));
        }
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id,UpdateProductCommand request,CancellationToken ct)
        {
            var result = await sender.Send(new UpdateProductCommand(id, request.Name, request.Price), ct);
            return result.Match(
                product => Ok(product),
                errors => Problem(errors));
        }
        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] SearchProductsQuery query, CancellationToken ct)
        {
            var result = await sender.Send(query, ct);
            return result.Match(
                products => Ok(products),
                errors => Problem(errors));
        }
    }
}
