using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Báo cáo vận hành (công nợ, tiền cọc, khách đến và đi, báo cáo nhanh, tồn kho).</summary>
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
            _ => throw NoData(),
        };

        var header = print.Header;
        var document = Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId, tables, notes);
        return command.Report == EOperationsReportKind.DailyFlash ? document with { FontSize = 9 } : document;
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
