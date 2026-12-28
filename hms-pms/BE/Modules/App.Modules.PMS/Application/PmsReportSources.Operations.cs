using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.ReportCenter.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportSources
{
    /// <summary>Báo cáo vận hành (F-15-05, 06, 07, 09, 12).</summary>
    public static PmsReportSource Operations(IServiceProvider provider, EOperationsReportKind kind)
    {
        var service = provider.GetRequiredService<IOperationsReportService>();
        var contexts = provider.GetRequiredService<PmsReportContexts>();
        var printer = provider.GetRequiredService<IPmsReportPrinter>();
        var header = provider.GetRequiredService<IPmsReportHeader>();
        var (code, name) = kind switch
        {
            EOperationsReportKind.GuestLedger => ("pms.operations.guest-ledger", "Guest Ledger"),
            EOperationsReportKind.CityLedger => ("pms.operations.city-ledger", "City Ledger"),
            EOperationsReportKind.Deposit => ("pms.operations.deposit", "Tiền cọc nhận trước"),
            EOperationsReportKind.ArrivalDeparture => ("pms.operations.arrival", "Khách đến và đi"),
            EOperationsReportKind.DailyFlash => ("pms.operations.daily-flash", "Báo cáo nhanh cuối ngày"),
            EOperationsReportKind.Stock => ("pms.operations.stock", "Tồn kho"),
            EOperationsReportKind.InternalControl => ("pms.operations.internal-control", "Kiểm soát nội bộ"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        return new PmsReportSource(code, name, "OperationsReport", header,
            async ct => OperationsParameters(kind, await contexts.OperationsAsync(ct)),
            (values, ct) =>
            {
                var command = OperationsCommand(kind, values);
                return DocumentAsync(service.Print(command, ct), data => PmsReportDocuments.Operations(data, command, printer.Fields));
            },
            async (parameter, ct) =>
            {
                if (parameter != "partnerId") return [];
                var partners = await service.GetPartners(new OperationsReportPartnerQuery { PageIndex = 1, PageSize = 100 }, ct);
                return [.. (partners.Data ?? []).Select(x => new ReportOption(x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), x.Name))];
            },
            layouts: PmsReportPrintSlots.LayoutsOf(kind));   // sửa mẫu (A-220…): mỗi cách xem đổi cột là một hình riêng
    }

    private static IReadOnlyList<ReportParameter> OperationsParameters(EOperationsReportKind kind, OperationsReportContextDTO context) => kind switch
    {
        EOperationsReportKind.GuestLedger => [Keyword(), Choice("balanceKind", "Loại số dư", "Tất cả khác 0", "Chỉ dư nợ", "Chỉ dư có")],
        EOperationsReportKind.Deposit => [Keyword()],
        EOperationsReportKind.CityLedger =>
        [
            Date("asOfDate", "Đến ngày", context.SystemDate),
            new ReportParameter("partnerId", "Đối tác", ReportParameterKind.Select) { DynamicOptions = true },
        ],
        EOperationsReportKind.ArrivalDeparture =>
        [
            Date("date", "Ngày", context.SystemDate),
            Choice("tab", "Loại danh sách", "Khách đến", "Khách đi"),
            Many("roomTypeIds", "Loại phòng", context.RoomTypes.Select(x => (x.Id, x.Name))),
            Keyword(),
            Flag("groupByReservation", "Gom theo đơn"),
        ],
        EOperationsReportKind.DailyFlash => [Date("date", "Ngày kinh doanh", context.FlashDate)],
        EOperationsReportKind.Stock =>
        [
            Range(context.MonthStart, context.SystemDate),
            Many("warehouseIds", "Kho", context.Warehouses.Select(x => (x.Id, x.Name))),
            Keyword(),
            Flag("onlyWarning", "Chỉ sản phẩm có cảnh báo"),
        ],
        EOperationsReportKind.InternalControl =>
        [
            Range(context.InternalControlFrom, context.SystemDate),
            Choice("viewMode", "Xem theo", "Theo người", "Theo tháng", "Theo người và tháng"),
        ],
        _ => [],
    };

    private static OperationsReportOutputCommand OperationsCommand(EOperationsReportKind kind, PmsReportValues values)
    {
        var (from, to) = values.Range("range");
        return new OperationsReportOutputCommand
        {
            Report = kind,
            Keyword = values.Text("keyword"),
            BalanceKind = values.Number("balanceKind"),
            AsOfDate = values.Date("asOfDate"),
            PartnerId = values.OptionalNumber("partnerId"),
            Date = values.Date("date"),
            Tab = values.Number("tab"),
            RoomTypeIds = values.Ids("roomTypeIds"),
            GroupByReservation = values.Flag("groupByReservation"),
            FromDate = from,
            ToDate = to,
            WarehouseIds = values.Ids("warehouseIds"),
            OnlyWarning = values.Flag("onlyWarning"),
            ViewMode = values.Number("viewMode"),
        };
    }
}
