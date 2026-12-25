using System.Drawing;
using System.Globalization;
using App.Modules.PMS.Application.DTO;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng tệp Excel HAI trang tính của F-15-11 (R-15-11-30, 33): «Đối chiếu» (bảng nhóm thuế suất, kèm dải cảnh báo lệch) và «Bill chưa có hoá đơn» (mọi dòng khớp bộ lọc). Hàm xuất của lõi chỉ làm một trang
/// tính nên dựng ở module. Mọi chữ ghi bằng <c>Value</c> (ô chuỗi) và chuỗi mở đầu bằng ký tự công thức được đánh dấu <c>QuotePrefix</c> như hàm xuất của lõi (R47.J).
/// </summary>
internal static class RevenueReconciliationWorkbook
{
    /// <summary>Tên trang tính đối chiếu.</summary>
    public const string ReconciliationSheet = "Đối chiếu";

    /// <summary>Tên trang tính bill.</summary>
    public const string BillSheet = "Bill chưa có hoá đơn";

    private const string MoneyFormat = "#,##0;-#,##0;0";
    private const string Missing = "-";

    /// <summary>Hàm làm gì: dựng tệp từ kết quả ĐỦ dòng. Tham số: <paramref name="report"/>. Trả về: nội dung xlsx. Tác dụng phụ: không.</summary>
    /// <param name="report">Kết quả đối chiếu (mọi bill).</param>
    /// <returns>Nội dung tệp.</returns>
    public static byte[] Build(RevenueReportReconciliationDTO report)
    {
        using var package = new ExcelPackage();
        Reconciliation(package.Workbook.Worksheets.Add(ReconciliationSheet), report);
        Bills(package.Workbook.Worksheets.Add(BillSheet), report);
        foreach (var sheet in package.Workbook.Worksheets)
            MarkFormulaLikeAsText(sheet);
        return package.GetAsByteArray();
    }

    /// <summary>
    /// Hàm làm gì: chuỗi bắt đầu bằng <c>=</c> <c>+</c> <c>-</c> <c>@</c>, tab hoặc CR (tên đối tác, mã đặt phòng, đầu tệp…) được đánh dấu chuỗi thuần để sửa ô, dán hoặc lưu CSV không biến thành công thức
    /// (cùng luật với hàm xuất của lõi, hàm đó không công khai). Tác dụng phụ: đặt kiểu ô; chữ hiển thị không đổi.
    /// </summary>
    private static void MarkFormulaLikeAsText(ExcelWorksheet sheet)
    {
        foreach (var cell in sheet.Cells[sheet.Dimension.Address])
            if (cell.Value is string text && text.Length > 0 && text != Missing && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
                cell.Style.QuotePrefix = true;
    }

    /// <summary>Khối đầu trang tính: tiêu đề khách sạn, tên báo cáo, bộ lọc, «Số liệu lúc», người thực hiện. Trả về dòng trống kế tiếp.</summary>
    private static int Title(ExcelWorksheet sheet, RevenueReportHeaderDTO header)
    {
        var row = 1;
        foreach (var line in new[] { header.CompanyReportTitle1, header.CompanyReportTitle2, header.HotelName, header.Address })
            if (!string.IsNullOrWhiteSpace(line))
                sheet.Cells[row++, 1].Value = line;
        sheet.Cells[row, 1].Value = header.ReportName;
        sheet.Cells[row, 1].Style.Font.Bold = true;
        sheet.Cells[row++, 1].Style.Font.Size = 14;
        sheet.Cells[row++, 1].Value = header.FilterText;
        sheet.Cells[row++, 1].Value = $"Số liệu lúc {header.DataAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)} · Ngày hệ thống {RevenueReportRules.Day(header.SystemDate)}";
        sheet.Cells[row++, 1].Value = $"Người thực hiện: {header.UserObject?.DisplayName ?? "#" + header.UserId.ToString(CultureInfo.InvariantCulture)}";
        return row + 1;
    }

    /// <summary>Trang «Đối chiếu»: dải ghi chú, đầu bảng ba nhóm cột, năm nhóm thuế suất và hàng Tổng; ô chênh lệch khác 0 được tô.</summary>
    private static void Reconciliation(ExcelWorksheet sheet, RevenueReportReconciliationDTO report)
    {
        var row = Title(sheet, report.Header);
        if (!report.HasInvoices)
            sheet.Cells[row++, 1].Value = RevenueReportRules.MsgNoInvoiceNote;
        var mismatched = report.Rows.Where(x => x.Mismatch != 0m).ToList();
        foreach (var line in mismatched.Take(RevenueReportRules.MaxMismatches))
            sheet.Cells[row++, 1].Value = $"Nhóm {line.Label}: tổng cộng khác trước thuế + thuế — lệch {line.Mismatch.ToString("#,0", CultureInfo.InvariantCulture)} đồng";
        if (mismatched.Count > 0)
            sheet.Cells[row++, 1].Value = $"Số dòng lệch: {mismatched.Count.ToString(CultureInfo.InvariantCulture)}";

        var top = row;
        sheet.Cells[row, 1].Value = "Nhóm thuế suất";
        sheet.Cells[row, 1, row + 1, 1].Merge = true;
        var groups = new[] { "Sổ cái", "Hoá đơn", "Chênh lệch" };
        for (var i = 0; i < groups.Length; i++)
        {
            var column = 2 + i * 3;
            sheet.Cells[row, column].Value = groups[i];
            sheet.Cells[row, column, row, column + 2].Merge = true;
            sheet.Cells[row + 1, column].Value = "Trước thuế";
            sheet.Cells[row + 1, column + 1].Value = "Thuế";
            sheet.Cells[row + 1, column + 2].Value = "Tổng cộng";
        }

        HeaderStyle(sheet.Cells[row, 1, row + 1, 10]);
        row += 2;
        foreach (var line in report.Rows.Append(report.Total))
        {
            sheet.Cells[row, 1].Value = line.Label;
            var values = new decimal?[]
            {
                line.LedgerBeforeTax, line.LedgerTax, line.LedgerTotal, line.InvoiceBeforeTax, line.InvoiceTax, line.InvoiceTotal, line.DiffBeforeTax, line.DiffTax, line.DiffTotal,
            };
            for (var i = 0; i < values.Length; i++)
            {
                var cell = sheet.Cells[row, 2 + i];
                Money(cell, values[i]);
                if (i >= 6 && values[i] is { } difference && difference != 0m)
                {
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 242, 204));
                }
            }

            row++;
        }

        sheet.Cells[row - 1, 1, row - 1, 10].Style.Font.Bold = true;
        Borders(sheet.Cells[top, 1, row - 1, 10]);
        sheet.Column(1).Width = 18;
        for (var column = 2; column <= 10; column++)
            sheet.Column(column).Width = 16;
    }

    /// <summary>Trang «Bill chưa có hoá đơn»: mọi dòng khớp kỳ và dòng tổng.</summary>
    private static void Bills(ExcelWorksheet sheet, RevenueReportReconciliationDTO report)
    {
        var row = Title(sheet, report.Header);
        var top = row;
        string[] titles = ["STT", "Mã đặt phòng", "Đối tác", "Ngày hoàn tất đơn", "Folio", "Trang", "Số giao dịch hiệu lực", "Tổng Revenue"];
        double[] widths = [8, 20, 34, 18, 16, 8, 22, 18];
        for (var i = 0; i < titles.Length; i++)
        {
            sheet.Cells[row, i + 1].Value = titles[i];
            sheet.Column(i + 1).Width = widths[i];
        }

        HeaderStyle(sheet.Cells[row, 1, row, titles.Length]);
        row++;
        var number = 0;
        foreach (var bill in report.Bills)
        {
            sheet.Cells[row, 1].Value = ++number;
            sheet.Cells[row, 2].Value = bill.BookingReference;
            sheet.Cells[row, 3].Value = bill.PartnerName;
            sheet.Cells[row, 4].Value = bill.CompletedDate;
            sheet.Cells[row, 4].Style.Numberformat.Format = "dd/mm/yyyy";
            sheet.Cells[row, 5].Value = bill.FolioName;
            sheet.Cells[row, 6].Value = bill.Page;
            sheet.Cells[row, 7].Value = bill.TransactionCount;
            Money(sheet.Cells[row, 8], bill.RevenueTotal);
            row++;
        }

        if (report.Bills.Count == 0)
            sheet.Cells[row++, 2].Value = RevenueReportRules.MsgNoData;
        sheet.Cells[row, 2].Value = $"Tổng: {report.BillCount.ToString("#,0", CultureInfo.InvariantCulture)} bill";
        Money(sheet.Cells[row, 8], report.BillRevenueTotal);
        sheet.Cells[row, 1, row, titles.Length].Style.Font.Bold = true;
        Borders(sheet.Cells[top, 1, row, titles.Length]);
    }

    /// <summary>Ghi một số tiền; không có số thì ghi «-» căn phải (không ghi 0).</summary>
    private static void Money(ExcelRange cell, decimal? value)
    {
        if (value is { } amount)
        {
            cell.Value = amount;
            cell.Style.Numberformat.Format = MoneyFormat;
        }
        else
        {
            cell.Value = Missing;
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
        }
    }

    /// <summary>Kiểu dòng đầu bảng: đậm, giữa, nền xám.</summary>
    private static void HeaderStyle(ExcelRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
        range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(242, 242, 242));
    }

    /// <summary>Kẻ viền mảnh mọi ô của vùng bảng.</summary>
    private static void Borders(ExcelRange range)
    {
        range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
        range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
        range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
        range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
    }
}
