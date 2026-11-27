using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Ssdata.Desktop;

public sealed class MainForm : Form
{
    private readonly TextBox _txtApiUrl;
    private readonly TextBox _txtSearch;
    private readonly Button _btnLookup;
    private readonly Button _btnSearchName;
    private readonly CheckBox _chkLiveSearch;
    private readonly Button _btnExportCsv;
    private readonly Button _btnExportJson;
    private readonly DataGridView _gridItems;
    private readonly DataGridView _gridStock;
    private readonly DataGridView _gridMovements;
    private readonly Label _lblStatus;
    private readonly Label _lblStockHeader;
    private readonly Label _lblMovementsHeader;
    private readonly Timer _debounceTimer;

    private List<ItemSummaryDto> _lastItems = new();
    private List<StockBalanceDto> _lastStock = new();
    private List<StockMovementDto> _lastMovements = new();
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionLoad;

    public MainForm()
    {
        Text = "SSDATA DEV Desktop - SOFTECHDB9_DEV (Isolated)";
        Size = new Size(1280, 800);
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(244, 246, 249);

        _debounceTimer = new Timer { Interval = 350 };
        _debounceTimer.Tick += async (_, _) =>
        {
            _debounceTimer.Stop();
            if (_chkLiveSearch.Checked)
            {
                await ExecuteLiveSearchAsync();
            }
        };

        // لوحة التحكم العلوية
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 122,
            Padding = new Padding(14),
            BackColor = Color.White
        };

        var lblBadge = new Label
        {
            Text = "DEV ISOLATED  •  .\\SSDATA_DEV  •  SOFTECHDB9_DEV",
            AutoSize = true,
            ForeColor = Color.FromArgb(3, 105, 161),
            BackColor = Color.FromArgb(224, 242, 254),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(6, 3, 6, 3),
            Location = new Point(16, 10)
        };

        var lblApi = new Label
        {
            Text = "API URL:",
            AutoSize = true,
            ForeColor = Color.FromArgb(71, 85, 105),
            Location = new Point(580, 14)
        };

        _txtApiUrl = new TextBox
        {
            Text = "http://localhost:5099",
            Width = 220,
            Location = new Point(350, 11)
        };

        _txtSearch = new TextBox
        {
            Text = "6222017015288",
            Width = 360,
            Height = 32,
            Location = new Point(885, 52),
            PlaceholderText = "أدخل الباركود كود الصنف أو جزء من الاسم..."
        };
        _txtSearch.TextChanged += (_, _) =>
        {
            if (!_chkLiveSearch.Checked) return;
            _debounceTimer.Stop();
            _debounceTimer.Start();
        };
        _txtSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                _debounceTimer.Stop();
                e.SuppressKeyPress = true;
                await RunLookupAsync();
            }
        };

        _btnLookup = new Button
        {
            Text = "بحث شامل",
            Width = 115,
            Height = 32,
            Location = new Point(762, 52),
            BackColor = Color.FromArgb(2, 132, 199),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnLookup.FlatAppearance.BorderSize = 0;
        _btnLookup.Click += async (_, _) => await RunLookupAsync();

        _btnSearchName = new Button
        {
            Text = "بحث بالاسم",
            Width = 115,
            Height = 32,
            Location = new Point(639, 52),
            BackColor = Color.FromArgb(51, 65, 85),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnSearchName.FlatAppearance.BorderSize = 0;
        _btnSearchName.Click += async (_, _) => await RunSearchByNameAsync();

        _chkLiveSearch = new CheckBox
        {
            Text = "بحث فوري",
            Checked = true,
            AutoSize = true,
            Location = new Point(535, 57),
            ForeColor = Color.FromArgb(15, 23, 42)
        };

        _btnExportCsv = new Button
        {
            Text = "تصدير CSV",
            Width = 115,
            Height = 32,
            Location = new Point(410, 52),
            BackColor = Color.FromArgb(15, 118, 110),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnExportCsv.FlatAppearance.BorderSize = 0;
        _btnExportCsv.Click += (_, _) => ExportCurrentData(asJson: false);

        _btnExportJson = new Button
        {
            Text = "تصدير JSON",
            Width = 115,
            Height = 32,
            Location = new Point(287, 52),
            BackColor = Color.FromArgb(79, 70, 229),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnExportJson.FlatAppearance.BorderSize = 0;
        _btnExportJson.Click += (_, _) => ExportCurrentData(asJson: true);

        topPanel.Controls.AddRange(new Control[]
        {
            lblBadge, lblApi, _txtApiUrl, _txtSearch,
            _btnLookup, _btnSearchName, _chkLiveSearch,
            _btnExportCsv, _btnExportJson
        });

        // شريط الحالة السفلي
        var statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(12, 6, 12, 6)
        };

        _lblStatus = new Label
        {
            Text = "جاهز — متصل بـ http://localhost:5099",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(30, 41, 59)
        };
        statusPanel.Controls.Add(_lblStatus);

        // التقسيم الرئيسي (أعلى: نتائج الأصناف أسفل: الأرصدة والحركات)
        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 285,
            BackColor = Color.FromArgb(203, 213, 225)
        };

        var itemsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 6), BackColor = Color.White };
        var lblItemsTitle = new Label
        {
            Text = "نتائج بحث الأصناف (Items & Barcode)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };

        _gridItems = CreateStyledGrid();
        _gridItems.SelectionChanged += async (_, _) =>
        {
            if (!_suppressSelectionLoad)
            {
                await LoadSelectedItemDetailsAsync();
            }
        };
        itemsPanel.Controls.Add(_gridItems);
        itemsPanel.Controls.Add(lblItemsTitle);
        mainSplit.Panel1.Controls.Add(itemsPanel);

        var bottomSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 470,
            BackColor = Color.FromArgb(203, 213, 225)
        };

        var stockPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 6, 8), BackColor = Color.White };
        _lblStockHeader = new Label
        {
            Text = "أرصدة المخازن / الفروع (stkbal)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        _gridStock = CreateStyledGrid();
        stockPanel.Controls.Add(_gridStock);
        stockPanel.Controls.Add(_lblStockHeader);
        bottomSplit.Panel1.Controls.Add(stockPanel);

        var movPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 8, 12, 8), BackColor = Color.White };
        _lblMovementsHeader = new Label
        {
            Text = "آخر حركات المخزون (stktrans)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        _gridMovements = CreateStyledGrid();
        movPanel.Controls.Add(_gridMovements);
        movPanel.Controls.Add(_lblMovementsHeader);
        bottomSplit.Panel2.Controls.Add(movPanel);

        mainSplit.Panel2.Controls.Add(bottomSplit);

        Controls.Add(mainSplit);
        Controls.Add(statusPanel);
        Controls.Add(topPanel);

        Shown += async (_, _) => await RunLookupAsync();
    }

    private static DataGridView CreateStyledGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
            ScrollBars = ScrollBars.Both,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            }
        };
    }

    private SsdataApiClient GetClient()
    {
        var url = string.IsNullOrWhiteSpace(_txtApiUrl.Text) ? "http://localhost:5099" : _txtApiUrl.Text.Trim();
        return new SsdataApiClient(url);
    }

    private CancellationToken ResetSearchToken()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        return _searchCts.Token;
    }

    private async Task ExecuteLiveSearchAsync()
    {
        var q = _txtSearch.Text.Trim();
        if (string.IsNullOrWhiteSpace(q))
        {
            _lastItems = new();
            BindItems(_lastItems);
            _lblStatus.Text = "أدخل باركود أو كود صنف أو اسما للبحث الفوري...";
            return;
        }

        // تجنب البحث العشوائي أثناء كتابة حرف أو حرفين ما لم يكن رقما كاملا
        var isDigitsOnly = q.All(char.IsDigit);
        if (!isDigitsOnly && q.Length < 3)
        {
            _lblStatus.Text = "اكتب 3 أحرف على الأقل للبحث الفوري بالاسم...";
            return;
        }

        var ct = ResetSearchToken();
        _lblStatus.Text = $"بحث فوري: {q}...";
        try
        {
            var client = GetClient();
            var items = isDigitsOnly
                ? await client.LookupAsync(q, ct)
                : await client.SearchByNameAsync(q, false, ct);

            if (ct.IsCancellationRequested) return;

            _lastItems = items;
            BindItems(items);
            _lblStatus.Text = $"بحث فوري مكتمل — {items.Count} نتيجة.";
            if (items.Count > 0)
            {
                await LoadDetailsForItemAsync(items[0].ItemCode, items[0].ItemName, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // تم إلغاء الطلب السابق بسبب إدخال نص أحدث
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"تعذر البحث الفوري: {ex.Message}";
        }
    }

    private async Task RunLookupAsync()
    {
        var q = _txtSearch.Text.Trim();
        if (string.IsNullOrWhiteSpace(q)) return;

        var ct = ResetSearchToken();
        ToggleBusy(true, $"جاري البحث الشامل عن: {q}...");
        try
        {
            var items = await GetClient().LookupAsync(q, ct);
            _lastItems = items;
            BindItems(items);
            ToggleBusy(false, $"تم العثور على {items.Count} نتيجة.");
            if (items.Count > 0)
            {
                await LoadDetailsForItemAsync(items[0].ItemCode, items[0].ItemName, ct);
            }
        }
        catch (OperationCanceledException)
        {
            ToggleBusy(false, "تم إلغاء البحث.");
        }
        catch (Exception ex)
        {
            ToggleBusy(false, $"تعذر الاتصال بالـ API: {ex.Message}");
        }
    }

    private async Task RunSearchByNameAsync()
    {
        var name = _txtSearch.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;

        var ct = ResetSearchToken();
        ToggleBusy(true, $"جاري البحث بالاسم عن: {name}...");
        try
        {
            var items = await GetClient().SearchByNameAsync(name, false, ct);
            _lastItems = items;
            BindItems(items);
            ToggleBusy(false, $"تم العثور على {items.Count} صنف بالاسم.");
            if (items.Count > 0)
            {
                await LoadDetailsForItemAsync(items[0].ItemCode, items[0].ItemName, ct);
            }
        }
        catch (OperationCanceledException)
        {
            ToggleBusy(false, "تم إلغاء البحث.");
        }
        catch (Exception ex)
        {
            ToggleBusy(false, $"تعذر البحث بالاسم: {ex.Message}");
        }
    }

    private void BindItems(List<ItemSummaryDto> items)
    {
        _suppressSelectionLoad = true;
        try
        {
            _gridItems.DataSource = items.Select(i => new
            {
                كود_الصنف = i.ItemCode,
                اسم_الصنف = i.ItemName,
                الباركود = i.Barcode ?? "-",
                سعر_البيع = i.ItemSalePrice,
                التكلفة = i.ItemCostPrice,
                الرصيد_الكلي = i.TotalNowQty,
                مؤرشف = i.ItemArchive == 0 ? "لا" : "نعم"
            }).ToList();
        }
        finally
        {
            _suppressSelectionLoad = false;
        }
    }

    private async Task LoadSelectedItemDetailsAsync()
    {
        if (_gridItems.CurrentRow?.DataBoundItem is null) return;
        var codeProp = _gridItems.CurrentRow.DataBoundItem.GetType().GetProperty("كود_الصنف");
        var nameProp = _gridItems.CurrentRow.DataBoundItem.GetType().GetProperty("اسم_الصنف");
        var code = codeProp?.GetValue(_gridItems.CurrentRow.DataBoundItem)?.ToString();
        var name = nameProp?.GetValue(_gridItems.CurrentRow.DataBoundItem)?.ToString() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(code))
        {
            await LoadDetailsForItemAsync(code, name, _searchCts?.Token ?? CancellationToken.None);
        }
    }

    private async Task LoadDetailsForItemAsync(string itemCode, string itemName, CancellationToken ct)
    {
        _lblStockHeader.Text = $"أرصدة المخازن / الفروع (stkbal) — {itemName} ({itemCode})";
        _lblMovementsHeader.Text = $"آخر حركات المخزون (stktrans) — {itemName} ({itemCode})";

        try
        {
            var client = GetClient();
            var stockTask = client.GetStockAsync(itemCode, ct);
            var movTask = client.GetMovementsAsync(itemCode, 20, ct);
            await Task.WhenAll(stockTask, movTask);

            if (ct.IsCancellationRequested) return;

            _lastStock = stockTask.Result;
            _lastMovements = movTask.Result;

            _gridStock.DataSource = _lastStock.Select(s => new
            {
                الفرع = s.BranchCode ?? "-",
                المخزن = s.StoreCode ?? "-",
                الرصيد_الحالي = s.NowQty,
                التكلفة_الحالية = s.NowCostPrice,
                الرصيد_الافتتاحي = s.OpenQty
            }).ToList();

            _gridMovements.DataSource = _lastMovements.Select(m => new
            {
                المستند = m.DocCode ?? "-",
                الرقم = m.DocNumber?.ToString() ?? "-",
                التاريخ = m.DocDate?.ToString("yyyy-MM-dd") ?? "-",
                الكمية = m.TransQty,
                الرصيد_بعد = m.NewQty,
                السعر = m.TransPrice
            }).ToList();
        }
        catch (OperationCanceledException)
        {
            // تم إلغاء تحميل التفاصيل بطلب أحدث
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"تنبيه أثناء تحميل التفاصيل: {ex.Message}";
        }
    }

    private void ExportCurrentData(bool asJson)
    {
        if (_lastItems.Count == 0 && _lastStock.Count == 0 && _lastMovements.Count == 0)
        {
            MessageBox.Show("لا توجد بيانات متاحة للتصدير حاليا.", "تصدير البيانات", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var exportDir = @"C:\SQL_Dev_Env\Exports";
        Directory.CreateDirectory(exportDir);

        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var ext = asJson ? "json" : "csv";
        var filePath = Path.Combine(exportDir, $"ssdata_dev_export_{stamp}.{ext}");

        try
        {
            if (asJson)
            {
                var payload = new
                {
                    exportedAt = DateTime.Now,
                    environment = "SOFTECHDB9_DEV (@ .\\SSDATA_DEV)",
                    items = _lastItems,
                    stockBalances = _lastStock,
                    movements = _lastMovements
                };
                var jsonText = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(filePath, jsonText, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            }
            else
            {
                var sb = new StringBuilder();
                sb.AppendLine("Section,ItemCode,ItemName,Barcode,SalePrice,CostPrice,TotalNowQty,BranchCode,StoreCode,NowQty,DocCode,DocNumber,DocDate,TransQty,NewQty");

                foreach (var it in _lastItems)
                {
                    sb.AppendLine(string.Join(",",
                        Csv("Item"), Csv(it.ItemCode), Csv(it.ItemName), Csv(it.Barcode),
                        it.ItemSalePrice, it.ItemCostPrice, it.TotalNowQty,
                        "", "", "", "", "", "", "", ""));
                }

                foreach (var st in _lastStock)
                {
                    sb.AppendLine(string.Join(",",
                        Csv("Stock"), "", "", "", "", "", "",
                        Csv(st.BranchCode), Csv(st.StoreCode), st.NowQty,
                        "", "", "", "", ""));
                }

                foreach (var mv in _lastMovements)
                {
                    sb.AppendLine(string.Join(",",
                        Csv("Movement"), "", "", "", "", "", "",
                        Csv(mv.BranchCode), Csv(mv.StoreCode), "",
                        Csv(mv.DocCode), Csv(mv.DocNumber?.ToString()), Csv(mv.DocDate?.ToString("yyyy-MM-dd")),
                        mv.TransQty, mv.NewQty));
                }

                File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            }

            _lblStatus.Text = $"تم التصدير بنجاح إلى: {filePath}";
            var openNow = MessageBox.Show(
                $"تم حفظ الملف بنجاح:\n{filePath}\n\nهل تريد فتح الملف الآن",
                "تم التصدير",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (openNow == DialogResult.Yes)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"حدث خطأ أثناء التصدير:\n{ex.Message}", "خطأ التصدير", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Csv(string? val)
    {
        var s = val ?? string.Empty;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    private void ToggleBusy(bool busy, string status)
    {
        _btnLookup.Enabled = !busy;
        _btnSearchName.Enabled = !busy;
        _btnExportCsv.Enabled = !busy;
        _btnExportJson.Enabled = !busy;
        _lblStatus.Text = status;
        UseWaitCursor = busy;
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
