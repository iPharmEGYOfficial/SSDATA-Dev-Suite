namespace Ssdata.Api.Models;

public sealed class ItemLookupDto
{
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameScientific { get; init; }
    public string UnitCode { get; init; } = string.Empty;
    public decimal ItemCostPrice { get; init; }
    public decimal ItemSalePrice { get; init; }
    public decimal UnitSalePrice { get; init; }
    public string? Barcode { get; init; }
    public string? MainBarcode { get; init; }
    public string? BlockBarcode { get; init; }
    public decimal TotalNowQty { get; init; }
    public byte ItemArchive { get; init; }
}
