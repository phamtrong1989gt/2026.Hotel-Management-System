using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Báo cáo khách (F-15-14…19).</summary>
    public static ReportDocument Guest(GuestReportPrintDTO print, int viewMode, Func<string, IReadOnlyList<ReportField>> fields)
    {
        ReportTable Table(IEnumerable<object> rows, string folder, object? total) => ReportTableBuilder.Build(rows, fields($"GuestReport/{folder}"), total);

        var header = print.Header;
        var tables = new List<ReportTable>();
        if (print.Guests is { } guests)
        {
            tables.Add(Table(guests.Rows, viewMode == 1 ? "GuestsByClass" : "GuestsByNationality", guests.Total));
            var summary = guests.Summary;
            tables.Add(Pairs("Tổng hợp",
                ("Khách trong nước", ReportValueText.Of(summary.Domestic)), ("Khách nước ngoài", ReportValueText.Of(summary.Foreign)),
                (GuestReportRules.LabelAnonymized, ReportValueText.Of(summary.Anonymized)), ("Tổng số khách", ReportValueText.Of(summary.TotalGuests)),
                ("Phòng-đơn lưu trú chưa gán khách", ReportValueText.Of(summary.StaysWithoutGuest))));
        }
        else if (print.CancelNoShow is { } cancel)
        {
            tables.Add(Table(cancel.Rows, "CancelNoShow", cancel.Total));
        }
        else if (print.StayLength is { } stay)
        {
            tables.Add(Table(stay.Rows, "StayLength", stay.Total));
        }
        else if (print.ServiceUsage is { } usage)
        {
            var rows = new List<GuestReportServiceUsageRowDTO>();
            foreach (var row in usage.Rows)
            {
                rows.Add(row);
                rows.AddRange(row.Items.Select(i => new GuestReportServiceUsageRowDTO { ServiceName = "  · " + i.ProductName, Quantity = i.Quantity, Price = i.Price, ItemTotal = i.Total }));
            }

            tables.Add(Table(rows, "ServiceUsage", usage.Total));
        }
        else if (print.Payments is { } payments)
        {
            // Excel gộp ba khối vào một trang tính; PDF tách ba bảng để mỗi bảng chỉ còn cột có số.
            var lines = GuestReportService.PaymentExportRows(payments).Where(line => !header.Notes.Contains(line.Label ?? string.Empty)).ToList();
            var columns = fields("GuestReport/GuestPayments").Where(field => field.Property != "Section").ToList();
            foreach (var block in lines.GroupBy(line => line.Section))
            {
                var items = block.ToList();
                var hasTotal = items.Count > 0 && ((block.Key == GuestReportService.PaymentMethodsSection && payments.MethodTotal is not null)
                    || (block.Key == GuestReportService.PaymentShiftsSection && payments.ShiftTotal is not null));
                // Cột «Label» của Excel gộp ba nghĩa; ở PDF mỗi bảng gọi đúng tên của nó (và không bị dồn thành năm dòng).
                var heading = block.Key == GuestReportService.PaymentMethodsSection ? "Hình thức" : block.Key == GuestReportService.PaymentShiftsSection ? "Ca" : "Mã đơn";
                var blockColumns = columns.Select(field => field.Property == "Label" ? field with { Title = heading } : field).ToList();
                tables.Add(ReportTableBuilder.Build(hasTotal ? items.SkipLast(1) : items, blockColumns, hasTotal ? items[^1] : null, block.Key));
            }
        }
        else if (print.Orders is { } orders)
        {
            tables.Add(Table(orders.Rows, "Orders", orders.Total));
        }
        else
        {
            throw NoData();
        }

        return Start(header.ReportName, header.HotelName, header.Address, header.CompanyReportTitle1, header.CompanyReportTitle2, header.FilterText, header.DataAt, header.UserObject, header.UserId, tables, header.Notes);
    }
}
