using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using StoreServer.models.DTO;
using StoreServer.Services;

namespace StoreServer.Controllers
{
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _service;

        public ProductsController(IProductService service)
        {
            _service = service;
        }

        [HttpGet]
        [MapToApiVersion("1.0")]
        [ProducesResponseType(typeof(List<ProductDTO>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                var (items, total) = await _service.GetAllAsync(page, pageSize, cancellationToken);
                Response.Headers["X-Total-Count"] = total.ToString();
                return Ok(items);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [MapToApiVersion("2.0")]
        [ProducesResponseType(typeof(ProductPageV2DTO), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllV2(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                var (items, total) = await _service.GetAllAsync(page, pageSize, cancellationToken);
                Response.Headers["X-Total-Count"] = total.ToString();
                return Ok(new ProductPageV2DTO
                {
                    Items = items,
                    Total = total,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpGet("{id}")]
        [MapToApiVersion("1.0")]
        [MapToApiVersion("2.0")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
        {
            var item = await _service.GetByIdAsync(id, cancellationToken);
            if (item == null)
            {
                return NotFound();
            }

            return Ok(item);
        }

        [Authorize(Policy = "ManageProducts")]
        [HttpPost]
        [MapToApiVersion("1.0")]
        [MapToApiVersion("2.0")]
        public async Task<IActionResult> Create(CreateProductDTO dto, CancellationToken cancellationToken = default)
        {
            try
            {
                var item = await _service.CreateAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetById), new RouteValueDictionary
                {
                    ["id"] = item.IdProduct,
                    ["api-version"] = HttpContext.GetRequestedApiVersion()?.ToString()
                }, item);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }

        [Authorize(Policy = "ManageProducts")]
        [HttpPut("{id}")]
        [MapToApiVersion("1.0")]
        [MapToApiVersion("2.0")]
        public async Task<IActionResult> Update(int id, UpdateProductDTO dto, CancellationToken cancellationToken = default)
        {
            try
            {
                var item = await _service.UpdateAsync(id, dto, cancellationToken);
                if (item == null)
                {
                    return NotFound();
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }

        [Authorize(Policy = "ManageProducts")]
        [HttpPatch("{id}")]
        [MapToApiVersion("1.0")]
        [MapToApiVersion("2.0")]
        public async Task<IActionResult> Patch(int id, PatchProductDTO dto, CancellationToken cancellationToken = default)
        {
            try
            {
                var item = await _service.PatchAsync(id, dto, cancellationToken);
                if (item == null)
                {
                    return NotFound();
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }

        [Authorize(Policy = "ManageProducts")]
        [HttpDelete("{id}")]
        [MapToApiVersion("1.0")]
        [MapToApiVersion("2.0")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
        {
            try
            {
                var deleted = await _service.DeleteAsync(id, cancellationToken);
                if (!deleted)
                {
                    return NotFound();
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = ex.Message
                });
            }
        }
    }
}
