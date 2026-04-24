namespace POSGoogleSheets;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // Header
    private Panel pnlHeader;
    private Label lblAppTitle;

    // Settings panel
    private Panel pnlSettings;
    private Label lblSettingsTitle;
    private Button btnToggleSettings;
    private Label lblCredFile;
    private TextBox txtCredFile;
    private Button btnBrowseCred;
    private Label lblSpreadsheetId;
    private TextBox txtSpreadsheetId;
    private Label lblSheetName;
    private TextBox txtSheetName;
    private Label lblStoreName;
    private TextBox txtStoreName;
    private Label lblOrdersSheet;
    private TextBox txtOrdersSheet;
    private Label lblOrderDetailsSheet;
    private TextBox txtOrderDetailsSheet;
    private Label lblApiUrl;
    private TextBox txtApiUrl;
    private Label lblApiKey;
    private TextBox txtApiKey;

    // Export panel
    private Button btnExportBill;

    // Input panel
    private Panel pnlInput;
    private Label lblInputTitle;
    private Label lblProductCode;
    private TextBox txtProductCode;
    private Label lblProductName;
    private TextBox txtProductName;
    private Button btnGenCode;
    private ListBox lstSuggestions;
    private Button btnLoadOrders;
    private Label lblQuantity;
    private NumericUpDown nudQuantity;
    private Label lblPrice;
    private NumericUpDown nudPrice;
    private Label lblTotal;
    private Label lblTotalValue;
    private Button btnSave;
    private Button btnClear;
    private Label lblItemDiscount;
    private NumericUpDown nudItemDiscount;
    private Label lblOrderDiscount;
    private NumericUpDown nudOrderDiscount;

    // Grid panel
    private Panel pnlGrid;
    private Label lblGridTitle;
    private DataGridView dgvRecords;

    // Summary section
    private Panel pnlSummary;
    private Label lblSubtotalValue;
    private Label lblOrderDiscountSummaryValue;
    private Label lblGrandTotalValue;

    // Status strip
    private StatusStrip statusStrip;
    private ToolStripStatusLabel statusLabel;

    private CheckBox chkIsPurchase;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.SuspendLayout();

        // ── Form ──────────────────────────────────────────────────────────
        this.Text = "POS — Google Sheets";
        this.ClientSize = new Size(960, 820);
        this.BackColor = Color.FromArgb(18, 18, 30);
        this.Font = new Font("Segoe UI", 9.5f);
        this.MinimumSize = new Size(760, 700);
        this.StartPosition = FormStartPosition.CenterScreen;

        // ── Header ────────────────────────────────────────────────────────
        pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Color.FromArgb(30, 30, 48)
        };
        lblAppTitle = new Label
        {
            Text = "🛒  POS  ·  Google Sheets",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.FromArgb(130, 190, 255),
            AutoSize = true,
            Location = new Point(20, 15)
        };
        pnlHeader.Controls.Add(lblAppTitle);

        // ── Status Strip ─────────────────────────────────────────────────
        statusStrip = new StatusStrip { BackColor = Color.FromArgb(22, 22, 36) };
        statusLabel = new ToolStripStatusLabel
        {
            Text = "Ready",
            ForeColor = Color.FromArgb(150, 200, 150),
            Font = new Font("Segoe UI", 9f)
        };
        statusStrip.Items.Add(statusLabel);

        // ── Left (Settings + Input) ────────────────────────────────────────
        var pnlLeft = new Panel
        {
            Dock = DockStyle.Left,
            Width = 450,
            Padding = new Padding(12, 8, 8, 8),
            BackColor = Color.Transparent
        };

        // Settings card — collapsible
        pnlSettings = CreateCard(pnlLeft, 0, 0, 426, 420);
        lblSettingsTitle = CreateSectionLabel("⚙  Connection Settings", pnlSettings, 12, 10);

        btnToggleSettings = new Button
        {
            Text = "▲ Hide",
            Location = new Point(352, 8),
            Size = new Size(62, 22),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(40, 40, 65),
            ForeColor = Color.FromArgb(160, 190, 255),
            Font = new Font("Segoe UI", 8f),
            Cursor = Cursors.Hand
        };
        btnToggleSettings.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 100);
        btnToggleSettings.Click += BtnToggleSettings_Click;
        pnlSettings.Controls.Add(btnToggleSettings);

        lblCredFile = CreateLabel("Service Account JSON:", pnlSettings, 12, 42);
        txtCredFile = CreateTextBox(pnlSettings, 12, 60, 240, "service-account.json");
        btnBrowseCred = new Button
        {
            Text = "Browse",
            Location = new Point(260, 59),
            Size = new Size(80, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(50, 80, 130),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        btnBrowseCred.FlatAppearance.BorderColor = Color.FromArgb(80, 120, 200);
        btnBrowseCred.Click += BtnBrowseCred_Click;
        pnlSettings.Controls.Add(btnBrowseCred);

        lblSpreadsheetId = CreateLabel("Spreadsheet ID:", pnlSettings, 12, 100);
        txtSpreadsheetId = CreateTextBox(pnlSettings, 12, 118, 328, "Paste your Spreadsheet ID here");

        lblSheetName = CreateLabel("Sheet / Tab Name:", pnlSettings, 12, 152);
        txtSheetName = CreateTextBox(pnlSettings, 12, 170, 160, "Sheet1");

        lblStoreName = CreateLabel("Store Name (for Bill):", pnlSettings, 12, 204);
        txtStoreName = CreateTextBox(pnlSettings, 12, 222, 328, "My Store");

        // Orders Tab / Details Tab (side by side)
        lblOrdersSheet = CreateLabel("Orders Tab:", pnlSettings, 12, 258);
        txtOrdersSheet = CreateTextBox(pnlSettings, 12, 276, 154, "Orders");
        lblOrderDetailsSheet = CreateLabel("Details Tab:", pnlSettings, 178, 258);
        txtOrderDetailsSheet = CreateTextBox(pnlSettings, 178, 276, 162, "OrderDetails");

        lblApiUrl = CreateLabel("API URL (GAS):", pnlSettings, 12, 312);
        txtApiUrl = CreateTextBox(pnlSettings, 12, 330, 398, "https://script.google.com/...");
        
        lblApiKey = CreateLabel("API Key:", pnlSettings, 12, 364);
        txtApiKey = CreateTextBox(pnlSettings, 12, 382, 398, "pos-secret-123");

        // Input card
        pnlInput = CreateCard(pnlLeft, 0, 432, 426, 380);
        lblInputTitle = CreateSectionLabel("📦  New Sale Entry", pnlInput, 12, 10);

        chkIsPurchase = new CheckBox
        {
            Text = "Purchase Mode (Import)",
            Location = new Point(260, 10),
            AutoSize = true,
            ForeColor = Color.FromArgb(200, 150, 255),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };
        pnlInput.Controls.Add(chkIsPurchase);

        lblProductCode = CreateLabel("Code:", pnlInput, 12, 44);
        txtProductCode = CreateTextBox(pnlInput, 12, 62, 65, ""); // Shrunk for gen button
        txtProductCode.TabIndex = 0;
        txtProductCode.AutoCompleteMode = AutoCompleteMode.None; // Manual contains search
        txtProductCode.TextChanged += TxtProductCode_TextChanged;
        txtProductCode.KeyDown += TxtProductCode_KeyDown;
        txtProductCode.Leave += TxtProductCode_Leave;

        btnGenCode = new Button
        {
            Text = "✨",
            Location = new Point(81, 62),
            Size = new Size(26, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 60, 85),
            ForeColor = Color.Gold,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        btnGenCode.FlatAppearance.BorderSize = 0;
        btnGenCode.Click += BtnGenCode_Click;
        pnlInput.Controls.Add(btnGenCode);

        // Custom suggestion list for 'Contains' matching
        lstSuggestions = new ListBox
        {
            Visible = false,
            BackColor = Color.FromArgb(45, 45, 65),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.5f),
            Width = 250,
            Height = 150
        };
        lstSuggestions.DoubleClick += LstSuggestions_DoubleClick;
        lstSuggestions.KeyDown += LstSuggestions_KeyDown;
        pnlInput.Controls.Add(lstSuggestions);
        lstSuggestions.BringToFront();
        txtProductName = CreateTextBox(pnlInput, 110, 62, 300, "");
        txtProductName.TabIndex = 1;

        lblQuantity = CreateLabel("Quantity:", pnlInput, 12, 102);
        nudQuantity = new NumericUpDown
        {
            Location = new Point(12, 120),
            Size = new Size(182, 28),
            Minimum = 1,
            Maximum = 9999,
            Value = 1,
            BackColor = Color.FromArgb(38, 38, 58),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f)
        };
        nudQuantity.ValueChanged += RecalcTotal;
        pnlInput.Controls.Add(nudQuantity);
        nudQuantity.TabIndex = 2;
        nudQuantity.Maximum = 9999; 

        lblPrice = CreateLabel("Unit Price:", pnlInput, 204, 102);
        nudPrice = new NumericUpDown
        {
            Location = new Point(204, 120),
            Size = new Size(206, 28),
            Minimum = 0,
            Maximum = 9999999,
            DecimalPlaces = 2,
            Value = 0,
            Enabled = false, // Locked by default for Sales
            BackColor = Color.FromArgb(38, 38, 58),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f)
        };
        nudPrice.ValueChanged += RecalcTotal;
        pnlInput.Controls.Add(nudPrice);
        nudPrice.TabIndex = 3;

        lblItemDiscount = CreateLabel("Item Discount (%):", pnlInput, 12, 156);
        nudItemDiscount = new NumericUpDown
        {
            Location = new Point(12, 174),
            Size = new Size(398, 28), // Expanded to fill width
            Maximum = 100,
            DecimalPlaces = 1,
            BackColor = Color.FromArgb(38, 38, 58),
            ForeColor = Color.Gold,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f)
        };
        nudItemDiscount.ValueChanged += RecalcTotal;
        pnlInput.Controls.Add(nudItemDiscount);
        nudItemDiscount.TabIndex = 4;

        // Total display
        var pnlTotal = new Panel
        {
            Location = new Point(12, 218),
            Size = new Size(328, 52),
            BackColor = Color.FromArgb(28, 58, 38)
        };
        pnlTotal.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(60, 160, 80), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, pnlTotal.Width - 1, pnlTotal.Height - 1);
        };
        lblTotal = new Label
        {
            Text = "TOTAL",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(100, 200, 100),
            Location = new Point(10, 6),
            AutoSize = true
        };
        lblTotalValue = new Label
        {
            Text = "0.00",
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 240, 120),
            Location = new Point(8, 18),
            AutoSize = true
        };
        pnlTotal.Controls.AddRange(new Control[] { lblTotal, lblTotalValue });
        pnlInput.Controls.Add(pnlTotal);

        btnSave = new Button
        {
            Text = "➕  Add to Order",
            Location = new Point(12, 288),
            Size = new Size(220, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(40, 130, 80),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderColor = Color.FromArgb(60, 180, 100);
        btnSave.Click += BtnSave_Click;
        pnlInput.Controls.Add(btnSave);

        btnClear = new Button
        {
            Text = "✖  Clear",
            Location = new Point(242, 288),
            Size = new Size(98, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(90, 30, 40),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f),
            Cursor = Cursors.Hand
        };
        btnClear.FlatAppearance.BorderColor = Color.FromArgb(160, 60, 70);
        btnClear.Click += BtnClear_Click;
        pnlInput.Controls.Add(btnClear);

        // Export Bill button (below input card)
        btnExportBill = new Button
        {
            Text = "🖨  Export Bill to Excel",
            Location = new Point(12, 824),
            Size = new Size(426, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(90, 55, 10),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportBill.FlatAppearance.BorderColor = Color.FromArgb(200, 130, 40);
        btnExportBill.Click += BtnExportBill_Click;
        pnlLeft.Controls.Add(btnExportBill);

        pnlLeft.Controls.AddRange(new Control[] { pnlSettings, pnlInput });

        // ── Right (Grid) ───────────────────────────────────────────────────
        var pnlRight = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 8, 12, 8),
            BackColor = Color.Transparent
        };

        pnlGrid = CreateCard(pnlRight, 0, 0, 0, 0);
        pnlGrid.Dock = DockStyle.Fill;
        lblGridTitle = CreateSectionLabel("📋  Session Records", pnlGrid, 12, 10);

        btnLoadOrders = new Button
        {
            Text = "📂  Load Orders",
            Location = new Point(300, 6),
            Size = new Size(128, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(35, 55, 100),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5f),
            Cursor = Cursors.Hand
        };
        btnLoadOrders.FlatAppearance.BorderColor = Color.FromArgb(80, 120, 200);
        btnLoadOrders.Click += BtnLoadOrders_Click;
        pnlGrid.Controls.Add(btnLoadOrders);

        dgvRecords = new DataGridView
        {
            Location = new Point(8, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Width = pnlGrid.Width - 16,
            Height = pnlGrid.Height - 160, // Adjusted for taller summary
            BackgroundColor = Color.FromArgb(22, 22, 38),
            GridColor = Color.FromArgb(50, 50, 70),
            BorderStyle = BorderStyle.None,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(28, 28, 46),
                ForeColor = Color.FromArgb(210, 210, 230),
                SelectionBackColor = Color.FromArgb(50, 80, 130),
                SelectionForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f)
            },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(38, 38, 62),
                ForeColor = Color.FromArgb(130, 190, 255),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Padding(4, 0, 0, 0)
            },
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 36,
            RowTemplate = { Height = 32 },
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        };
        dgvRecords.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "Order Code",   Name = "colOrderCode",   FillWeight = 18, ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Time",         Name = "colTime",        FillWeight = 12, ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Code",         Name = "colProductCode", FillWeight = 10, ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Product",      Name = "colProduct",     FillWeight = 22, ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Qty",          Name = "colQty",         FillWeight = 7  },
            new DataGridViewTextBoxColumn { HeaderText = "Price",        Name = "colPrice",       FillWeight = 11, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } },
            new DataGridViewTextBoxColumn { HeaderText = "Total",        Name = "colTotal",       FillWeight = 11, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } },
            new DataGridViewTextBoxColumn { HeaderText = "Status",       Name = "colStatus",      FillWeight = 12, ReadOnly = true }
        );
        dgvRecords.RowPrePaint += DgvRecords_RowPrePaint;

        pnlGrid.Controls.Add(dgvRecords);

        // ── Summary Panel ──────────────────────────────────────────────────
        pnlSummary = new Panel
        {
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Location = new Point(8, pnlGrid.Height - 116),
            Size = new Size(pnlGrid.Width - 16, 108),
            BackColor = Color.FromArgb(32, 32, 50),
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblSub = CreateLabel("Subtotal:", pnlSummary, 12, 10);
        lblSubtotalValue = CreateLabel("0 ₫", pnlSummary, 200, 10);
        lblSubtotalValue.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        lblSubtotalValue.ForeColor = Color.White;
        lblSubtotalValue.TextAlign = ContentAlignment.TopRight;
        lblSubtotalValue.AutoSize = false;
        lblSubtotalValue.Size = new Size(110, 20);

        lblOrderDiscount = CreateLabel("Order Discount (%):", pnlSummary, 12, 36);
        nudOrderDiscount = new NumericUpDown
        {
            Location = new Point(140, 34),
            Size = new Size(70, 22),
            Maximum = 100,
            DecimalPlaces = 1,
            BackColor = Color.FromArgb(38, 38, 58),
            ForeColor = Color.LightCoral,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f)
        };
        nudOrderDiscount.ValueChanged += RecalcTotal;
        pnlSummary.Controls.Add(nudOrderDiscount);

        lblOrderDiscountSummaryValue = CreateLabel("0 ₫", pnlSummary, 210, 36);
        lblOrderDiscountSummaryValue.ForeColor = Color.LightCoral;
        lblOrderDiscountSummaryValue.TextAlign = ContentAlignment.TopRight;
        lblOrderDiscountSummaryValue.AutoSize = false;
        lblOrderDiscountSummaryValue.Size = new Size(100, 20);

        var lblGrand = CreateLabel("Grand Total:", pnlSummary, 12, 68);
        lblGrandTotalValue = CreateLabel("0 ₫", pnlSummary, 150, 68);
        lblGrandTotalValue.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        lblGrandTotalValue.ForeColor = Color.FromArgb(100, 255, 100);
        lblGrandTotalValue.TextAlign = ContentAlignment.TopRight;
        lblGrandTotalValue.AutoSize = false;
        lblGrandTotalValue.Size = new Size(160, 28);

        pnlGrid.Controls.Add(pnlSummary);
        pnlRight.Controls.Add(pnlGrid);

        // ── Layout ────────────────────────────────────────────────────────
        this.Controls.Add(pnlRight);
        this.Controls.Add(pnlLeft);
        this.Controls.Add(pnlHeader);
        this.Controls.Add(statusStrip);

        pnlGrid.Resize += (s, e) =>
        {
            dgvRecords.Width  = pnlGrid.Width  - 16;
            dgvRecords.Height = pnlGrid.Height - 160; // Leave room for pnlSummary
            btnLoadOrders.Left = pnlGrid.Width - btnLoadOrders.Width - 12;
        };

        this.ResumeLayout(false);
        this.PerformLayout();
    }

    // ── Helpers ───────────────────────────────────────────────────────────
    private static Panel CreateCard(Control parent, int x, int y, int w, int h)
    {
        var p = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(w, h),
            BackColor = Color.FromArgb(26, 26, 44),
            Padding = new Padding(4)
        };
        p.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(55, 55, 80), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        parent.Controls.Add(p);
        return p;
    }

    private static Label CreateSectionLabel(string text, Control parent, int x, int y)
    {
        var l = new Label
        {
            Text = text,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(130, 190, 255),
            AutoSize = true,
            Location = new Point(x, y)
        };
        parent.Controls.Add(l);
        return l;
    }

    private static Label CreateLabel(string text, Control parent, int x, int y)
    {
        var l = new Label
        {
            Text = text,
            ForeColor = Color.FromArgb(160, 160, 190),
            AutoSize = true,
            Location = new Point(x, y)
        };
        parent.Controls.Add(l);
        return l;
    }

    private static TextBox CreateTextBox(Control parent, int x, int y, int width, string placeholder)
    {
        var tb = new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(width, 28),
            BackColor = Color.FromArgb(38, 38, 58),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f),
            PlaceholderText = placeholder,
            AutoCompleteMode = AutoCompleteMode.Suggest,
            AutoCompleteSource = AutoCompleteSource.CustomSource
        };
        parent.Controls.Add(tb);
        return tb;
    }
}
