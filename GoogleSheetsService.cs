using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

namespace POSGoogleSheets;

public class GoogleSheetsService
{
    private readonly SheetsService _sheetsService;
    private readonly string _spreadsheetId;
    private readonly string _sheetName;

    private static readonly string[] Scopes = { SheetsService.Scope.Spreadsheets };

    public GoogleSheetsService(string credentialFilePath, string spreadsheetId, string sheetName = "Sheet1")
    {
        _spreadsheetId = spreadsheetId;
        _sheetName     = sheetName;

        GoogleCredential credential;
        using (var stream = new FileStream(credentialFilePath, FileMode.Open, FileAccess.Read))
        {
            credential = GoogleCredential.FromStream(stream).CreateScoped(Scopes);
        }

        _sheetsService = new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "POS Google Sheets"
        });
    }

    // ── Order tabs ────────────────────────────────────────────────────────

    /// <summary>
    /// Ensures both order tabs have correct header rows.
    /// Orders tab      : OrderCode | DateTime | Status
    /// OrderDetails tab: OrderCode | ProductCode | Product | Qty | Price | Total | Status
    /// </summary>
    public async Task EnsureOrderTabsAsync(string ordersTab, string detailsTab)
    {
        await EnsureTabHeaderAsync(
            ordersTab,
            new List<object> { "OrderCode", "DateTime", "Status", "OrderDiscountPercent", "GrandTotal" },
            "A1:E1");

        await EnsureTabHeaderAsync(
            detailsTab,
            new List<object> { "OrderCode", "ProductCode", "Product", "Qty", "Price", "DiscountPercent", "Total", "Status" },
            "A1:H1");
    }

    /// <summary>
    /// Saves a complete order to Google Sheets:
    ///   - 1 row in Orders tab
    ///   - N rows in OrderDetails tab
    /// </summary>
    public async Task SaveOrderAsync(Order order, string ordersTab, string detailsTab)
    {
        // ── Orders tab ────────────────────────────────────────────────────
        var orderRows = new List<IList<object>>
        {
            new List<object>
            {
                order.OrderCode,
                order.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                "Successful",
                (double)order.OrderDiscountPercent,
                (double)order.GrandTotal
            }
        };
        var orderReq = _sheetsService.Spreadsheets.Values.Append(
            new ValueRange { Values = orderRows }, _spreadsheetId, $"{ordersTab}!A:E");
        orderReq.ValueInputOption =
            SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;
        await orderReq.ExecuteAsync();

        // ── OrderDetails tab ──────────────────────────────────────────────
        // Columns: OrderCode | ProductCode | Product | Qty | Price | Total | Status
        var detailRows = order.Details
            .Select(d => (IList<object>)new List<object>
            {
                order.OrderCode,
                d.ProductCode,
                d.Product,
                d.Quantity,
                (double)d.Price,
                (double)d.DiscountPercent,
                (double)d.Total,
                "Saved"
            })
            .ToList();

        var detailReq = _sheetsService.Spreadsheets.Values.Append(
            new ValueRange { Values = detailRows }, _spreadsheetId, $"{detailsTab}!A:H");
        detailReq.ValueInputOption =
            SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;
        await detailReq.ExecuteAsync();
    }

    /// <summary>
    /// Marks an order (Orders tab) and all its detail rows (OrderDetails tab)
    /// as Cancelled in Google Sheets.
    /// </summary>
    public async Task CancelOrderAsync(string orderCode, string ordersTab, string detailsTab)
    {
        // Orders tab     : OrderCode @ col A (0), Status @ col C (2)
        await UpdateStatusByOrderCodeAsync(ordersTab,  orderCode, keyColIndex: 0, statusColIndex: 2, "Cancelled");

        // OrderDetails tab: OrderCode @ col A (0), Status @ col G (6)
        await UpdateStatusByOrderCodeAsync(detailsTab, orderCode, keyColIndex: 0, statusColIndex: 6, "Cancelled");
    }

    /// <summary>
    /// Reads both order tabs and returns a flat list of rows suitable for
    /// populating the session grid (one entry per product detail line).
    /// Handles both old format (5 cols) and new format (7 cols) in OrderDetails.
    /// </summary>
    public async Task<List<LoadedOrderRow>> LoadOrdersAsync(string ordersTab, string detailsTab)
    {
        var result     = new List<LoadedOrderRow>();
        var ordersMap  = new Dictionary<string, (string CreatedAt, string Status)>();

        // 1. Read Orders tab (A:C)
        var ordResp = await _sheetsService.Spreadsheets.Values
            .Get(_spreadsheetId, $"{ordersTab}!A:C")
            .ExecuteAsync();

        if (ordResp.Values != null)
        {
            foreach (var row in ordResp.Values.Skip(1)) // skip header
            {
                if (row.Count < 3) continue;
                string code = row[0]?.ToString() ?? "";
                if (string.IsNullOrEmpty(code)) continue;
                ordersMap[code] = (row[1]?.ToString() ?? "", row[2]?.ToString() ?? "");
            }
        }

        // 2. Read OrderDetails tab (A:G)
        var detResp = await _sheetsService.Spreadsheets.Values
            .Get(_spreadsheetId, $"{detailsTab}!A:G")
            .ExecuteAsync();

        if (detResp.Values != null)
        {
            foreach (var row in detResp.Values.Skip(1)) // skip header
            {
                if (row.Count < 4) continue;
                string code = row[0]?.ToString() ?? "";
                if (!ordersMap.TryGetValue(code, out var orderInfo)) continue;

                // Support both old format (5 cols) and new format (7 cols)
                bool isNewFormat = row.Count >= 7;

                string productCode = isNewFormat ? row[1]?.ToString() ?? "" : "";
                string product     = isNewFormat ? row[2]?.ToString() ?? "" : row[1]?.ToString() ?? "";
                int    qty         = isNewFormat && int.TryParse(row[3]?.ToString(), out int q) ? q : 0;
                decimal price      = isNewFormat
                    ? (decimal.TryParse(row[4]?.ToString(), out decimal p1) ? p1 : 0)
                    : (decimal.TryParse(row[2]?.ToString(), out decimal p2) ? p2 : 0);
                decimal total      = isNewFormat
                    ? (decimal.TryParse(row[5]?.ToString(), out decimal t1) ? t1 : 0)
                    : (decimal.TryParse(row[3]?.ToString(), out decimal t2) ? t2 : 0);

                result.Add(new LoadedOrderRow(
                    OrderCode:   code,
                    CreatedAt:   orderInfo.CreatedAt,
                    ProductCode: productCode,
                    Product:     product,
                    Qty:         qty,
                    Price:       price,
                    Total:       total,
                    Status:      orderInfo.Status));  // use order-level status
            }
        }

        return result;
    }

    // ── Private helpers ───────────────────────────────────────────────────

    private async Task EnsureTabHeaderAsync(string tabName, List<object> headers, string range)
    {
        var fullRange = $"{tabName}!{range}";
        var response  = await _sheetsService.Spreadsheets.Values
            .Get(_spreadsheetId, fullRange).ExecuteAsync();

        if (response.Values == null || response.Values.Count == 0)
        {
            var body   = new ValueRange { Values = new List<IList<object>> { headers } };
            var update = _sheetsService.Spreadsheets.Values.Update(body, _spreadsheetId, fullRange);
            update.ValueInputOption =
                SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
            await update.ExecuteAsync();
        }
    }

    /// <summary>
    /// Reads a tab, finds all rows where column[keyColIndex] == orderCode,
    /// and updates column[statusColIndex] to newStatus.
    /// </summary>
    private async Task UpdateStatusByOrderCodeAsync(
        string tabName, string orderCode,
        int keyColIndex, int statusColIndex, string newStatus)
    {
        var readResp = await _sheetsService.Spreadsheets.Values
            .Get(_spreadsheetId, $"{tabName}!A:Z").ExecuteAsync();

        if (readResp.Values == null) return;

        for (int i = 0; i < readResp.Values.Count; i++)
        {
            var row = readResp.Values[i];
            if (row.Count <= keyColIndex) continue;
            if (row[keyColIndex]?.ToString() != orderCode) continue;

            int  sheetRow  = i + 1;   // Sheets rows are 1-based
            char statusCol = (char)('A' + statusColIndex);
            var  cellRange = $"{tabName}!{statusCol}{sheetRow}";

            var body = new ValueRange
            {
                Values = new List<IList<object>> { new List<object> { newStatus } }
            };
            var updateReq = _sheetsService.Spreadsheets.Values.Update(body, _spreadsheetId, cellRange);
            updateReq.ValueInputOption =
                SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
            await updateReq.ExecuteAsync();
        }
    }
}
