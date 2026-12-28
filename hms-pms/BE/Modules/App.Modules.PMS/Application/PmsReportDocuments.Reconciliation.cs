using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Cột bảng đối chiếu. Màn có hai tầng tiêu đề; bản in một tầng nên ghép tên nhóm vào tên cột.</summary>
    private static readonly IReadOnlyList<ReportField> ReconciliationFields =
    [
        new("Nhóm thuế suất", "Label"),
        new("Ghi sổ: trước thuế", "LedgerBeforeTax"), new("Ghi sổ: thuế", "LedgerTax"), new("Ghi sổ: tổng cộng", "LedgerTotal"),
        new("Hoá đơn: trước thuế", "InvoiceBeforeTax"), new("Hoá đơn: thuế", "InvoiceTax"), new("Hoá đơn: tổng cộng", "InvoiceTotal"),
        new("Chênh lệch: trước thuế", "DiffBeforeTax"), new("Chênh lệch: thuế", "DiffTax"), new("Chênh lệch: tổng cộng", "DiffTotal"),
    ];

    /// <summary>Cột bảng bill, cùng thứ tự trang tính «Bill chưa có hoá đơn» của tệp Excel.</summary>
    private static readonly IReadOnlyList<ReportField> UnbilledFields =
    [
        new("STT", "Number"), new("Mã đặt phòng", "BookingReference"), new("Đối tác", "PartnerName"), new("Ngày hoàn tất đơn", "CompletedDate"),
        new("Folio", "FolioName"), new("Trang", "Page"), new("Số giao dịch hiệu lực", "TransactionCount"), new("Tổng Revenue", "RevenueTotal"),
    ];

    /// <summary>
    /// Đối chiếu doanh thu và hoá đơn (F-15-11): bảng năm nhóm thuế suất và bảng bill chưa có hoá đơn. Khách sạn chưa có hoá đơn đã phát hành ⇒ các cột hoá đơn và chênh lệch trống nên không in, thay bằng ghi chú.
    /// </summary>
    /// <param name="report">Kết quả ĐỦ dòng (đường xem bản in).</param>
    /// <returns>Chứng từ.</returns>
    public static ReportDocument Reconciliation(RevenueReportReconciliationDTO report)
    {
        var notes = new List<string>();
        if (!report.HasInvoices) notes.Add($"{RevenueReportRules.MsgNoInvoiceNote}.");
        var mismatched = report.Rows.Where(row => row.Mismatch != 0m).ToList();
        if (mismatched.Count > 0)
            notes.Add($"Tổng cộng khác trước thuế cộng thuế ở {mismatched.Count} nhóm: {string.Join("; ", mismatched.Select(row => $"{row.Label} lệch {ReportValueText.Of(row.Mismatch)} đồng"))}.");

        var bills = report.Bills.Select((bill, index) => new
        {
            Number = index + 1, bill.BookingReference, bill.PartnerName, bill.CompletedDate, bill.FolioName, bill.Page, bill.TransactionCount, bill.RevenueTotal,
        });
        var billTotal = new { BookingReference = $"Tổng: {ReportValueText.Of(report.BillCount)} bill", RevenueTotal = report.BillRevenueTotal };

        var header = report.Header;
        return Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId,
            [
                Widen(ReportTableBuilder.Build(report.Rows, ReconciliationFields, report.Total, "Đối chiếu theo nhóm thuế suất"), "Nhóm thuế suất", 8),
                Widen(ReportTableBuilder.Build(bills, UnbilledFields, billTotal, "Bill chưa có hoá đơn"), "Số giao dịch hiệu lực", 8),
            ], notes);
    }
}
