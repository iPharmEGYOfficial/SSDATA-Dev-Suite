namespace Ssdata.Api.Models;

public sealed class BarcodeEntryDto
{
    public string Barcode { get; init; } = string.Empty;
    public string? MainBarcode { get; init; }
    public string? BlockBarcode { get; init; }
}

public sealed class ItemDetailsDto
{
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string? ItemNameScientific { get; init; }
    public string UnitCode { get; init; } = string.Empty;
    public decimal ItemCostPrice { get; init; }
    public decimal ItemSalePrice { get; init; }
    public decimal UnitSalePrice { get; init; }
    public int ItemArchive { get; init; }
    public decimal TotalNowQty { get; init; }
    public List<BarcodeEntryDto> Barcodes { get; init; } = new();
}

public sealed class StockBalanceDto
{
    public string? StoreCode { get; init; }
    public string? BranchCode { get; init; }
    public decimal NowQty { get; init; }
    public decimal NowQtyOut { get; init; }
    public decimal NowQtyHq { get; init; }
    public decimal NowCostPrice { get; init; }
    public decimal RCostPrice { get; init; }
    public decimal OpenQty { get; init; }
}

public sealed class StockMovementDto
{
    public string? StoreCode { get; init; }
    public string? BranchCode { get; init; }
    public string? DocCode { get; init; }
    public decimal? DocNumber { get; init; }
    public DateTime? DocDate { get; init; }
    public decimal TransQty { get; init; }
    public decimal BonusQty { get; init; }
    public decimal RetQty { get; init; }
    public decimal NewQty { get; init; }
    public decimal TransPrice { get; init; }
    public decimal NewCostPrice { get; init; }
    public string? UserCode { get; init; }
}
