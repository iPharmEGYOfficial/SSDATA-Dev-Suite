package com.ipharmegy.ssdata.android.data

import com.google.gson.JsonElement
import com.google.gson.JsonParser
import okhttp3.OkHttpClient
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory
import retrofit2.http.GET
import retrofit2.http.Path
import retrofit2.http.Query
import java.util.concurrent.TimeUnit

interface SsdataEndpoints {
    @GET("api/dev/items/lookup")
    suspend fun lookupRaw(@Query("q") query: String): JsonElement

    @GET("api/dev/items/search")
    suspend fun searchByName(
        @Query("name") name: String,
        @Query("includeArchived") includeArchived: Boolean = false
    ): List<ItemSummaryDto>

    @GET("api/dev/items/{itemCode}/stock")
    suspend fun getStock(@Path("itemCode") itemCode: String): List<StockBalanceDto>

    @GET("api/dev/items/{itemCode}/movements")
    suspend fun getMovements(
        @Path("itemCode") itemCode: String,
        @Query("top") top: Int = 20
    ): List<StockMovementDto>
}

class SsdataApiRepository(baseUrl: String) {
    private val normalizedUrl: String = run {
        val trimmed = baseUrl.trim()
        val withScheme = if (trimmed.startsWith("http://") || trimmed.startsWith("https://")) {
            trimmed
        } else {
            "http://"
        }
        if (withScheme.endsWith("/")) withScheme else "/"
    }

    private val okHttp = OkHttpClient.Builder()
        .connectTimeout(12, TimeUnit.SECONDS)
        .readTimeout(15, TimeUnit.SECONDS)
        .build()

    private val api: SsdataEndpoints = Retrofit.Builder()
        .baseUrl(normalizedUrl)
        .client(okHttp)
        .addConverterFactory(GsonConverterFactory.create())
        .build()
        .create(SsdataEndpoints::class.java)

    suspend fun lookup(query: String): List<ItemSummaryDto> {
        val element = api.lookupRaw(query)
        val gson = com.google.gson.Gson()
        return when {
            element.isJsonArray -> {
                val type = object : com.google.gson.reflect.TypeToken<List<ItemSummaryDto>>() {}.type
                gson.fromJson(element, type) ?: emptyList()
            }
            element.isJsonObject -> {
                val obj = element.asJsonObject
                val listElem = obj.get("value") ?: obj.get("Value") ?: JsonParser.parseString("[]")
                val type = object : com.google.gson.reflect.TypeToken<List<ItemSummaryDto>>() {}.type
                gson.fromJson(listElem, type) ?: emptyList()
            }
            else -> emptyList()
        }
    }

    suspend fun searchByName(name: String): List<ItemSummaryDto> = api.searchByName(name, false)
    suspend fun getStock(itemCode: String): List<StockBalanceDto> = api.getStock(itemCode)
    suspend fun getMovements(itemCode: String, top: Int = 20): List<StockMovementDto> = api.getMovements(itemCode, top)
}
