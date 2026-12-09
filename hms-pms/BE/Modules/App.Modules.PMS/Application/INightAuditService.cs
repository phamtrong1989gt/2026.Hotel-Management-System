using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ của controller <c>NightAudit</c> (MOD-11). Đợt 1: F-11-01 xem ngày hệ thống. Đợt 2 (A-114): F-11-02 Đóng ngày (GATE-05, TX-08), F-11-03 Mở lại ngày (GATE-06, TX-08), F-11-04 Nhật ký đóng ngày (chỉ đọc).
/// Đợt 3 (A-135): F-11-05 Sửa ngày hệ thống (GATE-06 FromDate = min(N, D), TX-18); Rà soát (F-11-06) ở <see cref="INightAuditScanService"/>. Khách sạn suy từ vai trò (H1; client không gửi <c>HotelId</c>).
/// </summary>
public interface INightAuditService : IService<TimeSystem>
{
    /// <summary>
    /// Hàm làm gì: dữ liệu hộp «Ngày hệ thống» của khách sạn đang làm việc. Tham số: <paramref name="ct"/> — token huỷ. Trả về: khách sạn, ngày hệ thống (trống nếu chưa có), ngày đồng hồ UTC+7, chênh lệch.
    /// Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu hiển thị.</returns>
    Task<APIResponse<NightAuditCurrentDateDTO>> GetCurrentDate(CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước Đóng ngày — chạy GATE-05 KHÔNG khoá, lưu bản tạm (R-11-02-6…9). Tham số: <paramref name="query"/> — lọc / trang đầu bảng Vướng; <paramref name="ct"/> — token huỷ. Trả về: màn Đóng ngày. Tác dụng phụ: ghi bộ nhớ đệm.</summary>
    /// <param name="query">Lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu màn Đóng ngày.</returns>
    Task<APIResponse<NightAuditClosePreviewDTO>> PreviewClose(NightAuditIssueQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một trang Vướng của lượt xem trước Đóng ngày (hết hạn ⇒ chạy lại, R-11-02-7). Tham số: <paramref name="query"/> — lượt / lọc / trang; <paramref name="ct"/> — token huỷ. Trả về: trang. Tác dụng phụ: đọc / ghi bộ nhớ đệm.</summary>
    /// <param name="query">Lượt / lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    Task<APIResponse<NightAuditIssuePageDTO>> CloseIssues(NightAuditIssueQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K23 Đóng ngày (TX-08; R-11-02-28…48). Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ. Trả về: kết quả lệnh. Tác dụng phụ: ghi <c>TimeSystem</c>, <c>NightAuditLog</c>, <c>NightAuditAvailability</c>, nhật ký lõi, <c>CommandRequest</c>; phát EV-10 (hoặc EV-23 khi lỗi).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    Task<APIResponse<NightAuditCommandResultDTO>> CloseDay(CloseDayCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước Mở lại ngày — GATE-06 KHÔNG khoá (R-11-03-4…8, 11…14). Tham số: <paramref name="query"/> — lọc / trang đầu; <paramref name="ct"/> — token huỷ. Trả về: màn Mở lại ngày. Tác dụng phụ: ghi bộ nhớ đệm.</summary>
    /// <param name="query">Lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu màn Mở lại ngày.</returns>
    Task<APIResponse<NightAuditReopenPreviewDTO>> PreviewReopen(NightAuditIssueQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một trang Vướng của lượt xem trước Mở lại ngày. Tham số: <paramref name="query"/> — lượt / lọc / trang; <paramref name="ct"/> — token huỷ. Trả về: trang. Tác dụng phụ: đọc / ghi bộ nhớ đệm.</summary>
    /// <param name="query">Lượt / lọc / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    Task<APIResponse<NightAuditIssuePageDTO>> ReopenIssues(NightAuditIssueQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K24 Mở lại ngày (TX-08; R-11-03-9, 20…31). Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ. Trả về: kết quả lệnh. Tác dụng phụ: ghi <c>TimeSystem</c>, <c>NightAuditLog</c>, nhật ký lõi, <c>CommandRequest</c>; phát EV-11.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    Task<APIResponse<NightAuditCommandResultDTO>> ReopenDay(ReopenDayCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước Sửa ngày hệ thống (F-11-05 M1; R-11-05-4…11, 17) — phần đầu + ba điều kiện của N + GATE-06 không khoá. Tham số: truy vấn (N, trang), token huỷ. Trả về: màn. Tác dụng phụ: lưu bản tạm.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Màn Sửa ngày hệ thống.</returns>
    Task<APIResponse<NightAuditSetDatePreviewDTO>> PreviewSetDate(NightAuditSetDateQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một trang Vướng của lượt xem trước Sửa ngày (hết hạn ⇒ chạy lại). Tham số: truy vấn, token huỷ. Trả về: trang. Tác dụng phụ: đọc / lưu bản tạm.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang Vướng.</returns>
    Task<APIResponse<NightAuditIssuePageDTO>> SetDateIssues(NightAuditSetDateQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lệnh Sửa ngày hệ thống K25 (TX-18; R-11-05-18…27). Tham số: lệnh, token huỷ. Trả về: kết quả theo RequestId. Tác dụng phụ: TimeSystem.Date = N, một dòng NightAuditLog SetDate, nhật ký lõi.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<NightAuditCommandResultDTO>> SetDate(SetDateCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách nhật ký đóng ngày (F-11-04 R-11-04-18…21). Tham số: <paramref name="command"/> — lọc / sắp / trang; <paramref name="ct"/> — token huỷ. Trả về: trang dòng nhật ký. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lọc / sắp / trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang nhật ký.</returns>
    Task<APIResponse<List<NightAuditLogDTO>>> SearchPagedAsync(NightAuditLogSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: số đếm chip Loại (cùng lọc ngày, bỏ lọc Loại). Tham số: <paramref name="command"/> — lọc; <paramref name="ct"/> — token huỷ. Trả về: số đếm. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    Task<APIResponse<NightAuditActionCountDTO>> CountByAction(NightAuditLogSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một dòng nhật ký (F-11-04 M2). Tham số: <paramref name="id"/> — Id dòng; <paramref name="ct"/> — token huỷ. Trả về: dòng + tóm tắt kiểm đã tách; khách sạn khác ⇒ 403 (H1). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Id dòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng nhật ký.</returns>
    Task<APIResponse<NightAuditLogDetailDTO>> GetById(int id, CancellationToken ct = default);
}
