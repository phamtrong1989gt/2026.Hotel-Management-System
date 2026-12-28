using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Báo cáo vận hành (công nợ, tiền cọc, khách đến và đi, báo cáo nhanh, tồn kho, kiểm soát nội bộ).</summary>
    public static ReportDocument Operations(OperationsReportPrintDTO print, OperationsReportOutputCommand command, Func<string, IReadOnlyList<ReportField>> fields)
    {
        var notes = new List<string>();

        ReportTable Table<TRow>(OperationsReportPageDTO<TRow>? page, string folder) where TRow : class
        {
            if (page is null) throw NoData();
            notes.AddRange(page.Notes);
            return ReportTableBuilder.Build(page.Rows, fields($"OperationsReport/{folder}"), page.Total);
        }

        List<ReportTable> tables = command.Report switch
        {
            EOperationsReportKind.GuestLedger => [Table(print.GuestLedger, "GuestLedger")],
            EOperationsReportKind.Deposit => [Table(print.Deposits, "Deposit")],
            EOperationsReportKind.CityLedger => [Table(print.CityLedger, "CityLedger")],
            EOperationsReportKind.Stock => [Table(print.Stock, "Stock")],
            EOperationsReportKind.ArrivalDeparture when print.ArrivalDeparture is { } page => [command.GroupByReservation
                ? ReportTableBuilder.Build(page.Groups, fields("OperationsReport/ArrivalDepartureGroup"))
                : ReportTableBuilder.Build(page.Rows, fields("OperationsReport/ArrivalDeparture"))],
            EOperationsReportKind.DailyFlash when print.DailyFlash is { } flash => Flash(flash, fields("OperationsReport/DailyFlash")),
            EOperationsReportKind.InternalControl when print.InternalControl is { } control => InternalControl(control, fields("OperationsReport/InternalControl"), notes),
            _ => throw NoData(),
        };

        var header = print.Header;
        var document = Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId, tables, notes);
        return command.Report == EOperationsReportKind.DailyFlash ? document with { FontSize = 9 } : document;
    }

    /// <summary>Cột phần «Điều chỉnh kiểm kê»: tệp Excel của màn chỉ có một trang tính nên phần này không có <c>export.json</c>; nhãn như trên màn.</summary>
    private static readonly IReadOnlyList<ReportField> InternalStockFields =
    [
        new("Người lập phiếu", "Label"), new("Người duyệt", "ResolvedUserName"), new("Tuần từ", "WeekStart"),
        new("Số dòng giảm tồn", "DecreaseCount"), new("Giá trị giảm tồn", "DecreaseValue"), new("Số dòng tăng tồn", "IncreaseCount"), new("Giá trị tăng tồn", "IncreaseValue"),
    ];

    /// <summary>Kiểm soát nội bộ: hai bảng như hai phần của màn, mỗi bảng một dòng Tổng; ghi chú thêm nghĩa của dấu ở cột điều chỉnh (UI-15-12-11).</summary>
    private static List<ReportTable> InternalControl(OperationsReportInternalControlDTO control, IReadOnlyList<ReportField> fields, List<string> notes)
    {
        notes.AddRange(control.Notes);
        notes.Add("Cột điều chỉnh: số dương là giảm doanh thu, số âm là tăng doanh thu.");
        return
        [
            Widen(ReportTableBuilder.Build(control.Rows, fields, control.Total, "Đền bù và điều chỉnh"), "Tỷ lệ (%)", 7),
            ReportTableBuilder.Build(control.StockRows, InternalStockFields, control.StockTotal, "Điều chỉnh kiểm kê"),
        ];
    }

    /// <summary>Báo cáo nhanh in vừa MỘT trang khổ dọc (R-15-07-26): một bảng, tên khối là dòng đậm; cùng các dòng như tệp Excel.</summary>
    private static List<ReportTable> Flash(OperationsReportDailyFlashDTO flash, IReadOnlyList<ReportField> fields)
    {
        var rows = new List<ReportTableRow>();
        foreach (var block in OperationsReportService.FlashLines(flash).GroupBy(line => line.Block))
        {
            if (block.Key == "Cảnh báo")   // câu dài: nằm ở cột rộng, không lặp nhãn
            {
                rows.AddRange(block.Select(line => new ReportTableRow([$"Cảnh báo: {line.Value}", string.Empty])));
                continue;
            }

            rows.Add(new([block.Key, string.Empty], Bold: true));
            rows.AddRange(block.Select(line => new ReportTableRow([line.Label, line.Value])));
        }

        var titles = fields.Where(field => field.Property != "Block").Select(field => field.Title).ToList();
        return [new ReportTable([new ReportTableColumn(titles[0], 3), new ReportTableColumn(titles[1], 2)], rows)];
    }
}
