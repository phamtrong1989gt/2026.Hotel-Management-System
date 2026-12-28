using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ BÁO CÁO DOANH THU (MOD-15 · F-15-01 / 02 / 03 / 04 / 08 / 13 — module #46, A-124). Module KHÔNG sở hữu bảng: mọi hàm chỉ ĐỌC qua repository có phạm vi khách sạn (H1) và khung nhìn có sẵn;
/// chỉ <see cref="Export"/> / <see cref="Print"/> ghi MỘT dòng <c>adm.Log</c> (R-15-01-39). Công thức ở <see cref="RevenueReportMath"/>; hằng số, thông điệp ở <see cref="RevenueReportRules"/>.
/// </summary>
public interface IRevenueReportService : IService<Transaction>
{
    /// <summary>Ngữ cảnh: D, mặc định ngày, trần, ô lọc theo khách sạn (R-15-01-8, 9, 12; R-15-02-9; R-15-04-12; R-15-08-6; R-15-13-13).</summary>
    Task<APIResponse<RevenueReportContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Ô lọc Đối tác của M9 (R-15-13-8, 13), phân trang.</summary>
    Task<APIResponse<List<RevenueReportOptionDTO>>> GetPartners(RevenueReportPartnerQuery query, CancellationToken ct = default);

    /// <summary>Ngày đã đóng của ô Ngày kinh doanh M7, mới nhất trước (R-15-08-6), phân trang.</summary>
    Task<APIResponse<List<RevenueReportClosedDayDTO>>> GetClosedDays(RevenueReportPagedQuery query, CancellationToken ct = default);

    /// <summary>F-15-01 Công suất phòng (M1).</summary>
    Task<APIResponse<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>> GetOccupancy(RevenueReportOccupancyQuery query, CancellationToken ct = default);

    /// <summary>F-15-01 hộp chi tiết Phòng bán (M2).</summary>
    Task<APIResponse<List<RevenueReportOccupancyDetailRowDTO>>> GetOccupancyDetail(RevenueReportOccupancyDetailQuery query, CancellationToken ct = default);

    /// <summary>F-15-02 ADR (M3).</summary>
    Task<APIResponse<RevenueReportPageDTO<RevenueReportAdrRowDTO>>> GetAdr(RevenueReportRangeQuery query, CancellationToken ct = default);

    /// <summary>F-15-03 RevPAR (M4).</summary>
    Task<APIResponse<RevenueReportPageDTO<RevenueReportRevparRowDTO>>> GetRevpar(RevenueReportRangeQuery query, CancellationToken ct = default);

    /// <summary>F-15-04 Doanh thu theo nhóm dịch vụ (M5).</summary>
    Task<APIResponse<RevenueReportPageDTO<RevenueReportServiceRowDTO>>> GetServiceRevenue(RevenueReportServiceQuery query, CancellationToken ct = default);

    /// <summary>F-15-04 hộp chi tiết giao dịch của một dòng (M6).</summary>
    Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetServiceRevenueDetail(RevenueReportServiceDetailQuery query, CancellationToken ct = default);

    /// <summary>F-15-08 Báo cáo Night Audit của một ngày đã đóng (M7).</summary>
    Task<APIResponse<RevenueReportNightAuditDTO>> GetNightAudit(RevenueReportNightAuditQuery query, CancellationToken ct = default);

    /// <summary>F-15-08 bảng giao dịch của ngày (M7), cùng ReadMark của lần Xem.</summary>
    Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetNightAuditTransactions(RevenueReportNightAuditTransactionQuery query, CancellationToken ct = default);

    /// <summary>F-15-13 Doanh thu và số đêm theo nhóm nguồn khách / đối tác (M9).</summary>
    Task<APIResponse<RevenueReportPageDTO<RevenueReportSourceRowDTO>>> GetRevenueBySource(RevenueReportSourceQuery query, CancellationToken ct = default);

    /// <summary>Xuất Excel (LF-M15-02): chạy lại, trần 50.000, ghi nhật ký TRƯỚC rồi dựng tệp.</summary>
    Task<APIResponse<ExportFileDto>> Export(RevenueReportOutputCommand command, CancellationToken ct = default);

    /// <summary>In (LF-M15-02): chạy lại, trần 2.000, ghi nhật ký TRƯỚC rồi trả đầu báo cáo + mọi dòng.</summary>
    Task<APIResponse<RevenueReportPrintDTO>> Print(RevenueReportOutputCommand command, CancellationToken ct = default);

    /// <summary>F-15-11 Đối chiếu doanh thu và hoá đơn: bảng đối chiếu theo nhóm thuế suất + một trang bill chưa có hoá đơn (quyền Reconciliation).</summary>
    Task<APIResponse<RevenueReportReconciliationDTO>> GetReconciliation(RevenueReportReconciliationQuery query, CancellationToken ct = default);

    /// <summary>F-15-11 Xuất Excel hai trang tính; ghi một dòng adm.Log TRƯỚC (quyền ReconciliationExport).</summary>
    Task<APIResponse<ExportFileDto>> ExportReconciliation(RevenueReportReconciliationExportCommand command, CancellationToken ct = default);

    /// <summary>F-15-11 bản in xem ở màn «Báo cáo»: đủ mọi bill, trần 2.000, ghi một dòng adm.Log TRƯỚC (quyền Reconciliation, do nguồn báo cáo khai).</summary>
    Task<APIResponse<RevenueReportReconciliationDTO>> PrintReconciliation(RevenueReportReconciliationExportCommand command, CancellationToken ct = default);
}
