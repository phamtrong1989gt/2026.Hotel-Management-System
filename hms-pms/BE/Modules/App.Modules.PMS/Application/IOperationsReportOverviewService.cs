using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Lệnh đọc Gói B của Dashboard (F-15-10 M9): Khách đến và đi, Tình trạng phòng, bộ đếm «Cần chú ý» (R-15-10-33…42). Chỉ đọc, không nhật ký.</summary>
public interface IOperationsReportOverviewService
{
    /// <summary>
    /// Hàm làm gì: đọc TUẦN TỰ các nguồn Gói B của Ngày xem. Tham số: bộ lọc (ngày trống = D; không sau D), quyền từng nguồn (controller kiểm), token.
    /// Trả về: phản hồi; một nguồn lỗi ⇒ «Lỗi tính báo cáo…», không số nào. Tác dụng phụ: chỉ đọc; ghi log máy chủ khi lỗi.
    /// </summary>
    Task<APIResponse<OperationsReportOverviewDTO>> GetOverview(OperationsReportDayQuery query, OperationsReportOverviewRights rights, CancellationToken ct = default);

    /// <summary>Khối Khách đến / đi của một ngày — cùng vị từ với báo cáo (R-15-10-34). Dùng chung cho Dashboard và «Việc cần làm» (A-237).</summary>
    Task<OperationsReportArrivalSummaryDTO> GetMovementAsync(DateTime day, bool departures, CancellationToken ct = default);

    /// <summary>Số ĐƠN đến trong ngày hệ thống còn phòng chưa xếp (R-15-10-35).</summary>
    Task<int> CountUnassignedArrivalsAsync(DateTime systemDate, CancellationToken ct = default);

    /// <summary>Số phòng-đơn đang ở có ngày trả trước ngày hệ thống (R-15-10-36).</summary>
    Task<int> CountOverdueStaysAsync(DateTime systemDate, CancellationToken ct = default);
}
