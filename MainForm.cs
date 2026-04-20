namespace POSGoogleSheets;

public partial class MainForm : Form
{
    private GoogleSheetsService? _sheetsService;
    private bool _settingsExpanded = true;
    private const int SettingsExpandedHeight  = 310;
    private const int SettingsCollapsedHeight = 36;

    // ── Order state ───────────────────────────────────────────────────────
    private Order? _currentOrder;

    public MainForm()
    {
        InitializeComponent();
        RecalcTotal(null, EventArgs.Empty);
        LoadSettings();

        // Persist settings on any field change
        txtCredFile.TextChanged          += (_, _) => SaveSettings();
        txtSpreadsheetId.TextChanged     += (_, _) => SaveSettings();
        txtSheetName.TextChanged         += (_, _) => SaveSettings();
        txtStoreName.TextChanged         += (_, _) => SaveSettings();
        txtOrdersSheet.TextChanged       += (_, _) => SaveSettings();
        txtOrderDetailsSheet.TextChanged += (_, _) => SaveSettings();
        this.FormClosing                 += (_, _) => SaveSettings();

        // Grid events
        dgvRecords.CellBeginEdit += DgvRecords_CellBeginEdit;
        dgvRecords.CellEndEdit   += DgvRecords_CellEndEdit;
        dgvRecords.MouseDown     += DgvRecords_MouseDown;

        // Tooltips
        var tt = new ToolTip();
        tt.SetToolTip(btnBrowseCred,     "Browse for your Google Service Account JSON file");
        tt.SetToolTip(btnToggleSettings, "Show / hide connection settings");
        tt.SetToolTip(btnSave,           "Add this product to the current draft order");
        tt.SetToolTip(btnClear,          "Clear input fields");
        tt.SetToolTip(btnExportBill,     "Save order to Google Sheets & export Excel bill — resets form");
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
            OrderDetailsSheetName = txtOrderDetailsSheet.Text.Trim()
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
        decimal total = nudQuantity.Value * nudPrice.Value;
        lblTotalValue.Text = total.ToString("N2");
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
            ProductCode = txtProductCode.Text.Trim(),
            Product     = txtProductName.Text.Trim(),
            Quantity    = (int)nudQuantity.Value,
            Price       = nudPrice.Value,
            Time        = DateTime.Now.ToString("HH:mm:ss")
        };

        _currentOrder.Details.Add(detail);
        AddDraftGridRow(_currentOrder.OrderCode, detail);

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
                "No draft items in the current order.\nAdd at least one product first.",
                "Nothing to Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ValidateConnectionSettings()) return;
        if (!EnsureService()) return;

        btnExportBill.Enabled = false;
        btnExportBill.Text    = "⏳  Saving…";
        SetStatus("Saving order to Google Sheets…", Color.FromArgb(200, 200, 80));

        string ordersTab  = string.IsNullOrWhiteSpace(txtOrdersSheet.Text)       ? "Orders"       : txtOrdersSheet.Text.Trim();
        string detailsTab = string.IsNullOrWhiteSpace(txtOrderDetailsSheet.Text) ? "OrderDetails" : txtOrderDetailsSheet.Text.Trim();

        try
        {
            // 1 — Save to Google Sheets
            await _sheetsService!.EnsureOrderTabsAsync(ordersTab, detailsTab);
            await _sheetsService!.SaveOrderAsync(_currentOrder, ordersTab, detailsTab);

            // 2 — Mark grid rows as Successful and detach draft reference
            MarkOrderRowsInGrid(_currentOrder.OrderCode, OrderStatus.Successful);

            // 3 — Capture order ref then reset state for next order
            var savedOrder = _currentOrder;
            _currentOrder = null;
            ClearForm();

            SetStatus($"✔  Order {savedOrder.OrderCode} saved to Sheets. Generating bill…",
                Color.FromArgb(80, 220, 100));

            // 4 — Generate Excel bill (separate try so Sheets save is never undone)
            try
            {
                string storeName    = string.IsNullOrWhiteSpace(txtStoreName.Text) ? "My Store" : txtStoreName.Text.Trim();
                string outputFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "POS Bills");

                var billRows = savedOrder.Details
                    .Select(d => new BillRow(savedOrder.OrderCode, d.Time, d.Product, d.Quantity, d.Price, d.Total))
                    .ToList();

                string path = BillExportService.GenerateBill(billRows, storeName, savedOrder.OrderCode, outputFolder);

                SetStatus($"📄  Bill exported: {Path.GetFileName(path)}", Color.FromArgb(200, 160, 60));

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName        = path,
                    UseShellExecute = true
                });
            }
            catch (Exception billEx)
            {
                WriteLog($"Bill export error: {billEx.Message}");
                SetStatus("⚠  Order saved to Sheets but bill export failed.", Color.FromArgb(240, 180, 50));
                MessageBox.Show(
                    $"Order saved to Google Sheets, but Excel export failed:\n\n{billEx.Message}",
                    "Export Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            var fullError = BuildFullError(ex);
            WriteLog(fullError);
            SetStatus($"✖  Google Sheets save failed: {ex.Message}", Color.FromArgb(240, 80, 80));
            MessageBox.Show(
                $"Failed to save order to Google Sheets:\n\n{fullError}\n\n📄 Full log: debug.log",
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnExportBill.Enabled = true;
            btnExportBill.Text    = "🖨  Export Bill to Excel";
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
            detail.Price.ToString("N2"),
            detail.Total.ToString("N2"),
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
    private static string GenerateOrderCode()
    {
        // Use date + time-to-the-second: unique across restarts, human-readable.
        // e.g. ORD-20260420-142235
        return $"ORD-{DateTime.Now:yyyyMMdd-HHmmss}";
    }

    // ── Load Orders from Google Sheets ────────────────────────────────────
    private async void BtnLoadOrders_Click(object? sender, EventArgs e)
    {
        if (_currentOrder != null && _currentOrder.Details.Count > 0)
        {
            var warn = MessageBox.Show(
                "Loading will refresh the grid with Sheets data.\n" +
                "Your current draft order is still active and can still be exported.\n\nContinue?",
                "Load Orders", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (warn != DialogResult.Yes) return;
        }

        if (!ValidateConnectionSettings()) return;
        if (!EnsureService()) return;

        btnLoadOrders.Enabled = false;
        btnLoadOrders.Text    = "⏳ Loading…";
        SetStatus("Loading orders from Google Sheets…", Color.FromArgb(200, 200, 80));

        try
        {
            string ordersTab  = string.IsNullOrWhiteSpace(txtOrdersSheet.Text)       ? "Orders"       : txtOrdersSheet.Text.Trim();
            string detailsTab = string.IsNullOrWhiteSpace(txtOrderDetailsSheet.Text) ? "OrderDetails" : txtOrderDetailsSheet.Text.Trim();

            var loaded = await _sheetsService!.LoadOrdersAsync(ordersTab, detailsTab);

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
                string statusText  = isCancelled ? "🚫 Cancelled" : "✔ Saved";
                Color  statusColor = isCancelled ? Color.FromArgb(220, 80, 80) : Color.FromArgb(80, 200, 100);

                int idx = dgvRecords.Rows.Add(
                    r.OrderCode,
                    timeStr,
                    r.ProductCode,
                    r.Product,
                    r.Qty > 0 ? (object)r.Qty : "",
                    r.Price.ToString("N2"),
                    r.Total.ToString("N2"),
                    statusText
                );

                var gridRow = dgvRecords.Rows[idx];
                gridRow.Tag = new GridRowData { OrderCode = r.OrderCode, Detail = null };
                gridRow.Cells["colStatus"].Style.ForeColor = statusColor;
                gridRow.Cells["colStatus"].Style.Font      = new Font("Segoe UI", 9f, FontStyle.Bold);
            }

            SetStatus($"📂  Loaded {loaded.Count} row(s) from Google Sheets.", Color.FromArgb(140, 200, 255));
        }
        catch (Exception ex)
        {
            WriteLog($"Load orders error: {ex.Message}");
            SetStatus($"✖  Failed to load orders: {ex.Message}", Color.FromArgb(240, 80, 80));
            MessageBox.Show(
                $"Failed to load orders:\n\n{ex.Message}",
                "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnLoadOrders.Enabled = true;
            btnLoadOrders.Text    = "📂  Load Orders";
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

    private void ClearForm()
    {
        txtProductCode.Text = string.Empty;
        txtProductName.Text = string.Empty;
        nudQuantity.Value   = 1;
        nudPrice.Value      = 0;
        lblTotalValue.Text  = "0.00";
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

    // Alternating row colors
    private void DgvRecords_RowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0) return;
        dgvRecords.Rows[e.RowIndex].DefaultCellStyle.BackColor = e.RowIndex % 2 == 0
            ? Color.FromArgb(28, 28, 46)
            : Color.FromArgb(33, 33, 52);
    }
}
