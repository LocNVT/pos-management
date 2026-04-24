using ClosedXML.Excel;

namespace POSGoogleSheets;

public record BillRow(string OrderCode, string Time, string ProductName, int Quantity, decimal Price, decimal DiscountPercent, decimal Total);

public class BillExportService
{
    public static string GenerateBill(IList<BillRow> rows, string storeName, string orderCode, decimal orderDiscountPercent, string outputFolder)
    {
        if (rows.Count == 0) throw new InvalidOperationException("No records to export.");

        Directory.CreateDirectory(outputFolder);
        string fileName = $"Bill_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        string outputPath = Path.Combine(outputFolder, fileName);

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Bill");

        // ── Column widths ─────────────────────────────────────────────────
        ws.Column(1).Width = 6;   // No.
        ws.Column(2).Width = 14;  // Time
        ws.Column(3).Width = 30;  // Product
        ws.Column(4).Width = 10;  // Qty
        ws.Column(5).Width = 14;  // Unit Price
        ws.Column(6).Width = 9;   // Disc %
        ws.Column(7).Width = 14;  // Total

        int col = 7; // expanded to 7 columns
        int row = 1;

        // ── Store name header ─────────────────────────────────────────────
        var storeCell = ws.Range(row, 1, row, col).Merge();
        storeCell.Value = storeName.ToUpper();
        storeCell.Style
            .Font.SetBold(true)
            .Font.SetFontSize(20)
            .Font.SetFontColor(XLColor.FromHtml("#1a3a6b"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#dce6f1"));
        ws.Row(row).Height = 36;
        row++;

        // ── Tagline ───────────────────────────────────────────────────────
        var tagCell = ws.Range(row, 1, row, col).Merge();
        tagCell.Value = "SALES INVOICE";
        tagCell.Style
            .Font.SetBold(true)
            .Font.SetFontSize(12)
            .Font.SetFontColor(XLColor.FromHtml("#4472C4"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#f2f5fb"));
        ws.Row(row).Height = 22;
        row++;

        // ── Blank row ─────────────────────────────────────────────────────
        row++;

        // ── Bill metadata ─────────────────────────────────────────────────
        // Bill No
        ws.Cell(row, 1).Value = "Bill No:";
        ws.Cell(row, 1).Style.Font.SetBold(true).Font.SetFontColor(XLColor.Gray);
        ws.Cell(row, 2).Value = orderCode;
        ws.Cell(row, 2).Style.Font.SetBold(true).Font.SetFontColor(XLColor.FromHtml("#1a3a6b"));
        ws.Range(row, 2, row, 3).Merge();

        // Date
        ws.Cell(row, 4).Value = "Date:";
        ws.Cell(row, 4).Style.Font.SetBold(true).Font.SetFontColor(XLColor.Gray)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Range(row, 5, row, 6).Merge();
        ws.Range(row, 5, row, 6).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        ws.Range(row, 5, row, 6).Style
            .Font.SetBold(true)
            .Font.SetFontColor(XLColor.FromHtml("#1a3a6b"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Row(row).Height = 20;
        row++;
        row++; // blank

        // ── Table header ──────────────────────────────────────────────────
        string[] headers = { "No.", "Time", "Product Name", "Qty", "Unit Price", "Disc %", "Total" };
        for (int c = 0; c < headers.Length; c++)
        {
            var hCell = ws.Cell(row, c + 1);
            hCell.Value = headers[c];
            hCell.Style
                .Font.SetBold(true)
                .Font.SetFontColor(XLColor.White)
                .Font.SetFontSize(10)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#4472C4"))
                .Alignment.SetHorizontal(c >= 3
                    ? XLAlignmentHorizontalValues.Center
                    : XLAlignmentHorizontalValues.Left)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetOutsideBorderColor(XLColor.White);
        }
        ws.Row(row).Height = 22;
        row++;

        // ── Data rows ─────────────────────────────────────────────────────
        bool isEven = false;
        int no = 1;
        foreach (var r in rows)
        {
            var bg = isEven ? XLColor.FromHtml("#dce6f1") : XLColor.White;

            ws.Cell(row, 1).Value = no++;
            ws.Cell(row, 2).Value = r.Time;
            ws.Cell(row, 3).Value = r.ProductName;
            ws.Cell(row, 4).Value = r.Quantity;
            ws.Cell(row, 5).Value = (double)r.Price;
            ws.Cell(row, 6).Value = (double)r.DiscountPercent;
            ws.Cell(row, 7).Value = (double)r.Total;

            ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 6).Style.NumberFormat.Format = "0.0'%'";
            ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";

            for (int c = 1; c <= col; c++)
            {
                ws.Cell(row, c).Style
                    .Fill.SetBackgroundColor(bg)
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                    .Border.SetOutsideBorderColor(XLColor.FromHtml("#b8cce4"))
                    .Alignment.SetVertical(XLAlignmentVerticalValues.Center);
            }
            ws.Cell(row, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Cell(row, 4).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Cell(row, 5).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
            ws.Cell(row, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Cell(row, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

            ws.Row(row).Height = 18;
            isEven = !isEven;
            row++;
        }

        // ── Subtotal separator ────────────────────────────────────────────
        row++;

        // ── Totals ────────────────────────────────────────────────────────
        decimal subtotal = rows.Sum(r => r.Total);
        decimal orderDiscountAmount = subtotal * (orderDiscountPercent / 100);
        decimal grandTotal = subtotal - orderDiscountAmount;

        // Subtotal row
        ws.Cell(row, 6).Value = "Subtotal:";
        ws.Cell(row, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right).Font.SetBold(true);
        ws.Cell(row, 7).Value = (double)subtotal;
        ws.Cell(row, 7).Style.NumberFormat.SetFormat("#,##0.00").Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        row++;

        // Order Discount row
        ws.Cell(row, 6).Value = $"Order Disc ({orderDiscountPercent}%):";
        ws.Cell(row, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right).Font.SetItalic(true);
        ws.Cell(row, 7).Value = -(double)orderDiscountAmount;
        ws.Cell(row, 7).Style.NumberFormat.SetFormat("-#,##0.00").Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right).Font.SetFontColor(XLColor.Red);
        row++;

        // Grand Total row
        var labelRange = ws.Range(row, 1, row, 6).Merge();
        labelRange.Value = "GRAND TOTAL";
        labelRange.Style
            .Font.SetBold(true)
            .Font.SetFontSize(12)
            .Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#1a3a6b"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

        var totalCell = ws.Cell(row, 7);
        totalCell.Value = (double)grandTotal;
        totalCell.Style
            .NumberFormat.SetFormat("#,##0.00")
            .Font.SetBold(true)
            .Font.SetFontSize(12)
            .Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#1a3a6b"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        ws.Row(row).Height = 26;
        row++;
        row++;

        // ── Thank you footer ─────────────────────────────────────────────
        var footerCell = ws.Range(row, 1, row, col).Merge();
        footerCell.Value = "Thank you for your purchase! 🙏";
        footerCell.Style
            .Font.SetItalic(true)
            .Font.SetFontSize(11)
            .Font.SetFontColor(XLColor.FromHtml("#4472C4"))
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        // ── Page setup ────────────────────────────────────────────────────
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.PageOrientation = XLPageOrientation.Portrait;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.Margins.Left   = 0.5;
        ws.PageSetup.Margins.Right  = 0.5;
        ws.PageSetup.Margins.Top    = 0.75;
        ws.PageSetup.Margins.Bottom = 0.75;

        wb.SaveAs(outputPath);
        return outputPath;
    }
}
