using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ssdata.Desktop;

public sealed class LookupEnvelope
{
    [JsonPropertyName("value")]
    public List<ItemSummaryDto> Value { get; init; } = new();

    [JsonPropertyName("Count")]
    public int Count { get; init; }
}

public sealed class ItemSummaryDto
{
    [JsonPropertyName("itemCode")]
    public string ItemCode { get; init; } = string.Empty;

    [JsonPropertyName("itemName")]
    public string ItemName { get; init; } = string.Empty;

    [JsonPropertyName("itemNameScientific")]
    public string? ItemNameScientific { get; init; }

    [JsonPropertyName("unitCode")]
    public string UnitCode { get; init; } = string.Empty;

    [JsonPropertyName("itemCostPrice")]
    public decimal ItemCostPrice { get; init; }

    [JsonPropertyName("itemSalePrice")]
    public decimal ItemSalePrice { get; init; }

    [JsonPropertyName("unitSalePrice")]
    public decimal UnitSalePrice { get; init; }

    [JsonPropertyName("barcode")]
    public string? Barcode { get; init; }

    [JsonPropertyName("totalNowQty")]
    public decimal TotalNowQty { get; init; }

    [JsonPropertyName("itemArchive")]
    public int ItemArchive { get; init; }
}

public sealed class StockBalanceDto
{
    [JsonPropertyName("storeCode")]
    public string? StoreCode { get; init; }

    [JsonPropertyName("branchCode")]
    public string? BranchCode { get; init; }

    [JsonPropertyName("nowQty")]
    public decimal NowQty { get; init; }

    [JsonPropertyName("nowCostPrice")]
    public decimal NowCostPrice { get; init; }

    [JsonPropertyName("rCostPrice")]
    public decimal RCostPrice { get; init; }

    [JsonPropertyName("openQty")]
    public decimal OpenQty { get; init; }
}

public sealed class StockMovementDto
{
    [JsonPropertyName("storeCode")]
    public string? StoreCode { get; init; }

    [JsonPropertyName("branchCode")]
    public string? BranchCode { get; init; }

    [JsonPropertyName("docCode")]
    public string? DocCode { get; init; }

    [JsonPropertyName("docNumber")]
    public decimal? DocNumber { get; init; }

    [JsonPropertyName("docDate")]
    public DateTime? DocDate { get; init; }

    [JsonPropertyName("transQty")]
    public decimal TransQty { get; init; }

    [JsonPropertyName("newQty")]
    public decimal NewQty { get; init; }

    [JsonPropertyName("transPrice")]
    public decimal TransPrice { get; init; }

    [JsonPropertyName("userCode")]
    public string? UserCode { get; init; }
}

public sealed class SsdataApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SsdataApiClient(string baseUrl)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public async Task<List<ItemSummaryDto>> LookupAsync(string query, CancellationToken ct = default)
    {
        var url = $"api/dev/items/lookup?q={Uri.EscapeDataString(query)}";
        using var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        var raw = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(raw);

        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<ItemSummaryDto>>(raw, JsonOpts) ?? new();
        }

        if (doc.RootElement.TryGetProperty("value", out var valElem) && valElem.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<ItemSummaryDto>>(valElem.GetRawText(), JsonOpts) ?? new();
        }

        return new();
    }

    public async Task<List<ItemSummaryDto>> SearchByNameAsync(string name, bool includeArchived = false, CancellationToken ct = default)
    {
        var url = $"api/dev/items/search?name={Uri.EscapeDataString(name)}&includeArchived={includeArchived.ToString().ToLowerInvariant()}";
        return await _http.GetFromJsonAsync<List<ItemSummaryDto>>(url, JsonOpts, ct) ?? new();
    }

    public async Task<List<StockBalanceDto>> GetStockAsync(string itemCode, CancellationToken ct = default)
    {
        var url = $"api/dev/items/{Uri.EscapeDataString(itemCode)}/stock";
        return await _http.GetFromJsonAsync<List<StockBalanceDto>>(url, JsonOpts, ct) ?? new();
    }

    public async Task<List<StockMovementDto>> GetMovementsAsync(string itemCode, int top = 20, CancellationToken ct = default)
    {
        var url = $"api/dev/items/{Uri.EscapeDataString(itemCode)}/movements?top={top}";
        return await _http.GetFromJsonAsync<List<StockMovementDto>>(url, JsonOpts, ct) ?? new();
    }
}
