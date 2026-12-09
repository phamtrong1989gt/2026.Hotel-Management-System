using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Khung lô của MOD-06 ĐỢT 4 (A-137): F-06-11 thao tác hàng loạt trên phòng-đơn của MỘT đơn, F-06-12 xếp phòng tự động (VW-19 + áp dụng qua khung lô), F-06-13 nhập danh sách khách từ tệp.
/// Mỗi dòng của lô là MỘT giao dịch riêng GỌI ĐÚNG lệnh đơn lẻ đợt 1–2 của <see cref="IReservationService"/> (không viết lại luật, không nhân bản kiểm tra) và ghi kết quả dòng CÙNG giao dịch.
/// THEO KHÁCH SẠN (H1): <c>HotelId</c> suy từ vai trò, không từ client.
/// </summary>
public interface IReservationBatchService
{
    /// <summary>Hàm làm gì: xem trước lô (không ghi, không giữ khoá, không giữ chỗ — R-06-11-22).</summary>
    /// <param name="command">Lệnh xem trước.</param>
    /// <param name="permissions">Quyền đã kiểm ở controller.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước.</returns>
    Task<APIResponse<ReservationBatchPreviewDTO>> Preview(ReservationBatchPreviewCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xác nhận và chạy lô (tạo <c>BatchOperation</c> lúc xác nhận; gửi lại cùng <c>RequestId</c> ⇒ trả bảng kết quả, chỉ chạy dòng chưa có kết quả).</summary>
    /// <param name="command">Lệnh chạy.</param>
    /// <param name="permissions">Quyền đã kiểm ở controller.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<ReservationBatchResultDTO>> Run(ReservationBatchRunCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Thử lại các dòng Lỗi của lô (R-06-11-32; lô nhập: mọi lô con của cùng lần nhập).</summary>
    /// <param name="command">Lệnh thử lại.</param>
    /// <param name="permissions">Quyền đã kiểm ở controller.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<ReservationBatchResultDTO>> Retry(ReservationBatchRetryCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Tiếp tục lô Dừng do ERR-DAY sau khi người dùng xác nhận ngày mới (R-06-11-29).</summary>
    /// <param name="command">Lệnh tiếp tục.</param>
    /// <param name="permissions">Quyền đã kiểm ở controller.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<ReservationBatchResultDTO>> Resume(ReservationBatchResumeCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách lô của MỘT đơn (tab nhật ký — R-06-11-39), phân trang ở máy chủ.</summary>
    /// <param name="command">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang lô.</returns>
    Task<APIResponse<List<ReservationBatchDTO>>> SearchBatches(ReservationBatchLogCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: bảng kết quả từng dòng của MỘT lô (lô nhập: gộp mọi lô con của cùng lần nhập).</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<ReservationBatchResultDTO>> GetBatch(int batchId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: VW-19 gợi ý xếp phòng cho phòng-đơn Booked chưa có phòng của đơn (F-06-12) — chỉ đọc, xác định, không giữ chỗ.</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Gợi ý.</returns>
    Task<APIResponse<ReservationRoomSuggestionDTO>> SuggestRooms(int reservationId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tải lên tệp nhập khách (kiểm mẫu cả tệp) rồi trả trang xem trước đầu tiên (M06-F13-UPLOAD).</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="fileName">Tên tệp gốc (chỉ lấy đuôi).</param>
    /// <param name="content">Nội dung.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Xem trước.</returns>
    Task<APIResponse<ReservationGuestImportPreviewDTO>> UploadGuestImport(int reservationId, string? fileName, byte[] content, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước tệp nhập đã tải (không ghi — M06-F13-PREVIEW).</summary>
    /// <param name="command">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Xem trước.</returns>
    Task<APIResponse<ReservationGuestImportPreviewDTO>> PreviewGuestImport(ReservationGuestImportPreviewCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: áp dụng nhập khách bằng lô (M06-F13-APPLY; tự chia lô CF-10).</summary>
    /// <param name="command">Lệnh áp dụng.</param>
    /// <param name="permissions">Quyền đã kiểm ở controller.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả gộp.</returns>
    Task<APIResponse<ReservationBatchResultDTO>> ApplyGuestImport(ReservationGuestImportApplyCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default);
}
