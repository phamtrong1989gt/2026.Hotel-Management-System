using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Điểm nối HẸP CMD-01 chế độ THEO PHÒNG (<c>AllocationMode</c> = 1) do MOD-06 (Đặt phòng, #28) công bố cho MOD-05 (Sơ đồ phòng, #29 — F-05-04 K02; A-08, A-119 DEV CHỐT 3).
/// Cài ở tệp partial MỚI <c>ReservationService.CreateByRoom.cs</c>: TX-01 + kiểm khoá / trùng lịch từng phòng, rồi TÁI DÙNG luật tạo đơn K01 (không viết lại) và gán phòng ngay lúc tạo.
/// </summary>
public interface IReservationByRoomCreator
{
    /// <summary>
    /// Hàm làm gì: tạo MỘT đơn và cho mỗi phòng đã chọn MỘT phòng-đơn Booked có <c>RoomId</c> trong MỘT giao dịch (R-05-04-22, 23). Tham số: lệnh theo phòng; token huỷ.
    /// Trả về: kết quả như K01 (ReservationId, BookingReference, ReservationRoomIds theo mã phòng tăng dần) hoặc từ chối nguyên văn (ERR-ROOM, ERR-LIMIT, ERR-BUSY, ERR-DUP, lỗi nhập…).
    /// Tác dụng phụ: INSERT <c>Reservation</c>, <c>ReservationRoom</c>, <c>ReservationRoomPrice</c>, <c>adm.Log</c>, <c>CommandRequest</c>; phát EV-01 + EV-02.
    /// </summary>
    /// <param name="model">Lệnh theo phòng.</param>
    /// <param name="canSetManualPrice">Người gọi giữ quyền <c>Reservation/SetManualPrice</c> (controller đọc bằng <c>PermissionFilter.Holds</c> — decisions #106 mục 4); false mà lệnh có giá tay ⇒ <c>MANUAL_PRICE_FORBIDDEN</c>.</param>
    /// <param name="canPostDeposit">Người gọi giữ quyền <c>Reservation/Create</c> (đặt cọc là ghi tiền — R-05-04-38); false (mặc định, fail-closed) mà lệnh có tiền cọc ⇒ <c>DEPOSIT_FORBIDDEN</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tạo đơn.</returns>
    Task<APIResponse<ReservationSaveResultDTO>> CreateByRoomAsync(CreateReservationByRoomCommand model, bool canSetManualPrice, bool canPostDeposit = false, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tra kết quả ĐÃ LƯU của một <c>RequestId</c> (DC-08 phát lại). Nơi gọi có điều kiện chặn RIÊNG trước CMD-01 phải gọi hàm này trước các điều kiện đó, nếu không lần gửi lại
    /// sau khi đã tạo xong bị từ chối thay vì nhận ERR-DUP. Tham số: mã yêu cầu; token huỷ. Trả về: kết quả lần đầu (ERR-DUP / ERR-STATE) hoặc null khi chưa có / mã sai dạng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="requestId">Mã yêu cầu của lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả đã lưu hoặc null.</returns>
    Task<APIResponse<ReservationSaveResultDTO>?> ReplayByRoomAsync(string? requestId, CancellationToken ct = default);
}
