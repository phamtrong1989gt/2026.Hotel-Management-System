using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Báo cáo doanh thu (F-15-01…04, F-15-08, F-15-13).</summary>
    public static ReportDocument Revenue(RevenueReportPrintDTO print, RevenueReportOutputCommand command, Func<string, IReadOnlyList<ReportField>> fields)
    {
        if (print.NightAudit is { } audit) return NightAudit(audit);

        ReportTable Table<TRow>(RevenueReportPageDTO<TRow>? page, string folder, List<string> notes) where TRow : class
        {
            if (page is null) throw NoData();
            if (page.HasSystemDay) notes.Add($"Gồm ngày hệ thống chưa đóng: số liệu của ngày {ReportValueText.Of(page.Header.SystemDate, "dd/MM/yyyy")} là Tạm tính.");
            if (page.HasReopenedDay) notes.Add("Số liệu tạm tính cho tới khi đóng lại ngày.");
            if (page.RoomDayNotConfigured) notes.Add("Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày.");
            if (page.MismatchCount > 0) notes.Add($"Có {page.MismatchCount} nhóm có Tổng cộng khác tổng ba khoản.");
            return ReportTableBuilder.Build(page.Rows, fields($"RevenueReport/{folder}"), page.Total);
        }

        var footnotes = new List<string>();
        var table = command.Report switch
        {
            ERevenueReportKind.Occupancy => Table(print.Occupancy, command.ViewMode == 1 ? "OccupancyByType" : "Occupancy", footnotes),
            ERevenueReportKind.Adr => Table(print.Adr, "Adr", footnotes),
            ERevenueReportKind.Revpar => Table(print.Revpar, "Revpar", footnotes),
            ERevenueReportKind.ServiceRevenue => Table(print.ServiceRevenue, "ServiceRevenue", footnotes),
            ERevenueReportKind.RevenueBySource => Table(print.RevenueBySource, "RevenueBySource", footnotes),
            _ => throw NoData(),
        };
        if (command.Report == ERevenueReportKind.Occupancy && command.ViewMode == 1)
            footnotes.Add("Phòng-đơn đã đổi sang loại phòng khác được tính theo loại phòng hiện tại của phòng-đơn.");

        var header = print.Header;
        return Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId, [table], footnotes);
    }

    /// <summary>Night Audit: tám khối của bản in, KHÔNG bảng giao dịch (R-15-08-31).</summary>
    private static ReportDocument NightAudit(RevenueReportNightAuditDTO data)
    {
        static string Text(object? value) => ReportValueText.Of(value);

        var tables = new List<ReportTable>
        {
            Pairs("Đầu báo cáo",
                ("Ngày kinh doanh", ReportValueText.Of(data.Date, "dd/MM/yyyy")),
                ("Trạng thái ngày", data.Reopened ? "Đã mở lại, chưa đóng lại" : "Đã đóng"),
                ("Người đóng ngày", data.UserObject?.DisplayName ?? data.UserId.ToString()),
                ("Thời điểm đóng", ReportValueText.Of(data.ClosedAt, "dd/MM/yyyy HH:mm")),
                ("Ghi chú đóng ngày", data.Note ?? string.Empty),
                ("Số lần mở lại", Text(data.ReopenCount))),
            Pairs("Tóm tắt công suất",
                [("Phòng khả dụng", Text(data.Available)), ("Phòng bán", Text(data.Sold)), ("Công suất (%)", Text(data.OccupancyPercent)),
                ("Doanh thu phòng", Text(data.RoomRevenue)),
                .. data.NonLodgingRevenue == 0 ? Array.Empty<(string, string)>() : [("Doanh thu không lưu trú", Text(data.NonLodgingRevenue))],
                ("ADR", Text(data.Adr)), ("RevPAR", Text(data.Revpar)),
                ("Phòng đến", Text(data.Arrivals)), ("Phòng đi", Text(data.Departures))]),
            ReportTableBuilder.Build(data.ServiceTypes,
                [new("Loại dịch vụ", "Label"), new("Tổng cộng", "Total"), new("Doanh thu thuần", "NetAmount"), new("Phí dịch vụ", "ServiceCharge"), new("Thuế", "Tax")],
                data.ServiceTotal, "Doanh thu theo loại dịch vụ"),
            ReportTableBuilder.Build(data.Payments,
                [new("Dịch vụ thanh toán", "Label"), new("Loại", "Kind"), new("Tiền mặt", "IsCash", "#bool(Có,Không)"), new("Số tiền ròng", "NetAmount")],
                title: "Thanh toán"),
            ReportTableBuilder.Build(data.Shifts.Select(shift => new
                {
                    Shift = shift.ShiftId is { } id ? $"#{id}" : "Không gắn ca", shift.CashIn, shift.CashOut, shift.NonCashIn, shift.NonCashOut, shift.NoRealCash, shift.TransactionCount,
                }),
                [new("Ca", "Shift"), new("Tiền mặt thu", "CashIn"), new("Tiền mặt chi", "CashOut"), new("Không tiền mặt thu", "NonCashIn"), new("Không tiền mặt chi", "NonCashOut"),
                    new("Sửa sổ không có tiền thật", "NoRealCash"), new("Số giao dịch", "TransactionCount")],
                title: "Thanh toán theo ca"),
            Pairs("Công nợ và tiền cọc",
                ("Thu công nợ đối tác", Text(data.PartnerCollection)), ("Biến động công nợ trong ngày", Text(data.DebtChange)), ("Tiền cọc nhận trước", Text(data.Deposit))),
            Pairs("Kết quả kiểm khi đóng ngày",
                ("Số kiểm đã chạy", Text(data.CheckCount)), ("Số vướng ghi nhận lúc đóng", Text(data.WarningCount)),
                ("Trong đó cảnh báo cao", Text(data.HighWarningCount)), ("Thời gian chạy kiểm (giây)", Text(data.CheckSeconds))),
        };
        if (data.Checks.Count > 0)
            tables.Add(ReportTableBuilder.Build(data.Checks,
                [new("Nội dung kiểm", "CheckName"), new("Mức", "LevelLabel"), new("Số vướng", "IssueCount"), new("Số vướng theo người", "ByUser"), new("Lý do", "Reason")]));
        tables.Add(ReportTableBuilder.Build(data.Seal.Select(row => new
            {
                row.Label, row.Sealed, row.Reported, Matched = row.Matched is { } ok ? (ok ? "Khớp" : "Lệch") : string.Empty, row.Difference,
            }),
            [new("Chỉ tiêu", "Label"), new("Niêm phong", "Sealed"), new("Số trên báo cáo", "Reported"), new("Đối chiếu", "Matched"), new("Chênh lệch", "Difference")],
            title: "Niêm phong"));

        var notes = new List<string>
        {
            "Điều chỉnh sau đóng ngày được ghi vào ngày phát sinh điều chỉnh, xem ở báo cáo của ngày đó.",
            "Thu công nợ đối tác không nằm trong các dòng Thanh toán, theo ca và niêm phong.",
        };
        if (data.MismatchCount > 0) notes.Add($"Có {data.MismatchCount} nhóm có Tổng cộng khác tổng ba khoản.");
        if (data.Reopened) notes.Add("Số niêm phong là của lần đóng trước khi mở lại.");

        var header = data.Header;
        return Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId, tables, notes)
            with { Landscape = false, FontSize = 10 };
    }
}
