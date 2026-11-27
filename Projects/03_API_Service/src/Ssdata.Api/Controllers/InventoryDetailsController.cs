using Microsoft.AspNetCore.Mvc;
using Ssdata.Api.Repositories;

namespace Ssdata.Api.Controllers;

[ApiController]
[Route("api/dev/items")]
public sealed class InventoryDetailsController : ControllerBase
{
    private readonly InventoryDetailsRepository _repository;

    public InventoryDetailsController(InventoryDetailsRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchByName(
        [FromQuery] string name,
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Query parameter 'name' is required." });
        }

        var items = await _repository.SearchByNameAsync(name, includeArchived, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{itemCode}")]
    public async Task<IActionResult> GetItemByCode(
        [FromRoute] string itemCode,
        CancellationToken cancellationToken = default)
    {
        var item = await _repository.GetItemDetailsAsync(itemCode, cancellationToken);
        if (item is null)
        {
            return NotFound(new { message = $"Item '{itemCode}' was not found in SOFTECHDB9_DEV." });
        }

        return Ok(item);
    }

    [HttpGet("{itemCode}/stock")]
    public async Task<IActionResult> GetItemStock(
        [FromRoute] string itemCode,
        [FromQuery] string? storeCode = null,
        [FromQuery] string? branchCode = null,
        CancellationToken cancellationToken = default)
    {
        var stock = await _repository.GetStockBalancesAsync(itemCode, storeCode, branchCode, cancellationToken);
        return Ok(stock);
    }

    [HttpGet("{itemCode}/movements")]
    public async Task<IActionResult> GetItemMovements(
        [FromRoute] string itemCode,
        [FromQuery] int top = 30,
        [FromQuery] string? storeCode = null,
        [FromQuery] string? branchCode = null,
        CancellationToken cancellationToken = default)
    {
        var movements = await _repository.GetMovementsAsync(itemCode, top, storeCode, branchCode, cancellationToken);
        return Ok(movements);
    }
}
