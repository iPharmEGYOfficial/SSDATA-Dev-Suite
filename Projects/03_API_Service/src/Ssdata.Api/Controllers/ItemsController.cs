using Microsoft.AspNetCore.Mvc;
using Ssdata.Api.Repositories;

namespace Ssdata.Api.Controllers;

[ApiController]
[Route("api/dev/items")]
public sealed class ItemsController : ControllerBase
{
    private readonly ItemLookupRepository _repository;

    public ItemsController(ItemLookupRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(new { message = "Query parameter 'q' (barcode, itemcode, or name) is required." });
        }

        var items = await _repository.SearchAsync(q, cancellationToken);
        return Ok(items);
    }
}
