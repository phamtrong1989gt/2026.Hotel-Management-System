using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ Nộp két và chi tiền mặt trong ca (<see cref="ShiftCashMovement"/>; MOD-10 · F-10-08, module #27) — THEO KHÁCH SẠN (H1). Đọc ×4 (ngữ cảnh, hai bảng, một khoản) · ghi ×4 (K32 Ghi · K33 Huỷ · K34 Xác nhận · K35 Từ chối) trong TX-14.
/// ĐẾM MÙ (R-10-08-9, A-108): không hàm nào trả tổng nộp / chi hay tiền mặt kỳ vọng.
/// </summary>
public interface IShiftCashMovementService : IService<ShiftCashMovement>
{
    /// <summary>
    /// Hàm làm gì: ngữ cảnh trang (ca chưa đóng của chính người dùng + số khoản Chi Chờ xác nhận của khách sạn). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: <see cref="ShiftCashMovementContextDTO"/> (không số tiền). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh trang.</returns>
    Task<APIResponse<ShiftCashMovementContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một trang bảng «Khoản của ca» — khoản của ca chưa đóng của CHÍNH người dùng (R-10-08-24 / 26 / 27). Tham số: <paramref name="command"/> — lọc + trang; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách khoản (chưa có ca ⇒ rỗng). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Lọc + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang khoản.</returns>
    Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPagedAsync(ShiftCashMovementSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một trang bảng «Chi chờ xác nhận» — khoản Chi chưa huỷ, Chờ xác nhận, của mọi ca chưa đóng trong khách sạn, cũ nhất trước (R-10-08-25 / 26). Tham số: <paramref name="command"/> — trang; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách khoản (<c>IsMine</c> đánh dấu khoản của chính người xem). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang khoản chờ.</returns>
    Task<APIResponse<List<ShiftCashMovementItemDTO>>> SearchPendingAsync(ShiftCashMovementPendingSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một khoản (M5). Tham số: <paramref name="id"/> — mã khoản; <paramref name="ct"/> — token huỷ.
    /// Trả về: khoản; không còn ⇒ «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403 (vi phạm ghi vào ngữ cảnh khách sạn). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="id">Mã khoản.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoản.</returns>
    Task<APIResponse<ShiftCashMovementItemDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K32 Ghi khoản (R-10-08-2…11). Tham số: <paramref name="model"/> — loại, số tiền, lý do, người nhận, RequestId; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả (OK · ERR-DUP · ERR-STATE · mã từ chối). Tác dụng phụ: TX-14; INSERT khoản + nhật ký + CommandRequest trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh ghi khoản.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ShiftCashMovementSaveResultDTO>> Add(AddShiftCashMovementCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K33 Huỷ khoản (R-10-08-12…14). Tham số: <paramref name="model"/> — mã khoản, lý do huỷ, RequestId; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả. Tác dụng phụ: TX-14; UPDATE IsVoided / VoidReason / UpdatedDate / UpdatedUser + nhật ký + CommandRequest (không xoá dòng).
    /// </summary>
    /// <param name="model">Lệnh huỷ khoản.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ShiftCashMovementSaveResultDTO>> Void(VoidShiftCashMovementCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K34 Xác nhận khoản Chi (R-10-08-15…17). Tham số: <paramref name="model"/> — mã khoản, ghi chú, RequestId; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả. Tác dụng phụ: TX-14; UPDATE ApprovalStatus 1 / DecidedByUserId / DecidedAt / DecisionNote + nhật ký + CommandRequest.
    /// </summary>
    /// <param name="model">Lệnh quyết định.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ShiftCashMovementSaveResultDTO>> Confirm(DecideShiftCashMovementCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K35 Từ chối khoản Chi (R-10-08-15…18). Tham số: <paramref name="model"/> — mã khoản, ghi chú, RequestId; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả. Tác dụng phụ: như Xác nhận với ApprovalStatus 2 (trạng thái cuối) — khoản thôi tính vào tiền kỳ vọng.
    /// </summary>
    /// <param name="model">Lệnh quyết định.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<ShiftCashMovementSaveResultDTO>> Reject(DecideShiftCashMovementCommand model, CancellationToken ct = default);
}
