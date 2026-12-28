using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.ReportCenter.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportSources
{
    /// <summary>Báo cáo doanh thu (F-15-01…04, F-15-08, F-15-13).</summary>
    public static PmsReportSource Revenue(IServiceProvider provider, ERevenueReportKind kind)
    {
        var service = provider.GetRequiredService<IRevenueReportService>();
        var contexts = provider.GetRequiredService<PmsReportContexts>();
        var printer = provider.GetRequiredService<IPmsReportPrinter>();
        var header = provider.GetRequiredService<IPmsReportHeader>();
        var (code, name) = kind switch
        {
            ERevenueReportKind.Occupancy => ("pms.revenue.occupancy", "Công suất phòng"),
            ERevenueReportKind.Adr => ("pms.revenue.adr", "Giá phòng bình quân (ADR)"),
            ERevenueReportKind.Revpar => ("pms.revenue.revpar", "Doanh thu trên phòng khả dụng (RevPAR)"),
            ERevenueReportKind.ServiceRevenue => ("pms.revenue.service", "Doanh thu theo nhóm dịch vụ"),
            ERevenueReportKind.NightAudit => ("pms.revenue.night-audit", "Báo cáo Night Audit"),
            ERevenueReportKind.RevenueBySource => ("pms.revenue.source", "Doanh thu theo nguồn khách"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        return new PmsReportSource(code, name, "RevenueReport", header,
            async ct => RevenueParameters(kind, await contexts.RevenueAsync(ct)),
            (values, ct) =>
            {
                var command = RevenueCommand(kind, values);
                return DocumentAsync(service.Print(command, ct), data => PmsReportDocuments.Revenue(data, command, printer.Fields));
            },
            layouts: PmsReportPrintSlots.LayoutsOf(kind));   // sửa mẫu (A-220…): mọi báo cáo trừ Night Audit (7–9 khối vượt 4 bảng của bố cục riêng) — null = luôn xem bằng mẫu gốc
    }

    /// <summary>Đối chiếu doanh thu và hoá đơn (F-15-11): màn nguồn có HAI quyền riêng vì mang số liệu hoá đơn — không mở bằng quyền In chung của Báo cáo doanh thu.</summary>
    public static PmsReportSource Reconciliation(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<IRevenueReportService>();
        var contexts = provider.GetRequiredService<PmsReportContexts>();
        return new PmsReportSource("pms.revenue.reconciliation", RevenueReportRules.ReconciliationName, "RevenueReport", provider.GetRequiredService<IPmsReportHeader>(),
            async ct =>
            {
                var context = await contexts.RevenueAsync(ct);
                return [Range(context.MonthStart, context.SystemDate)];
            },
            (values, ct) =>
            {
                var (from, to) = values.Range("range");
                return DocumentAsync(service.PrintReconciliation(new RevenueReportReconciliationExportCommand { FromDate = from, ToDate = to }, ct), PmsReportDocuments.Reconciliation);
            },
            layouts: PmsReportPrintSlots.ReconciliationViews, viewAction: "Reconciliation", exportAction: "ReconciliationExport");
    }

    private static IReadOnlyList<ReportParameter> RevenueParameters(ERevenueReportKind kind, RevenueReportContextDTO context)
    {
        var month = Range(context.MonthStart, context.SystemDate);
        return kind switch
        {
            ERevenueReportKind.Occupancy =>
            [
                Range(context.OccupancyFrom, context.SystemDate),
                Choice("viewMode", "Cách xem", "Theo ngày", "Theo loại phòng"),
                Many("roomTypeIds", "Loại phòng", context.RoomTypes.Select(x => (x.Id, x.Name))),
            ],
            ERevenueReportKind.Adr or ERevenueReportKind.Revpar => [month, Choice("viewMode", "Cách xem", "Theo ngày", "Theo tháng")],
            ERevenueReportKind.ServiceRevenue =>
            [
                month,
                Choice("viewMode", "Xem theo", "Theo loại dịch vụ", "Theo dịch vụ"),
                Many("serviceTypeIds", "Loại dịch vụ", context.ServiceTypes.Select(x => (x.Id, x.Name))),
                Choice("discountFilter", "Giảm giá toàn đơn", "Tất cả", "Chỉ khoản giảm toàn đơn", "Trừ khoản giảm toàn đơn"),
                Flag("groupByDate", "Chia theo ngày"),
            ],
            ERevenueReportKind.RevenueBySource =>
            [
                month,
                Choice("viewMode", "Xem theo", "Theo nhóm nguồn khách", "Theo đối tác"),
                Many("partnerGroupIds", "Nhóm nguồn khách", context.PartnerGroups.Select(x => (x.Id, x.Name))),
                Flag("includeUngrouped", "Chưa xếp nhóm"),
            ],
            ERevenueReportKind.NightAudit => [Date("date", "Ngày đã đóng", context.LatestClosedDay)],
            _ => [],
        };
    }

    private static RevenueReportOutputCommand RevenueCommand(ERevenueReportKind kind, PmsReportValues values)
    {
        var (from, to) = values.Range("range");
        return new RevenueReportOutputCommand
        {
            Report = kind,
            FromDate = from,
            ToDate = to,
            ViewMode = values.Number("viewMode"),
            RoomTypeIds = values.Ids("roomTypeIds"),
            ServiceTypeIds = values.Ids("serviceTypeIds"),
            DiscountFilter = values.Number("discountFilter"),
            GroupByDate = values.Flag("groupByDate"),
            PartnerGroupIds = values.Ids("partnerGroupIds"),
            IncludeUngrouped = values.Flag("includeUngrouped"),
            Date = values.Date("date"),
        };
    }
}
