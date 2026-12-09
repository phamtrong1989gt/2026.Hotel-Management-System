using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ màn của module NotificationLog (#45; M1–M8): xem nhật ký, chi tiết, gửi lại (K74), trạng thái quét + Chạy ngay, cảnh báo vận hành + đánh dấu đã xem. KHÔNG Thêm / Sửa / Xoá (R-14-04-4).</summary>
public interface INotificationLogService : IService<NotificationLog>
{
    /// <summary>M1 — danh sách (R-14-04-51, 52).</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang kết quả.</returns>
    Task<APIResponse<List<NotificationLogDTO>>> SearchPagedAsync(NotificationLogSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>M1 — chip trạng thái.</summary>
    /// <param name="command">Bộ lọc (trừ Status).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chip.</returns>
    Task<APIResponse<List<StatusCountDTO<ENotificationLogStatus>>>> Count(NotificationLogCountCommand command, CancellationToken ct = default);

    /// <summary>Danh mục ô lọc (mã lý do, loại cảnh báo).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh mục.</returns>
    Task<APIResponse<NotificationLogCatalogDTO>> Catalog(CancellationToken ct = default);

    /// <summary>M2 — chi tiết (R-14-04-53).</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<NotificationLogDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>M3 — Gửi lại (K74).</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<NotificationResendResultDTO>> Resend(NotificationResendCommand command, CancellationToken ct = default);

    /// <summary>M4 — Gửi lại tới địa chỉ khác (K74).</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<NotificationResendResultDTO>> ResendOther(NotificationResendOtherCommand command, CancellationToken ct = default);

    /// <summary>M5 — trạng thái quét.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trạng thái.</returns>
    Task<APIResponse<NotificationScheduleDTO>> GetSchedule(CancellationToken ct = default);

    /// <summary>M6 — Chạy ngay (R-14-05-24).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả quét.</returns>
    Task<APIResponse<NotificationRunNowResultDTO>> RunNow(CancellationToken ct = default);

    /// <summary>M7 — danh sách cảnh báo (R-14-06-18…20).</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang kết quả.</returns>
    Task<APIResponse<List<NotificationAlertDTO>>> SearchAlerts(NotificationAlertSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>M8 — một cảnh báo.</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Cảnh báo.</returns>
    Task<APIResponse<NotificationAlertDTO>> GetAlert(int id, CancellationToken ct = default);

    /// <summary>Huy hiệu + dải (R-14-06-24, 27).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tóm tắt.</returns>
    Task<APIResponse<NotificationAlertSummaryDTO>> AlertSummary(CancellationToken ct = default);

    /// <summary>Đánh dấu đã xem (R-14-06-25).</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tóm tắt sau khi đặt.</returns>
    Task<APIResponse<NotificationAlertSummaryDTO>> MarkSeen(CancellationToken ct = default);
}
