using System.Data;
using Microsoft.Data.SqlClient;
using Ssdata.Api.Models;

namespace Ssdata.Api.Repositories;

public sealed class ItemLookupRepository
{
    private readonly string _connectionString;

    public ItemLookupRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<ItemLookupDto>> SearchAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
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
                i.itemcode                AS ItemCode,
                i.itemname                AS ItemName,
                i.itemname_scientific     AS ItemNameScientific,
                i.unitcode                AS UnitCode,
                i.itemcostprice           AS ItemCostPrice,
                i.itemsaleprice           AS ItemSalePrice,
                i.unitsaleprice           AS UnitSalePrice,
                b.itembarcode             AS Barcode,
                b.mainbarcode             AS MainBarcode,
                b.blockbarcode            AS BlockBarcode,
                ISNULL(st.TotalNowQty, 0) AS TotalNowQty,
                i.itemarchive             AS ItemArchive
            FROM dbo.items i
            LEFT JOIN dbo.itembarcode b
                ON b.itemcode = i.itemcode
               AND ISNULL(b.blockbarcode, '0') <> '1'
            LEFT JOIN StockAgg st
                ON st.itemcode = i.itemcode
            WHERE
                b.itembarcode = @SearchTerm
                OR i.itemcode = @SearchTerm
                OR i.itembarcode = @SearchTerm
                OR i.gtin = @SearchTerm
                OR i.itemname LIKE '%' + @SearchTerm + '%'
                OR i.itemsearchkey LIKE '%' + @SearchTerm + '%'
            ORDER BY
                CASE
                    WHEN b.itembarcode = @SearchTerm THEN 0
                    WHEN i.itemcode = @SearchTerm THEN 1
                    ELSE 2
                END,
                ISNULL(b.mainbarcode, '0') DESC,
                i.itemname;
            """;

        var results = new List<ItemLookupDto>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.CommandType = CommandType.Text;
        command.Parameters.Add("@SearchTerm", SqlDbType.VarChar, 200).Value = searchTerm.Trim();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new ItemLookupDto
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
                ItemArchive = reader["ItemArchive"] == DBNull.Value ? (byte)0 : Convert.ToByte(reader["ItemArchive"])
            });
        }

        return results;
    }
}
