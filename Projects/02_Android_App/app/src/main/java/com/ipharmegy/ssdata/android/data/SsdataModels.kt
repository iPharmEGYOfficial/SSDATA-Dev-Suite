package com.ipharmegy.ssdata.android.data

import com.google.gson.annotations.SerializedName

data class ItemSummaryDto(
    @SerializedName("itemCode") val itemCode: String = "",
    @SerializedName("itemName") val itemName: String = "",
    @SerializedName("itemNameScientific") val itemNameScientific: String? = null,
    @SerializedName("unitCode") val unitCode: String = "",
    @SerializedName("itemCostPrice") val itemCostPrice: Double = 0.0,
    @SerializedName("itemSalePrice") val itemSalePrice: Double = 0.0,
    @SerializedName("unitSalePrice") val unitSalePrice: Double = 0.0,
    @SerializedName("barcode") val barcode: String? = null,
    @SerializedName("totalNowQty") val totalNowQty: Double = 0.0,
    @SerializedName("itemArchive") val itemArchive: Int = 0
)

data class StockBalanceDto(
    @SerializedName("storeCode") val storeCode: String? = null,
    @SerializedName("branchCode") val branchCode: String? = null,
    @SerializedName("nowQty") val nowQty: Double = 0.0,
    @SerializedName("nowCostPrice") val nowCostPrice: Double = 0.0,
    @SerializedName("rCostPrice") val rCostPrice: Double = 0.0,
    @SerializedName("openQty") val openQty: Double = 0.0
)

data class StockMovementDto(
    @SerializedName("storeCode") val storeCode: String? = null,
    @SerializedName("branchCode") val branchCode: String? = null,
    @SerializedName("docCode") val docCode: String? = null,
    @SerializedName("docNumber") val docNumber: Double? = null,
    @SerializedName("docDate") val docDate: String? = null,
    @SerializedName("transQty") val transQty: Double = 0.0,
    @SerializedName("newQty") val newQty: Double = 0.0,
    @SerializedName("transPrice") val transPrice: Double = 0.0,
    @SerializedName("userCode") val userCode: String? = null
)
