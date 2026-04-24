namespace POSGoogleSheets;

public partial class MainForm : Form
{
    private GoogleSheetsService? _sheetsService;
    private ApiService? _apiService;
    
    private bool _settingsExpanded = true;
    private const int SettingsExpandedHeight  = 420;
    private const int SettingsCollapsedHeight = 36;

    // ── Order state ───────────────────────────────────────────────────────
    private Order? _currentOrder;
    private List<Product> _productCache = new();

    public MainForm()
    {
        InitializeComponent();
        RecalcTotal(null, EventArgs.Empty);
        LoadSettings();
        
        // Auto-fill from Product Code
        txtProductCode.Leave += (s, e) => AutoFillProduct();
        txtProductCode.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) AutoFillProduct(); };

        // Persist settings on any field change
        txtCredFile.TextChanged          += (_, _) => SaveSettings();
        txtSpreadsheetId.TextChanged     += (_, _) => SaveSettings();
        txtSheetName.TextChanged         += (_, _) => SaveSettings();
        txtStoreName.TextChanged         += (_, _) => SaveSettings();
        txtOrdersSheet.TextChanged       += (_, _) => SaveSettings();
        txtOrderDetailsSheet.TextChanged += (_, _) => SaveSettings();
        txtApiUrl.TextChanged            += (_, _) => SaveSettings();
        txtApiKey.TextChanged             += (_, _) => SaveSettings();
        this.FormClosing                 += (_, _) => SaveSettings();

        // Grid events
        dgvRecords.CellEndEdit   += DgvRecords_CellEndEdit;
        dgvRecords.MouseDown     += DgvRecords_MouseDown;

        // Auto-sync cache on load
        this.Shown += async (s, e) => await RefreshInventoryAsync();

        chkIsPurchase.CheckedChanged += (s, e) => UpdateTransactionModeUi();

        // Tooltips
        var tt = new ToolTip();
        tt.SetToolTip(btnBrowseCred,     "Browse for your Google Service Account JSON file");
        tt.SetToolTip(btnToggleSettings, "Show / hide connection settings");
        tt.SetToolTip(btnSave,           "Add this product to the current draft order");
        tt.SetToolTip(btnClear,          "Clear input fields");
        tt.SetToolTip(btnExportBill,     "Save order to Google Sheets & export Excel bill — resets form");

        // Initial UI state
        UpdateTransactionModeUi();
    }

    // ── Settings persist ──────────────────────────────────────────────────
    private void LoadSettings()
    {
        var s = SettingsManager.Load();
        txtCredFile.Text          = s.CredentialFile;
        txtSpreadsheetId.Text     = s.SpreadsheetId;
        txtSheetName.Text         = s.SheetName;
        txtStoreName.Text         = s.StoreName;
        txtOrdersSheet.Text       = s.OrdersSheetName;
        txtOrderDetailsSheet.Text = s.OrderDetailsSheetName;
        txtApiUrl.Text            = s.ApiUrl;
        txtApiKey.Text            = s.ApiKey;
    }

    private void SaveSettings()
    {
        SettingsManager.Save(new AppSettings
        {
            CredentialFile        = txtCredFile.Text.Trim(),
            SpreadsheetId         = txtSpreadsheetId.Text.Trim(),
            SheetName             = txtSheetName.Text.Trim(),
            StoreName             = txtStoreName.Text.Trim(),
            OrdersSheetName       = txtOrdersSheet.Text.Trim(),
            OrderDetailsSheetName = txtOrderDetailsSheet.Text.Trim(),
            ApiUrl                = txtApiUrl.Text.Trim(),
            ApiKey                = txtApiKey.Text.Trim()
        });
    }

    // ── Toggle settings panel ─────────────────────────────────────────────
    private void BtnToggleSettings_Click(object? sender, EventArgs e)
    {
        _settingsExpanded = !_settingsExpanded;

        int newHeight = _settingsExpanded ? SettingsExpandedHeight : SettingsCollapsedHeight;
        pnlSettings.Height     = newHeight;
        btnToggleSettings.Text = _settingsExpanded ? "▲ Hide" : "▼ Show";

        foreach (Control ctrl in pnlSettings.Controls)
        {
            if (ctrl == lblSettingsTitle || ctrl == btnToggleSettings) continue;
            ctrl.Visible = _settingsExpanded;
        }

        int inputTop = newHeight + 12;
        pnlInput.Location = new Point(pnlInput.Location.X, inputTop);
        btnExportBill.Location = new Point(
            btnExportBill.Location.X,
            inputTop + pnlInput.Height + 12);
    }

    // ── Auto-calculate total ──────────────────────────────────────────────
    private void RecalcTotal(object? sender, EventArgs e)
    {
        // 1. Current Item Preview
        decimal lineSubtotal = nudQuantity.Value * nudPrice.Value;
        decimal itemDiscountAmount = lineSubtotal * (nudItemDiscount.Value / 100);
        decimal itemTotal = lineSubtotal - itemDiscountAmount;
        
        if (itemTotal < 0) itemTotal = 0;
        lblTotalValue.Text = itemTotal.ToString("N0") + " ₫";

        // 2. Global Order Summary update
        UpdateOrderSummary();
    }

    private void UpdateOrderSummary()
    {
        if (_currentOrder == null)
        {
            lblSubtotalValue.Text = "0 ₫";
            lblOrderDiscountSummaryValue.Text = "0 ₫";
            lblGrandTotalValue.Text = "0 ₫";
            return;
        }

        // Sync global discount from input
        _currentOrder.OrderDiscountPercent = nudOrderDiscount.Value;

        decimal subtotal = _currentOrder.Details.Sum(d => d.Total);
        decimal orderDiscountAmount = subtotal * (_currentOrder.OrderDiscountPercent / 100);
        decimal grandTotal = subtotal - orderDiscountAmount;

        lblSubtotalValue.Text = subtotal.ToString("N0") + " ₫";
        lblOrderDiscountSummaryValue.Text = $"-{orderDiscountAmount.ToString("N0")} ₫";
        lblGrandTotalValue.Text = grandTotal.ToString("N0") + " ₫";
    }

    // ── Browse credential file ────────────────────────────────────────────
    private void BtnBrowseCred_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title  = "Select Service Account JSON",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog() == DialogResult.OK)
            txtCredFile.Text = dlg.FileName;
    }

    // ── Add product to draft order ────────────────────────────────────────
    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (!ValidateProductInputs()) return;

        // Create a new order if none is active
        if (_currentOrder == null)
        {
            _currentOrder = new Order
            {
                OrderCode = GenerateOrderCode(),
                CreatedAt = DateTime.Now,
                Status    = OrderStatus.Draft
            };
        }

        var detail = new OrderDetail
        {
            ProductCode     = txtProductCode.Text.Trim(),
            Product         = txtProductName.Text.Trim(),
            Quantity        = (int)nudQuantity.Value,
            Price           = nudPrice.Value,
            DiscountPercent = nudItemDiscount.Value,
            Time            = DateTime.Now.ToString("HH:mm:ss")
        };

        _currentOrder.OrderDiscountPercent = nudOrderDiscount.Value;
        _currentOrder.Details.Add(detail);
        AddDraftGridRow(_currentOrder.OrderCode, detail);
        
        UpdateOrderSummary(); // Refresh global total

        SetStatus(
            $"➕  Added: {detail.Product} ×{detail.Quantity}  |  Order {_currentOrder.OrderCode}",
            Color.FromArgb(140, 200, 255));

        ClearForm();
    }

    // ── Clear input fields ────────────────────────────────────────────────
    private void BtnClear_Click(object? sender, EventArgs e) => ClearForm();

    // ── Export Bill ───────────────────────────────────────────────────────
    private async void BtnExportBill_Click(object? sender, EventArgs e)
    {
        if (_currentOrder == null || _currentOrder.Details.Count == 0)
        {
            MessageBox.Show(
                (chkIsPurchase.Checked ? "No items in the current purchase." : "No draft items in the current order.") +
                "\nAdd at least one product first.",
                "Nothing to Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ValidateConnectionSettings()) return;
        
        btnExportBill.Enabled = false;
        btnExportBill.Text    = "⏳  Syncing…";

        try
        {
            if (chkIsPurchase.Checked)
            {
                var result = await HandlePurchaseCheckoutAsync();
                if (result.Success) 
                {
                   SetStatus("📥  Purchase recorded successfully.", Color.FromArgb(140, 200, 255));
                   _currentOrder = null;
                   dgvRecords.Rows.Clear(); // Clear the right list after saving
                   ClearForm();
                   await RefreshInventoryAsync();
                }
                else
                {
                   SetStatus($"✖  Purchase failed: {result.Message}", Color.FromArgb(240, 80, 80));
                   MessageBox.Show($"Failed to record purchase:\n\n{result.Message}", "Purchase Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            // --- Sale Flow ---
            string ordersTab  = string.IsNullOrWhiteSpace(txtOrdersSheet.Text)       ? "Orders"       : txtOrdersSheet.Text.Trim();
            string detailsTab = string.IsNullOrWhiteSpace(txtOrderDetailsSheet.Text) ? "OrderDetails" : txtOrderDetailsSheet.Text.Trim();

            try
            {
                // 1 — Save via API (New atomic way)
                if (EnsureApiService())
                {
                    SetStatus("⏳  Syncing with Inventory (API)…", Color.FromArgb(200, 200, 80));
                    var result = await _apiService!.CreateSaleAsync(_currentOrder);
                    if (!result.Success) throw new Exception(result.Message);
                }
                else
                {
                    // Fallback to legacy SheetsService if API is not configured
                    if (!EnsureService()) throw new Exception("Google Sheets service not configured.");
                    await _sheetsService!.EnsureOrderTabsAsync(ordersTab, detailsTab);
                    await _sheetsService!.SaveOrderAsync(_currentOrder, ordersTab, detailsTab);
                }

                // 2 — Mark grid rows as Successful
                MarkOrderRowsInGrid(_currentOrder.OrderCode, OrderStatus.Successful);

                // 3 — Reset state for next order
                var savedOrder = _currentOrder;
                _currentOrder = null;
                ClearForm();
                dgvRecords.Rows.Clear(); // Clear grid after sale
                UpdateOrderSummary();

                SetStatus($"✔  Order {savedOrder.OrderCode} saved. Generating bill…", Color.FromArgb(80, 220, 100));

                // 4 — Generate Excel bill (Non-blocking)
                string storeNameStr = string.IsNullOrWhiteSpace(txtStoreName.Text) ? "My Store" : txtStoreName.Text.Trim();
                string outputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "POS Bills");
                
                _ = Task.Run(() => {
                    try
                    {
                        var billRows = savedOrder.Details
                            .Select(d => new BillRow(savedOrder.OrderCode, d.Time, d.Product, d.Quantity, d.Price, d.DiscountPercent, d.Total))
                            .ToList();

                        string path = BillExportService.GenerateBill(billRows, storeNameStr, savedOrder.OrderCode, savedOrder.OrderDiscountPercent, outputFolder);
                        
                        this.Invoke(new Action(() => {
                            SetStatus($"📄  Bill exported: {Path.GetFileName(path)}", Color.FromArgb(200, 160, 60));
                        }));

                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true });
                    }
                    catch (Exception billEx)
                    {
                        WriteLog($"Bill export error: {billEx.Message}");
                        this.Invoke(new Action(() => {
                            SetStatus("⚠  Saved to Sheets but bill export failed.", Color.FromArgb(240, 180, 50));
                        }));
                    }
                });
            }
            catch (Exception ex)
            {
                var fullError = BuildFullError(ex);
                WriteLog(fullError);
                SetStatus($"✖  Save failed: {ex.Message}", Color.FromArgb(240, 80, 80));
                MessageBox.Show($"Failed to save order:\n\n{fullError}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            WriteLog($"Unexpected error: {ex.Message}");
        }
        finally
        {
            btnExportBill.Enabled = true;
            UpdateTransactionModeUi(); // Reset button text/visibility correctly based on mode
        }
    }

    // ── Grid: Inline Qty editing (draft rows only) ────────────────────────
    private void DgvRecords_CellBeginEdit(object? sender, DataGridViewCellCancelEventArgs e)
    {
        var row     = dgvRecords.Rows[e.RowIndex];
        bool isDraft = row.Tag is GridRowData { Detail: not null };

        // Only allow editing the Qty column on draft rows
        if (!isDraft || dgvRecords.Columns[e.ColumnIndex].Name != "colQty")
            e.Cancel = true;
    }

    private void DgvRecords_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        var row = dgvRecords.Rows[e.RowIndex];
        if (row.Tag is not GridRowData { Detail: not null } data) return;
        if (dgvRecords.Columns[e.ColumnIndex].Name != "colQty")   return;

        if (!int.TryParse(row.Cells["colQty"].Value?.ToString(), out int newQty) || newQty < 1)
        {
            // Revert to previously stored value
            row.Cells["colQty"].Value = data.Detail!.Quantity;
            return;
        }

        data.Detail!.Quantity           = newQty;
        row.Cells["colTotal"].Value     = data.Detail.Total.ToString("N2");

        SetStatus($"✏  Updated qty for {data.Detail.Product}: ×{newQty} = {data.Detail.Total:N2}",
            Color.FromArgb(140, 200, 255));
    }

    // ── Grid: Right-click context menu ────────────────────────────────────
    private void DgvRecords_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;

        var hit = dgvRecords.HitTest(e.X, e.Y);
        if (hit.RowIndex < 0) return;

        dgvRecords.ClearSelection();
        dgvRecords.Rows[hit.RowIndex].Selected = true;

        var row  = dgvRecords.Rows[hit.RowIndex];
        var data = row.Tag as GridRowData;
        if (data == null) return;

        var menu = new ContextMenuStrip();

        if (data.Detail != null) // Draft row
        {
            var removeItem = new ToolStripMenuItem("🗑  Remove Line");
            removeItem.Click += (_, _) => RemoveDraftLine(hit.RowIndex, data);
            menu.Items.Add(removeItem);
        }
        else // Finalized row — only Successful ones can be cancelled
        {
            string? status = row.Cells["colStatus"].Value?.ToString();
            if (status != null && status.Contains("Saved"))
            {
                var cancelItem = new ToolStripMenuItem("🚫  Cancel Order");
                cancelItem.ForeColor = Color.FromArgb(240, 80, 80);
                cancelItem.Click += async (_, _) => await CancelOrderAsync(data.OrderCode);
                menu.Items.Add(cancelItem);
            }
        }

        if (menu.Items.Count > 0)
            menu.Show(dgvRecords, e.Location);
    }

    private void RemoveDraftLine(int rowIndex, GridRowData data)
    {
        if (_currentOrder == null || data.Detail == null) return;

        _currentOrder.Details.Remove(data.Detail);
        dgvRecords.Rows.RemoveAt(rowIndex);

        if (_currentOrder.Details.Count == 0)
            _currentOrder = null;

        SetStatus("🗑  Line removed from draft order.", Color.FromArgb(200, 160, 80));
    }

    private async Task CancelOrderAsync(string orderCode)
    {
        var confirm = MessageBox.Show(
            $"Cancel order {orderCode}?\n\nThis will update the status in Google Sheets.",
            "Confirm Cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        if (!EnsureService()) return;

        try
        {
            string ordersTab  = string.IsNullOrWhiteSpace(txtOrdersSheet.Text)       ? "Orders"       : txtOrdersSheet.Text.Trim();
            string detailsTab = string.IsNullOrWhiteSpace(txtOrderDetailsSheet.Text) ? "OrderDetails" : txtOrderDetailsSheet.Text.Trim();

            await _sheetsService!.CancelOrderAsync(orderCode, ordersTab, detailsTab);
            MarkOrderRowsInGrid(orderCode, OrderStatus.Cancelled);

            SetStatus($"🚫  Order {orderCode} cancelled.", Color.FromArgb(220, 100, 80));
        }
        catch (Exception ex)
        {
            WriteLog($"Cancel error: {ex.Message}");
            MessageBox.Show(
                $"Failed to cancel order in Google Sheets:\n\n{ex.Message}",
                "Cancel Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ── Grid helpers ──────────────────────────────────────────────────────
    private void AddDraftGridRow(string orderCode, OrderDetail detail)
    {
        int idx = dgvRecords.Rows.Add(
            orderCode,
            detail.Time,
            detail.ProductCode,
            detail.Product,
            detail.Quantity,
            detail.Price.ToString("N0") + " ₫",
            detail.Total.ToString("N0") + " ₫",
            "Draft"
        );

        var row = dgvRecords.Rows[idx];
        row.Tag = new GridRowData { OrderCode = orderCode, Detail = detail };
        row.Cells["colStatus"].Value            = "Draft";
        row.Cells["colStatus"].Style.ForeColor  = Color.FromArgb(140, 200, 255);
        row.Cells["colStatus"].Style.Font       = new Font("Segoe UI", 9f, FontStyle.Italic);

        dgvRecords.FirstDisplayedScrollingRowIndex = idx;
    }

    private void MarkOrderRowsInGrid(string orderCode, OrderStatus status)
    {
        string statusText  = status == OrderStatus.Successful ? "✔ Saved"     : "🚫 Cancelled";
        Color  statusColor = status == OrderStatus.Successful
            ? Color.FromArgb(80, 200, 100)
            : Color.FromArgb(220, 80, 80);

        foreach (DataGridViewRow row in dgvRecords.Rows)
        {
            if (row.Tag is not GridRowData data || data.OrderCode != orderCode) continue;

            row.Cells["colStatus"].Value           = statusText;
            row.Cells["colStatus"].Style.ForeColor = statusColor;
            row.Cells["colStatus"].Style.Font      = new Font("Segoe UI", 9f, FontStyle.Bold);

            // Detach draft detail so row becomes read-only
            data.Detail = null;
        }
    }

    // ── Order code generation ─────────────────────────────────────────────
    private string GenerateOrderCode()
    {
        // Use date + time-to-the-second: unique across restarts, human-readable.
        // e.g. ORD-20260420-142235 or PUR-20260420-142235
        string prefix = chkIsPurchase.Checked ? "PUR" : "ORD";
        return $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss}";
    }

    // ── Load Orders from Google Sheets ────────────────────────────────────
    private async void BtnLoadOrders_Click(object? sender, EventArgs e)
    {
        await RefreshGridHistoryAsync();
    }

    private async Task RefreshGridHistoryAsync()
    {
        if (!ValidateConnectionSettings()) return;
        if (!EnsureService()) return;

        btnLoadOrders.Enabled = false;
        btnLoadOrders.Text    = "⏳ Loading…";
        
        bool isPurchase = chkIsPurchase.Checked;
        string type = isPurchase ? "PURCHASE" : "SALE";
        
        SetStatus($"Loading {type.ToLower()} history from Sheets…", Color.FromArgb(200, 200, 80));

        try
        {
            var loaded = await _apiService!.GetRecentHistoryAsync(type);

            // Remove existing finalized rows; keep any active draft rows
            for (int i = dgvRecords.Rows.Count - 1; i >= 0; i--)
            {
                if (dgvRecords.Rows[i].Tag is GridRowData { Detail: null })
                    dgvRecords.Rows.RemoveAt(i);
            }

            // Populate grid with loaded rows
            foreach (var r in loaded)
            {
                string timeStr     = DateTime.TryParse(r.CreatedAt, out var dt) ? dt.ToString("HH:mm:ss") : r.CreatedAt;
                bool   isCancelled = r.Status == "Cancelled";
                string statusText  = isCancelled ? "🚫 Cancelled" : (isPurchase ? "📥 Received" : "✔ Saved");
                Color  statusColor = isCancelled ? Color.FromArgb(220, 80, 80) : Color.FromArgb(80, 200, 100);

                int idx = dgvRecords.Rows.Add(
                    r.OrderCode,
                    timeStr,
                    r.ProductCode,
                    r.Product,
                    r.Qty > 0 ? (object)r.Qty : "",
                    r.Price.ToString("N0") + " ₫",
                    r.Total.ToString("N0") + " ₫",
                    statusText
                );

                var gridRow = dgvRecords.Rows[idx];
                gridRow.Tag = new GridRowData { OrderCode = r.OrderCode, Detail = null };
                gridRow.Cells["colStatus"].Style.ForeColor = statusColor;
                gridRow.Cells["colStatus"].Style.Font      = new Font("Segoe UI", 9f, FontStyle.Bold);
            }

            SetStatus($"{type} history loaded successfully.", Color.FromArgb(100, 255, 100));
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading history: {ex.Message}", Color.LightCoral);
        }
        finally
        {
            btnLoadOrders.Enabled = true;
            btnLoadOrders.Text    = "🔄 Load History";
        }
    }


    // ── Validation ────────────────────────────────────────────────────────
    private bool ValidateProductInputs()
    {
        if (string.IsNullOrWhiteSpace(txtProductName.Text))
        {
            ShowValidationError("Product Name cannot be empty.", txtProductName);
            return false;
        }
        if (nudPrice.Value <= 0)
        {
            ShowValidationError("Price must be greater than 0.", nudPrice);
            return false;
        }
        return true;
    }

    private bool ValidateConnectionSettings()
    {
        if (string.IsNullOrWhiteSpace(txtCredFile.Text))
        {
            ShowValidationError("Please select the Service Account JSON file.", txtCredFile);
            return false;
        }
        if (string.IsNullOrWhiteSpace(txtSpreadsheetId.Text) ||
            txtSpreadsheetId.Text == "Paste your Spreadsheet ID here")
        {
            ShowValidationError("Please enter the Spreadsheet ID.", txtSpreadsheetId);
            return false;
        }
        return true;
    }

    private bool EnsureApiService()
    {
        if (string.IsNullOrWhiteSpace(txtApiUrl.Text)) return false;
        _apiService = new ApiService(txtApiUrl.Text.Trim(), txtApiKey.Text.Trim());
        return true;
    }

    private bool EnsureService()
    {
        try
        {
            _sheetsService = new GoogleSheetsService(
                txtCredFile.Text.Trim(),
                txtSpreadsheetId.Text.Trim(),
                string.IsNullOrWhiteSpace(txtSheetName.Text) ? "Sheet1" : txtSheetName.Text.Trim()
            );
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not load service account credentials:\n\n{ex.Message}",
                "Authentication Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private async Task<(bool Success, string Message)> HandlePurchaseCheckoutAsync()
    {
        if (!EnsureApiService()) 
        {
            return (false, "API URL/Key required for Purchase Mode.");
        }

        var po = new PurchaseOrder
        {
            POCode = $"PUR-{DateTime.Now:yyyyMMdd-HHmmss}",
            Vendor = txtStoreName.Text, // Using StoreName field as Vendor for simplicity here
            Items = _currentOrder!.Details.Select(d => new PurchaseItem(d.ProductCode, d.Product, d.Quantity, d.Price, d.Total)).ToList()
        };

        return await _apiService!.CreatePurchaseAsync(po);
    }

    private async Task RefreshInventoryAsync()
    {
        if (!EnsureApiService()) return;
        
        SetStatus("🔄  Updating Product Cache...", Color.FromArgb(140, 200, 255));
        try
        {
            var products = await _apiService!.GetProductsAsync();
            if (products != null && products.Any())
            {
                _productCache = products;
                UpdateAutoComplete(products);
                SetStatus($"✔  Cache Updated ({_productCache.Count} products)", Color.FromArgb(80, 220, 100));
            }
        }
        catch { /* fail silently but log? */ }
    }

    private void UpdateAutoComplete(List<Product> products)
    {
        var codes = new AutoCompleteStringCollection();
        var names = new AutoCompleteStringCollection();
        
        foreach (var p in products)
        {
            if (!string.IsNullOrEmpty(p.ProductCode))
            {
                // Format: "Code | Name" for better visibility in dropdown
                codes.Add($"{p.ProductCode} | {p.ProductName}");
            }
            if (!string.IsNullOrEmpty(p.ProductName)) names.Add(p.ProductName);
        }

        if (this.InvokeRequired)
        {
            this.Invoke(new Action(() => {
                txtProductCode.AutoCompleteCustomSource = codes;
                txtProductName.AutoCompleteCustomSource = names;
            }));
        }
        else
        {
            txtProductCode.AutoCompleteCustomSource = codes;
            txtProductName.AutoCompleteCustomSource = names;
        }
    }

    private void BtnGenCode_Click(object? sender, EventArgs e)
    {
        string newCode = $"SKU-{DateTime.Now:yyyyMMddHHmmss}";
        txtProductCode.Text = newCode;
        txtProductName.Focus();
    }

    private void TxtProductCode_TextChanged(object? sender, EventArgs e)
    {
        string input = txtProductCode.Text.Trim();
        if (input.Contains(" | ")) return; 

        if (string.IsNullOrEmpty(input))
        {
            lstSuggestions.Visible = false;
            return;
        }

        var matches = _productCache.Where(p => 
            p.ProductCode.Contains(input, StringComparison.OrdinalIgnoreCase) || 
            p.ProductName.Contains(input, StringComparison.OrdinalIgnoreCase))
            .Take(15)
            .ToList();

        if (matches.Any())
        {
            lstSuggestions.Items.Clear();
            foreach (var m in matches) 
                lstSuggestions.Items.Add($"{m.ProductCode} | {m.ProductName}");

            lstSuggestions.Location = new Point(txtProductCode.Left, txtProductCode.Bottom);
            lstSuggestions.Size = new Size(300, Math.Min(200, matches.Count * 22 + 5)); // Auto height
            lstSuggestions.Visible = true;
            lstSuggestions.BringToFront();
        }
        else
        {
            lstSuggestions.Visible = false;
        }
    }

    private void TxtProductCode_KeyDown(object? sender, KeyEventArgs e)
    {
        if (lstSuggestions.Visible)
        {
            if (e.KeyCode == Keys.Down)
            {
                lstSuggestions.Focus();
                if (lstSuggestions.Items.Count > 0) lstSuggestions.SelectedIndex = 0;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                if (lstSuggestions.Items.Count > 0)
                {
                    lstSuggestions.SelectedIndex = 0;
                    SelectSuggestion();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            }
        }
    }

    private void TxtProductCode_Leave(object? sender, EventArgs e)
    {
        // Delay hide slightly so clicking the list still counts
        Task.Delay(200).ContinueWith(_ => {
            if (this.InvokeRequired) this.Invoke(new Action(() => {
                if (!lstSuggestions.Focused) lstSuggestions.Visible = false;
            }));
        });
    }

    private void LstSuggestions_DoubleClick(object? sender, EventArgs e) => SelectSuggestion();

    private void LstSuggestions_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter) SelectSuggestion();
        else if (e.KeyCode == Keys.Escape) lstSuggestions.Visible = false;
    }

    private void SelectSuggestion()
    {
        if (lstSuggestions.SelectedItem == null) return;
        
        string selected = lstSuggestions.SelectedItem.ToString()!;
        string[] parts = selected.Split(" | ");
        if (parts.Length >= 2)
        {
            // Set text WITHOUT triggering TextChanged logic again (handled by the ' | ' check)
            txtProductCode.Text = parts[0];
            txtProductName.Text = parts[1];
            lstSuggestions.Visible = false;
            
            this.BeginInvoke(new Action(() => {
                AutoFillProduct(); // Focus next field
            }));
        }
    }

    private void AutoFillProduct()
    {
        string code = txtProductCode.Text.Trim();
        if (string.IsNullOrEmpty(code)) return;

        var product = _productCache.FirstOrDefault(p => 
            p.ProductCode.Equals(code, StringComparison.OrdinalIgnoreCase));

        if (product != null)
        {
            txtProductName.Text = product.ProductName;
            
            // Use UnitCost in Purchase mode, else UnitPrice
            nudPrice.Value = chkIsPurchase.Checked ? product.UnitCost : product.UnitPrice;
            
            SetStatus($"📦  In Stock: {product.CurrentStock}", 
                product.CurrentStock <= product.MinStock ? Color.FromArgb(240, 80, 80) : Color.FromArgb(140, 200, 255));
            
            nudQuantity.Focus(); // Automatically focus Quantity for faster entry
        }
    }

    private void ClearForm()
    {
        txtProductCode.Text  = string.Empty;
        txtProductName.Text  = string.Empty;
        nudQuantity.Value    = 1;
        nudPrice.Value       = 0;
        nudItemDiscount.Value = 0;
        nudOrderDiscount.Value = 0;
        lblTotalValue.Text   = "0.00";
        txtProductCode.Focus();
    }

    private void SetStatus(string message, Color color)
    {
        statusLabel.Text      = message;
        statusLabel.ForeColor = color;
    }

    private static void ShowValidationError(string message, Control control)
    {
        MessageBox.Show(message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        control.Focus();
    }

    private static string BuildFullError(Exception ex)
    {
        var sb      = new System.Text.StringBuilder();
        var current = ex;
        int depth   = 0;
        while (current != null)
        {
            if (depth > 0) sb.AppendLine($"\n--- Inner Exception (level {depth}) ---");
            sb.AppendLine(current.Message);
            current = current.InnerException;
            depth++;
        }
        return sb.ToString().Trim();
    }

    private static void WriteLog(string error)
    {
        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "debug.log");
            File.AppendAllText(logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{error}\n{new string('-', 60)}\n");
        }
        catch { /* ignore */ }
    }

    private void UpdateTransactionModeUi()
    {
        bool isPurchase = chkIsPurchase.Checked;

        // 1. Safety Check: If we have draft items, ask to clear them before switching
        if (_currentOrder != null && _currentOrder.Details.Count > 0)
        {
            var msg = isPurchase 
                ? "You have a draft sale. Change to Purchase Mode will clear these items. Continue?"
                : "You have a draft purchase. Change to Sale Mode will clear these items. Continue?";

            if (MessageBox.Show(msg, "Confirm Mode Change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                // Unhook event temporarily to reset state without triggering again
                chkIsPurchase.CheckedChanged -= (s, e) => UpdateTransactionModeUi();
                chkIsPurchase.Checked = !isPurchase;
                chkIsPurchase.CheckedChanged += (s, e) => UpdateTransactionModeUi();
                return;
            }
            else
            {
                ClearForm();
                _currentOrder = null;
                dgvRecords.Rows.Clear();
            }
        }

        // 2. Update Input UI
        lblInputTitle.Text = isPurchase ? "📥  New Purchase Entry" : "📦  New Sale Entry";
        btnSave.Text = isPurchase ? "📥  Add to Purchase" : "➕  Add to Order";
        btnSave.BackColor = isPurchase ? Color.FromArgb(100, 60, 150) : Color.FromArgb(40, 130, 80);
        
        lblQuantity.Text = isPurchase ? "Purchase Qty:" : "Quantity:";
        lblPrice.Text = isPurchase ? "Unit Cost:" : "Unit Price:";
        nudPrice.Enabled = isPurchase;

        // 3. Update Action Button (Export -> Save)
        btnExportBill.Text = isPurchase ? "💾  Save Purchase" : "🖨  Export Bill to Excel";
        btnExportBill.BackColor = isPurchase ? Color.FromArgb(70, 70, 120) : Color.FromArgb(90, 55, 10);
        btnExportBill.FlatAppearance.BorderColor = isPurchase ? Color.FromArgb(120, 120, 200) : Color.FromArgb(200, 130, 40);

        // 4. Update Grid Headers
        dgvRecords.Columns["colOrderCode"].HeaderText = isPurchase ? "PO Code" : "Order Code";
        dgvRecords.Columns["colPrice"].HeaderText = isPurchase ? "Unit Cost" : "Price";

        // 5. Contextual Visibility & Dynamic Layout
        btnGenCode.Visible = isPurchase;
        txtProductCode.Width = isPurchase ? 65 : 93; // Expand width when button is hidden

        lblOrderDiscount.Visible = !isPurchase;
        nudOrderDiscount.Visible = !isPurchase;

        // 6. Contextual Grid Refresh: Clear for Purchase, Load for Sale
        if (isPurchase)
        {
            dgvRecords.Rows.Clear(); // Clear list for new purchase entry
            _currentOrder = null;
        }
        else
        {
            _ = RefreshGridHistoryAsync(); // Load sale history when returning to POS
        }
        
        UpdateOrderSummary();
    }

    // Alternating row colors
    private void DgvRecords_RowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0) return;
        dgvRecords.Rows[e.RowIndex].DefaultCellStyle.BackColor = e.RowIndex % 2 == 0
            ? Color.FromArgb(28, 28, 46)
            : Color.FromArgb(33, 33, 52);
    }
}
