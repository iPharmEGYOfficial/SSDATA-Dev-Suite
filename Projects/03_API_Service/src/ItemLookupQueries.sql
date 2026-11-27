-- Target Dev DB Only: SOFTECHDB9_DEV on .\SSDATA_DEV
-- Parameters expected: @SearchTerm (varchar(200))

WITH StockAgg AS (
    SELECT
        s.itemcode,
        SUM(CAST(ISNULL(s.nowqty, 0) AS decimal(18, 4))) AS TotalNowQty
    FROM dbo.stkbal s
    GROUP BY s.itemcode
)
SELECT TOP (50)
    i.itemcode              AS ItemCode,
    i.itemname              AS ItemName,
    i.itemname_scientific   AS ItemNameScientific,
    i.unitcode              AS UnitCode,
    i.itemcostprice         AS ItemCostPrice,
    i.itemsaleprice         AS ItemSalePrice,
    i.unitsaleprice         AS UnitSalePrice,
    b.itembarcode           AS Barcode,
    b.mainbarcode           AS MainBarcode,
    b.blockbarcode          AS BlockBarcode,
    ISNULL(st.TotalNowQty, 0) AS TotalNowQty,
    i.itemarchive           AS ItemArchive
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
