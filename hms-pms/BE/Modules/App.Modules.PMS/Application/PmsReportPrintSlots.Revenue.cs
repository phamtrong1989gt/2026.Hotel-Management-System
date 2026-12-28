using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>Hình sửa được của báo cáo doanh thu. Night Audit không mở: 7–9 khối vượt trần 4 bảng của bố cục riêng.</summary>
public static partial class PmsReportPrintSlots
{
    /// <summary>Báo cáo ADR (thí điểm A-220): vị trí in + dữ liệu mẫu để so hình với chứng từ thật.</summary>
    public static PmsReportLayout AdrLayout { get; } = Layout("doanh-thu-adr", "Giá phòng bình quân (ADR)", SampleAdr);

    private static readonly PmsReportLayout OccupancyByDayLayout = Layout("cong-suat-phong-theo-ngay", "Công suất phòng — theo ngày", () => SampleOccupancy(0));
    private static readonly PmsReportLayout OccupancyByTypeLayout = Layout("cong-suat-phong-theo-loai-phong", "Công suất phòng — theo loại phòng", () => SampleOccupancy(1));
    private static readonly PmsReportLayout RevparLayout = Layout("doanh-thu-revpar", "Doanh thu trên phòng khả dụng (RevPAR)", SampleRevpar);
    private static readonly PmsReportLayout ServiceRevenueLayout = Layout("doanh-thu-theo-nhom-dich-vu", "Doanh thu theo nhóm dịch vụ", SampleServiceRevenue);
    private static readonly PmsReportLayout RevenueBySourceLayout = Layout("doanh-thu-theo-nguon-khach", "Doanh thu theo nguồn khách", SampleRevenueBySource);
    private static readonly PmsReportLayout ReconciliationLayout = Layout("doi-chieu-doanh-thu-hoa-don", RevenueReportRules.ReconciliationName, SampleReconciliation);

    private static readonly PmsReportLayouts AdrViews = PmsReportLayouts.One(AdrLayout);
    private static readonly PmsReportLayouts OccupancyViews = new([OccupancyByDayLayout, OccupancyByTypeLayout], values => values.Number("viewMode") == 1 ? OccupancyByTypeLayout : OccupancyByDayLayout);
    private static readonly PmsReportLayouts RevparViews = PmsReportLayouts.One(RevparLayout);
    private static readonly PmsReportLayouts ServiceRevenueViews = PmsReportLayouts.One(ServiceRevenueLayout);
    private static readonly PmsReportLayouts RevenueBySourceViews = PmsReportLayouts.One(RevenueBySourceLayout);

    /// <summary>Hình sửa được của «Đối chiếu doanh thu và hoá đơn» (F-15-11 — không nằm trong <see cref="ERevenueReportKind"/> vì có quyền riêng).</summary>
    internal static PmsReportLayouts ReconciliationViews { get; } = PmsReportLayouts.One(ReconciliationLayout);

    /// <summary>Mọi hình sửa được của nhóm báo cáo doanh thu.</summary>
    internal static IReadOnlyList<PmsReportLayout> RevenueLayouts => [AdrLayout, OccupancyByDayLayout, OccupancyByTypeLayout, RevparLayout, ServiceRevenueLayout, RevenueBySourceLayout, ReconciliationLayout];

    /// <summary>Các hình sửa được của một báo cáo doanh thu; <c>null</c> = báo cáo luôn xem bằng mẫu gốc (Night Audit).</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Các hình hoặc <c>null</c>.</returns>
    public static PmsReportLayouts? LayoutsOf(ERevenueReportKind kind) => kind switch
    {
        ERevenueReportKind.Adr => AdrViews,
        ERevenueReportKind.Occupancy => OccupancyViews,
        ERevenueReportKind.Revpar => RevparViews,
        ERevenueReportKind.ServiceRevenue => ServiceRevenueViews,
        ERevenueReportKind.RevenueBySource => RevenueBySourceViews,
        _ => null,
    };

    /// <summary>Công suất phòng MẪU: <paramref name="viewMode"/> 0 = theo ngày, 1 = theo loại phòng (bộ cột khác nhau, thêm một ghi chú).</summary>
    /// <param name="viewMode">Cách xem.</param>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleOccupancy(int viewMode)
        => SampleRevenue(ERevenueReportKind.Occupancy, viewMode, (print, header) => print.Occupancy = RevenueSamplePage<RevenueReportOccupancyRowDTO>(header));

    /// <summary>RevPAR MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleRevpar()
        => SampleRevenue(ERevenueReportKind.Revpar, 0, (print, header) => print.Revpar = RevenueSamplePage<RevenueReportRevparRowDTO>(header));

    /// <summary>Doanh thu theo nhóm dịch vụ MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleServiceRevenue()
        => SampleRevenue(ERevenueReportKind.ServiceRevenue, 0, (print, header) => print.ServiceRevenue = RevenueSamplePage<RevenueReportServiceRowDTO>(header));

    /// <summary>Doanh thu theo nguồn khách MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleRevenueBySource()
        => SampleRevenue(ERevenueReportKind.RevenueBySource, 0, (print, header) => print.RevenueBySource = RevenueSamplePage<RevenueReportSourceRowDTO>(header));

    /// <summary>Đối chiếu doanh thu và hoá đơn MẪU: đủ cột hoá đơn và đủ HAI ghi chú có thể có (báo cáo thật không có cả cột hoá đơn lẫn ghi chú «chưa có hoá đơn» cùng lúc).</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleReconciliation()
    {
        var rows = PmsReportSampleData.Rows<RevenueReportReconciliationRowDTO>(RevenueReportRules.ReconciliationGroups.Count);
        for (var i = 0; i < rows.Count; i++) (rows[i].Label, rows[i].Mismatch) = (RevenueReportRules.ReconciliationGroups[i], i == 0 ? 1m : 0m);
        var bills = PmsReportSampleData.Rows<RevenueReportUnbilledRowDTO>();
        return PmsReportDocuments.Reconciliation(new RevenueReportReconciliationDTO
        {
            Header = SampleRevenueHeader(RevenueReportRules.ReconciliationName), Rows = rows, Total = PmsReportSampleData.Total<RevenueReportReconciliationRowDTO>(), HasInvoices = false,
            Bills = bills, BillCount = bills.Count, BillRevenueTotal = bills.Sum(x => x.RevenueTotal),
        });
    }

    private static RevenueReportHeaderDTO SampleRevenueHeader(string reportName) => new()
    {
        HotelName = "Khách sạn mẫu", Address = "1 Đường Mẫu, Quận 1", ReportName = reportName, FilterText = PmsReportSampleData.Period,
        DataAt = PmsReportSampleData.DataAt, SystemDate = PmsReportSampleData.SystemDate, UserId = 1, UserObject = new MinApplicationUserDTO { DisplayName = PmsReportSampleData.UserName },
    };

    private static ReportDocument SampleRevenue(ERevenueReportKind kind, int viewMode, Action<RevenueReportPrintDTO, RevenueReportHeaderDTO> attach)
    {
        var header = SampleRevenueHeader(RevenueReportRules.ReportName(kind));
        var print = new RevenueReportPrintDTO { Header = header };
        attach(print, header);
        return PmsReportDocuments.Revenue(print, new RevenueReportOutputCommand { Report = kind, ViewMode = viewMode }, PmsReportSampleData.Fields);
    }

    /// <summary>Một bảng doanh thu mẫu: ba dòng + dòng Tổng, và đủ MỌI ghi chú có thể có (bố cục riêng chỉ chừa đúng số dòng ghi chú của mẫu, thiếu thì cảnh báo thật mất lặng lẽ).</summary>
    private static RevenueReportPageDTO<TRow> RevenueSamplePage<TRow>(RevenueReportHeaderDTO header) where TRow : class, new() => new()
    {
        Header = header,
        Rows = PmsReportSampleData.Rows<TRow>(),
        Total = PmsReportSampleData.Total<TRow>(),
        TotalRows = 3,
        HasSystemDay = true,
        HasReopenedDay = true,
        RoomDayNotConfigured = true,
        MismatchCount = 1,
    };
}
