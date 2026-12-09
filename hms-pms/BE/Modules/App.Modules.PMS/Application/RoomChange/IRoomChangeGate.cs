namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// GATE-08 — cổng kiểm trước khi ĐỔI LOẠI PHÒNG hoặc NGỪNG SỬ DỤNG phòng (R-02-05-10, R-02-05-36; A-90 mục 4). Bên đăng ký thật là MOD-06 (#28: phòng đang Checkin ⇒ Chặn; phòng-đơn Booked giữ phòng ⇒ Cảnh báo gộp theo đơn) — từ 2026-12-09 là <see cref="ReservationRoomChangeGate"/> (R-06-03-18), đăng ký ở <c>PmsModule</c>.
/// Cổng được gọi ở: sửa phòng khi đổi loại / tắt Trạng thái, hàng loạt Đổi loại phòng, hàng loạt Ngừng sử dụng. Bản mặc định (<see cref="AllowAllRoomChangeGate"/>): «chưa có bên đăng ký ⇒ mọi phòng Hợp lệ, ghi log».
/// </summary>
public interface IRoomChangeGate
{
    /// <summary>
    /// Hàm làm gì: kiểm MỘT lần cho cả tập phòng. Tham số: <paramref name="roomIds"/> — các phòng sắp đổi; <paramref name="kind"/> — loại thay đổi; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng (Hợp lệ / Cảnh báo / Chặn + thông điệp). Tác dụng phụ: do bên đăng ký quyết định (đọc phòng-đơn của MOD-06); KHÔNG ghi. Ném ngoại lệ ⇒ dịch vụ coi MỌI phòng là Chặn (R-02-05-10).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần kiểm (cùng khách sạn của request).</param>
    /// <param name="kind">Loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng cho tập phòng.</returns>
    Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (THÊM ở #12 RoomBlock — A-91 mục 3; chỉ THÊM, không đổi <see cref="CheckAsync"/>): kiểm MỘT lần cho cả tập phòng sắp bị KHOÁ (K78 / K79 / khoá hàng loạt — R-02-06-13). Chặn: phòng đang Checkin mà khoá bắt đầu trước ngày trả; Cảnh báo: đơn Booked tương lai trùng khoảng ngày khoá, hoặc khoá bắt đầu từ ngày trả (kèm danh sách đơn).
    /// Tham số: <paramref name="roomIds"/> — các phòng; <paramref name="startDate"/> — ngày bắt đầu khoá (00:00); <paramref name="plannedEndDate"/> — ngày cuối dự kiến (trống khi OutOfService = không biết ngày cuối); <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng (Hợp lệ / Cảnh báo + đơn trùng / Chặn + thông điệp). Tác dụng phụ: KHÔNG ghi. Ném ngoại lệ hoặc trả <c>null</c> ⇒ dịch vụ coi MỌI phòng là Chặn «Không kiểm tra được phòng này; hãy thử lại» (R-02-06-14).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần kiểm (cùng khách sạn của request).</param>
    /// <param name="startDate">Ngày bắt đầu khoá.</param>
    /// <param name="plannedEndDate">Ngày cuối khoá dự kiến; trống = không có.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng cho tập phòng.</returns>
    Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default);
}
