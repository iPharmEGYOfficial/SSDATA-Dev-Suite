package com.ipharmegy.ssdata.android.ui

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalLayoutDirection
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import com.ipharmegy.ssdata.android.data.*
import kotlinx.coroutines.launch

@Composable
fun SsdataLookupScreen() {
    val scope = rememberCoroutineScope()

    var baseUrl by remember { mutableStateOf("http://10.0.2.2:5099") }
    var searchQuery by remember { mutableStateOf("6222017015288") }
    var statusText by remember { mutableStateOf("جاهز — اضبط عنوان الـ API ثم ابحث") }
    var isLoading by remember { mutableStateOf(false) }

    var items by remember { mutableStateOf<List<ItemSummaryDto>>(emptyList()) }
    var selectedItem by remember { mutableStateOf<ItemSummaryDto?>(null) }
    var stockList by remember { mutableStateOf<List<StockBalanceDto>>(emptyList()) }
    var movements by remember { mutableStateOf<List<StockMovementDto>>(emptyList()) }

    fun loadDetails(item: ItemSummaryDto) {
        selectedItem = item
        scope.launch {
            isLoading = true
            statusText = "جاري تحميل أرصدة وحركات ..."
            try {
                val repo = SsdataApiRepository(baseUrl)
                stockList = repo.getStock(item.itemCode)
                movements = repo.getMovements(item.itemCode, 15)
                statusText = "تم تحميل بيانات الصنف "
            } catch (ex: Exception) {
                statusText = "تعذر تحميل التفاصيل: "
            } finally {
                isLoading = false
            }
        }
    }

    fun runSearch(byName: Boolean) {
        val q = searchQuery.trim()
        if (q.isEmpty()) return
        scope.launch {
            isLoading = true
            statusText = if (byName) "جاري البحث بالاسم عن: " else "جاري البحث الشامل عن: "
            try {
                val repo = SsdataApiRepository(baseUrl)
                val result = if (byName) repo.searchByName(q) else repo.lookup(q)
                items = result
                statusText = "تم العثور على  نتيجة"
                if (result.isNotEmpty()) {
                    loadDetails(result.first())
                } else {
                    selectedItem = null
                    stockList = emptyList()
                    movements = emptyList()
                }
            } catch (ex: Exception) {
                statusText = "خطأ اتصال بالـ API: "
            } finally {
                isLoading = false
            }
        }
    }

    CompositionLocalProvider(LocalLayoutDirection provides LayoutDirection.Rtl) {
        Scaffold(
            topBar = {
                Surface(tonalElevation = 2.dp) {
                    Column(modifier = Modifier.fillMaxWidth().padding(12.dp)) {
                        Text(
                            text = "SSDATA DEV Android • SOFTECHDB9_DEV",
                            style = MaterialTheme.typography.titleMedium,
                            fontWeight = FontWeight.Bold
                        )
                        Text(
                            text = "بيئة تطوير معزولة (قراءة وبحث فقط)",
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.primary
                        )
                    }
                }
            }
        ) { innerPadding ->
            LazyColumn(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(innerPadding)
                    .padding(horizontal = 12.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp),
                contentPadding = PaddingValues(vertical = 12.dp)
            ) {
                item {
                    OutlinedTextField(
                        value = baseUrl,
                        onValueChange = { baseUrl = it },
                        label = { Text("رابط Ssdata.Api (مثال: http://10.0.2.2:5099 أو IP الجهاز)") },
                        singleLine = true,
                        modifier = Modifier.fillMaxWidth()
                    )
                }

                item {
                    OutlinedTextField(
                        value = searchQuery,
                        onValueChange = { searchQuery = it },
                        label = { Text("الباركود أو كود الصنف أو اسم الصنف") },
                        singleLine = true,
                        modifier = Modifier.fillMaxWidth()
                    )
                }

                item {
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        Button(
                            onClick = { runSearch(byName = false) },
                            enabled = !isLoading,
                            modifier = Modifier.weight(1f)
                        ) {
                            Text("بحث شامل")
                        }
                        OutlinedButton(
                            onClick = { runSearch(byName = true) },
                            enabled = !isLoading,
                            modifier = Modifier.weight(1f)
                        ) {
                            Text("بحث بالاسم")
                        }
                    }
                }

                item {
                    Row(
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        if (isLoading) {
                            CircularProgressIndicator(modifier = Modifier.size(18.dp), strokeWidth = 2.dp)
                        }
                        Text(text = statusText, style = MaterialTheme.typography.bodySmall)
                    }
                }

                item {
                    Text(
                        text = "الأصناف ()",
                        style = MaterialTheme.typography.titleSmall,
                        fontWeight = FontWeight.Bold
                    )
                }

                items(items, key = { it.itemCode }) { item ->
                    val isSelected = selectedItem?.itemCode == item.itemCode
                    Card(
                        modifier = Modifier
                            .fillMaxWidth()
                            .clickable { loadDetails(item) },
                        colors = CardDefaults.cardColors(
                            containerColor = if (isSelected) MaterialTheme.colorScheme.secondaryContainer
                            else MaterialTheme.colorScheme.surfaceVariant
                        )
                    ) {
                        Column(modifier = Modifier.padding(10.dp)) {
                            Text(" ()", fontWeight = FontWeight.Bold)
                            Text("باركود:  | بيع:  | رصيد: ")
                        }
                    }
                }

                if (selectedItem != null) {
                    item {
                        Text(
                            text = "أرصدة المخازن (stkbal) — ",
                            style = MaterialTheme.typography.titleSmall,
                            fontWeight = FontWeight.Bold
                        )
                    }
                    items(stockList) { s ->
                        Card(modifier = Modifier.fillMaxWidth()) {
                            Text(
                                text = "فرع:  | مخزن:  | حالي:  | تكلفة: ",
                                modifier = Modifier.padding(10.dp),
                                style = MaterialTheme.typography.bodySmall
                            )
                        }
                    }

                    item {
                        Text(
                            text = "آخر حركات المخزون (stktrans)",
                            style = MaterialTheme.typography.titleSmall,
                            fontWeight = FontWeight.Bold
                        )
                    }
                    items(movements) { m ->
                        Card(modifier = Modifier.fillMaxWidth()) {
                            Text(
                                text = " # |  | كمية:  | بعد: ",
                                modifier = Modifier.padding(10.dp),
                                style = MaterialTheme.typography.bodySmall
                            )
                        }
                    }
                }
            }
        }
    }
}
