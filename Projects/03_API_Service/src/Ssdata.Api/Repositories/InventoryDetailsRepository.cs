using System.Data;
using Microsoft.Data.SqlClient;
using Ssdata.Api.Models;

namespace Ssdata.Api.Repositories;

public sealed class InventoryDetailsRepository
{
    private readonly string _connectionString;

    public InventoryDetailsRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<ItemLookupDto>> SearchByNameAsync(
        string name,
        bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Array.Empty<ItemLookupDto>();
        }

        const string sql = """
            WITH StockAgg AS (
                SELECT
                    s.itemcode,
                    SUM(CAST(ISNULL(s.nowqty, 0) AS decimal(18, 4))) AS TotalNowQty
                FROM dbo.stkbal s
                GROUP BY s.itemcode
            )
            SELECT TOP (50)
                i.itemcode                  AS ItemCode,
                i.itemname                  AS ItemName,
                i.itemname_scientific       AS ItemNameScientific,
                i.unitcode                  AS UnitCode,
                CAST(ISNULL(i.itemcostprice, 0) AS decimal(18, 4)) AS ItemCostPrice,
                CAST(ISNULL(i.itemsaleprice, 0) AS decimal(18, 4)) AS ItemSalePrice,
                CAST(ISNULL(i.unitsaleprice, 0) AS decimal(18, 4)) AS UnitSalePrice,
                b.itembarcode               AS Barcode,
                b.mainbarcode               AS MainBarcode,
                b.blockbarcode              AS BlockBarcode,
                CAST(ISNULL(st.TotalNowQty, 0) AS decimal(18, 4)) AS TotalNowQty,
                CAST(ISNULL(i.itemarchive, 0) AS int) AS ItemArchive
            FROM dbo.items i
            LEFT JOIN dbo.itembarcode b
                ON b.itemcode = i.itemcode
               AND ISNULL(b.blockbarcode, '0') <> '1'
               AND ISNULL(b.mainbarcode, '0') = '1'
            LEFT JOIN StockAgg st
                ON st.itemcode = i.itemcode
            WHERE
                (@IncludeArchived = 1 OR ISNULL(i.itemarchive, 0) = 0)
                AND (
                    i.itemname LIKE '%' + @Name + '%'
                    OR i.itemname_scientific LIKE '%' + @Name + '%'
                    OR i.itemsearchkey LIKE '%' + @Name + '%'
                )
            ORDER BY i.itemname;
            """;

        var list = new List<ItemLookupDto>();

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Name", SqlDbType.VarChar, 200).Value = name.Trim();
        cmd.Parameters.Add("@IncludeArchived", SqlDbType.Bit).Value = includeArchived;

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var archiveInt = reader["ItemArchive"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ItemArchive"]);
            list.Add(new ItemLookupDto
            {
                ItemCode = reader["ItemCode"]?.ToString() ?? string.Empty,
                ItemName = reader["ItemName"]?.ToString() ?? string.Empty,
                ItemNameScientific = reader["ItemNameScientific"] == DBNull.Value ? null : reader["ItemNameScientific"]?.ToString(),
                UnitCode = reader["UnitCode"]?.ToString() ?? string.Empty,
                ItemCostPrice = reader["ItemCostPrice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["ItemCostPrice"]),
                ItemSalePrice = reader["ItemSalePrice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["ItemSalePrice"]),
                UnitSalePrice = reader["UnitSalePrice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["UnitSalePrice"]),
                Barcode = reader["Barcode"] == DBNull.Value ? null : reader["Barcode"]?.ToString(),
                MainBarcode = reader["MainBarcode"] == DBNull.Value ? null : reader["MainBarcode"]?.ToString(),
                BlockBarcode = reader["BlockBarcode"] == DBNull.Value ? null : reader["BlockBarcode"]?.ToString(),
                TotalNowQty = reader["TotalNowQty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["TotalNowQty"]),
                ItemArchive = (byte)Math.Clamp(archiveInt, 0, 255)
            });
        }

        return list;
    }

    public async Task<ItemDetailsDto?> GetItemDetailsAsync(string itemCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return null;
        }

        const string itemSql = """
            SELECT TOP (1)
                i.itemcode,
                i.itemname,
                i.itemname_scientific,
                i.unitcode,
                CAST(ISNULL(i.itemcostprice, 0) AS decimal(18, 4)) AS itemcostprice,
                CAST(ISNULL(i.itemsaleprice, 0) AS decimal(18, 4)) AS itemsaleprice,
                CAST(ISNULL(i.unitsaleprice, 0) AS decimal(18, 4)) AS unitsaleprice,
                CAST(ISNULL(i.itemarchive, 0) AS int) AS itemarchive,
                (
                    SELECT CAST(ISNULL(SUM(CAST(ISNULL(s.nowqty, 0) AS decimal(18, 4))), 0) AS decimal(18, 4))
                    FROM dbo.stkbal s
                    WHERE s.itemcode = i.itemcode
                ) AS TotalNowQty
            FROM dbo.items i
            WHERE i.itemcode = @ItemCode;
            """;

        const string barcodesSql = """
            SELECT
                b.itembarcode,
                b.mainbarcode,
                b.blockbarcode
            FROM dbo.itembarcode b
            WHERE b.itemcode = @ItemCode
              AND ISNULL(b.blockbarcode, '0') <> '1'
            ORDER BY ISNULL(b.mainbarcode, '0') DESC, b.itembarcode;
            """;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        ItemDetailsDto? details = null;
        await using (var cmd = new SqlCommand(itemSql, conn))
        {
            cmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode.Trim();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                details = new ItemDetailsDto
                {
                    ItemCode = reader["itemcode"]?.ToString() ?? string.Empty,
                    ItemName = reader["itemname"]?.ToString() ?? string.Empty,
                    ItemNameScientific = reader["itemname_scientific"] == DBNull.Value ? null : reader["itemname_scientific"]?.ToString(),
                    UnitCode = reader["unitcode"]?.ToString() ?? string.Empty,
                    ItemCostPrice = reader["itemcostprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["itemcostprice"]),
                    ItemSalePrice = reader["itemsaleprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["itemsaleprice"]),
                    UnitSalePrice = reader["unitsaleprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["unitsaleprice"]),
                    ItemArchive = reader["itemarchive"] == DBNull.Value ? 0 : Convert.ToInt32(reader["itemarchive"]),
                    TotalNowQty = reader["TotalNowQty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["TotalNowQty"])
                };
            }
        }

        if (details is null)
        {
            return null;
        }

        await using (var bCmd = new SqlCommand(barcodesSql, conn))
        {
            bCmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode.Trim();
            await using var bReader = await bCmd.ExecuteReaderAsync(cancellationToken);
            while (await bReader.ReadAsync(cancellationToken))
            {
                details.Barcodes.Add(new BarcodeEntryDto
                {
                    Barcode = bReader["itembarcode"]?.ToString() ?? string.Empty,
                    MainBarcode = bReader["mainbarcode"] == DBNull.Value ? null : bReader["mainbarcode"]?.ToString(),
                    BlockBarcode = bReader["blockbarcode"] == DBNull.Value ? null : bReader["blockbarcode"]?.ToString()
                });
            }
        }

        return details;
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(
        string itemCode,
        string? storeCode = null,
        string? branchCode = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Array.Empty<StockBalanceDto>();
        }

        const string sql = """
            SELECT
                s.storecode,
                s.branchcode,
                CAST(ISNULL(s.nowqty, 0) AS decimal(18, 4)) AS nowqty,
                CAST(ISNULL(s.nowqtyout, 0) AS decimal(18, 4)) AS nowqtyout,
                CAST(ISNULL(s.nowqtyhq, 0) AS decimal(18, 4)) AS nowqtyhq,
                CAST(ISNULL(s.nowcostprice, 0) AS decimal(18, 4)) AS nowcostprice,
                CAST(ISNULL(s.rcostprice, 0) AS decimal(18, 4)) AS rcostprice,
                CAST(ISNULL(s.openqty, 0) AS decimal(18, 4)) AS openqty
            FROM dbo.stkbal s
            WHERE s.itemcode = @ItemCode
              AND (@StoreCode IS NULL OR @StoreCode = '' OR s.storecode = @StoreCode)
              AND (@BranchCode IS NULL OR @BranchCode = '' OR s.branchcode = @BranchCode)
            ORDER BY s.branchcode, s.storecode;
            """;

        var list = new List<StockBalanceDto>();

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode.Trim();
        cmd.Parameters.Add("@StoreCode", SqlDbType.VarChar, 50).Value = (object?)storeCode?.Trim() ?? DBNull.Value;
        cmd.Parameters.Add("@BranchCode", SqlDbType.VarChar, 50).Value = (object?)branchCode?.Trim() ?? DBNull.Value;

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new StockBalanceDto
            {
                StoreCode = reader["storecode"] == DBNull.Value ? null : reader["storecode"]?.ToString(),
                BranchCode = reader["branchcode"] == DBNull.Value ? null : reader["branchcode"]?.ToString(),
                NowQty = reader["nowqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["nowqty"]),
                NowQtyOut = reader["nowqtyout"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["nowqtyout"]),
                NowQtyHq = reader["nowqtyhq"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["nowqtyhq"]),
                NowCostPrice = reader["nowcostprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["nowcostprice"]),
                RCostPrice = reader["rcostprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["rcostprice"]),
                OpenQty = reader["openqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["openqty"])
            });
        }

        return list;
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(
        string itemCode,
        int top = 30,
        string? storeCode = null,
        string? branchCode = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Array.Empty<StockMovementDto>();
        }

        var safeTop = Math.Clamp(top, 1, 200);

        string sql = $"""
            SELECT TOP ({safeTop})
                t.storecode,
                t.branchcode,
                t.doccode,
                t.docnumber,
                t.docdate,
                CAST(ISNULL(t.transqty, 0) AS decimal(18, 4)) AS transqty,
                CAST(ISNULL(t.bonusqty, 0) AS decimal(18, 4)) AS bonusqty,
                CAST(ISNULL(t.retqty, 0) AS decimal(18, 4)) AS retqty,
                CAST(ISNULL(t.newqty, 0) AS decimal(18, 4)) AS newqty,
                CAST(ISNULL(t.transprice, 0) AS decimal(18, 4)) AS transprice,
                CAST(ISNULL(t.newcostprice, 0) AS decimal(18, 4)) AS newcostprice,
                t.usercode
            FROM dbo.stktrans t
            WHERE t.itemcode = @ItemCode
              AND (@StoreCode IS NULL OR @StoreCode = '' OR t.storecode = @StoreCode)
              AND (@BranchCode IS NULL OR @BranchCode = '' OR t.branchcode = @BranchCode)
            ORDER BY t.docdate DESC, t.trans_time DESC;
            """;

        var list = new List<StockMovementDto>();

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode.Trim();
        cmd.Parameters.Add("@StoreCode", SqlDbType.VarChar, 50).Value = (object?)storeCode?.Trim() ?? DBNull.Value;
        cmd.Parameters.Add("@BranchCode", SqlDbType.VarChar, 50).Value = (object?)branchCode?.Trim() ?? DBNull.Value;

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new StockMovementDto
            {
                StoreCode = reader["storecode"] == DBNull.Value ? null : reader["storecode"]?.ToString(),
                BranchCode = reader["branchcode"] == DBNull.Value ? null : reader["branchcode"]?.ToString(),
                DocCode = reader["doccode"] == DBNull.Value ? null : reader["doccode"]?.ToString(),
                DocNumber = reader["docnumber"] == DBNull.Value ? null : Convert.ToDecimal(reader["docnumber"]),
                DocDate = reader["docdate"] == DBNull.Value ? null : Convert.ToDateTime(reader["docdate"]),
                TransQty = reader["transqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["transqty"]),
                BonusQty = reader["bonusqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["bonusqty"]),
                RetQty = reader["retqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["retqty"]),
                NewQty = reader["newqty"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["newqty"]),
                TransPrice = reader["transprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["transprice"]),
                NewCostPrice = reader["newcostprice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["newcostprice"]),
                UserCode = reader["usercode"] == DBNull.Value ? null : reader["usercode"]?.ToString()
            });
        }

        return list;
    }
}
