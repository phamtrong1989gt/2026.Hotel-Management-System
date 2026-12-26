using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// VW-02 dạng loại phòng + kiểm trùng lịch INV-15 + khoá phòng hiệu lực (F-06-03 R-06-03-4/7/8/9/15) — hợp đồng trong tiến trình dùng bởi Tạo đơn, Xếp phòng, Phòng trống; MOD-05 / MOD-15 đọc về sau. Chỉ đọc, luôn trong khách sạn của request.
/// Khoảng chiếm [CheckInTime, CheckOutTime) tính theo PHÚT cộng đệm CF-17; chỉ phòng-đơn Booked / Checkin giữ phòng. Tồn (HeldRooms) CHỈ đếm phòng-đơn THUÊ NGÀY — thuê giờ không chiếm Tồn
/// (ĐỔI 2026-12-04 theo dev, decisions #95.1); kiểm trùng phòng thật (<see cref="FindConflictAsync"/>) vẫn tính MỌI kiểu thuê.
/// ĐỔI 2026-12-04 theo dev (decisions #102 mục 2, 3): phòng-đơn ĐANG Ở thuê ngày có ngày trả dự kiến ≤ ngày hệ thống (ở quá hạn) VẪN giữ đêm NGÀY HỆ THỐNG (chỉ đêm đó) tới khi Check-out / gia hạn;
/// phép tính = cộng dồn theo mốc (<see cref="ReservationStockMath"/>) — y hệt cách đếm lồng cũ.
/// ĐỔI 2026-12-04 theo dev (decisions #107 mục 1, 4): «quá hạn» ⇔ giờ trả dự kiến &lt; GIỜ NGHIỆP VỤ HIỆN TẠI (<see cref="BusinessNow"/>) — áp ĐỒNG NHẤT cho Tồn theo đêm, Tồn theo khoảng
/// và phòng thật INV-15; khách THUÊ GIỜ ở quá giờ giữ PHÒNG THẬT tới hết ngày hệ thống (Tồn vẫn không tính thuê giờ — #95.1).
/// </summary>
public interface IReservationAvailability
{
    /// <summary>
    /// Hàm làm gì: GIỜ NGHIỆP VỤ HIỆN TẠI của <paramref name="systemDate"/> (decisions #107 mục 1, lessons #34) = <see cref="ReservationActualTimeRules.BusinessNow"/>(đồng hồ, ngày hệ thống):
    /// ngày hệ thống + giờ đồng hồ (ngày đồng hồ đã QUA ngày hệ thống ⇒ cuối ngày hệ thống). Nguồn DUY NHẤT của «bây giờ» cho luật quá hạn — nơi gọi trong Reservation dùng hàm này
    /// thay vì tự đọc đồng hồ (test điều khiển được giờ qua đồng hồ tiêm vào <see cref="ReservationAvailability"/>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="systemDate">Ngày hệ thống (đã đọc / đã khoá ở nơi gọi).</param>
    /// <returns>Giờ nghiệp vụ hiện tại.</returns>
    DateTime BusinessNow(DateTime systemDate);

    /// <summary>Hàm làm gì: Tồn theo loại phòng cho [from, to) (một loại — KỂ CẢ loại đã Ngừng, cho đơn cũ (A-146) — hoặc mọi loại đang Sử dụng). Tồn của khoảng = nhỏ nhất theo đêm (có thể ÂM). Tác dụng phụ: không ghi.</summary>
    /// <param name="roomTypeId">Loại phòng hoặc null = tất cả.</param>
    /// <param name="from">Ngày nhận.</param>
    /// <param name="to">Ngày trả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn từng loại phòng (kèm <see cref="ReservationAvailabilityDTO.Nights"/> — Tồn từng đêm, #102 mục 1).</returns>
    Task<List<ReservationAvailabilityDTO>> GetByRoomTypeAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Tồn từng ĐÊM của loại phòng (kể cả loại đã Ngừng khi hỏi đúng loại — A-146) hoặc mọi loại đang Sử dụng trong [from, to) — nền để cộng dồn nhu cầu của nhiều dòng cùng loại (A-109). Tác dụng phụ: không ghi.</summary>
    /// <param name="roomTypeId">Loại phòng hoặc null.</param>
    /// <param name="from">Ngày nhận.</param>
    /// <param name="to">Ngày trả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi (loại phòng, đêm) một dòng.</returns>
    Task<List<ReservationNightAvailabilityDTO>> GetNightlyAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: Tồn theo KHOẢNG THỜI GIAN của đơn [<paramref name="checkIn"/>, <paramref name="checkOut"/>) (ĐỔI 2026-12-04 theo dev, decisions #104): mỗi phòng-đơn thuê ngày chiếm
    /// [giờ nhận, giờ trả + đệm CF-17), Tồn = nhỏ nhất theo thời điểm; kèm Tồn từng đêm (cửa sổ đêm theo giờ nhận chuẩn — <see cref="ReservationStockTimeline.NightBounds"/>). Một loại — KỂ CẢ loại
    /// đã Ngừng (A-146) — hoặc mọi loại đang Sử dụng. Tác dụng phụ: không ghi.
    /// </summary>
    /// <param name="roomTypeId">Loại phòng hoặc null = tất cả.</param>
    /// <param name="checkIn">Giờ nhận.</param>
    /// <param name="checkOut">Giờ trả.</param>
    /// <param name="settings">Giờ chuẩn + đệm dọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn từng loại phòng.</returns>
    Task<List<ReservationAvailabilityDTO>> GetByWindowAsync(int? roomTypeId, DateTime checkIn, DateTime checkOut, ReservationStockSettings settings, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: kiểm NHU CẦU giữ chỗ của MỘT loại phòng (kể cả loại đã Ngừng — A-146) theo khoảng thời gian (decisions #104 — thay so từng đêm): nhu cầu cộng dồn mọi khoảng; thiếu khi ở
    /// một thời điểm nhu cầu &gt; phòng trống. Tác dụng phụ: không ghi.
    /// </summary>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="demand">Khoảng cần (đã gồm đệm) + số phòng.</param>
    /// <param name="settings">Giờ chuẩn + đệm dọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả quét.</returns>
    Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: như <see cref="CheckDemandAsync(int, IReadOnlyCollection{ReservationStockSpan}, ReservationStockSettings, CancellationToken)"/> nhưng luật quá hạn dùng giờ nghiệp vụ
    /// <paramref name="businessNow"/> do NƠI GỌI đã đọc (THÊM 2026-12-04, review lần 3 đợt #107 — Reservation decisions #108): lệnh đã tính phần CŨ của chính phòng-đơn theo một lần đọc đồng hồ
    /// thì quét Tồn phải cùng mốc đó, không đọc đồng hồ lần hai (cửa sổ vài ms quanh giờ trả ⇒ <c>HET_PHONG</c> oan). Tác dụng phụ: không ghi.
    /// </summary>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="demand">Khoảng cần (đã gồm đệm) + số phòng.</param>
    /// <param name="settings">Giờ chuẩn + đệm dọn.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại nơi gọi đã đọc (<see cref="BusinessNow"/>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả quét.</returns>
    Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, DateTime businessNow, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (ĐỀ BÀI «tồn phòng» 2026-12-26 — MỘT hàm kiểm chung cho phía làm GIẢM phòng bán: ngừng sử dụng / xoá / đổi loại phòng, ngừng loại phòng, khoá phòng; F-06-03 R-06-03-18 mục d): sau khi áp
    /// <paramref name="change"/>, loại phòng nào THIẾU chỗ cho các đơn đã đặt (từ giờ nghiệp vụ hiện tại trở đi, số phòng còn bán được &lt; số phòng đang giữ chỗ VÀ tệ hơn trước thay đổi). Cùng phép quét Tồn theo thời gian với lệnh tạo đơn
    /// (<see cref="ReservationStockTimeline.SupplyCut"/>). Nơi gọi PHẢI đã lấy khoá tồn của khách sạn (<c>IRoomStockLock</c>) trong giao dịch đang mở TRƯỚC khi gọi. Chưa có ngày hệ thống ⇒ NÉM <see cref="InvalidOperationException"/> (fail-closed). Tác dụng phụ: không ghi.
    /// </summary>
    /// <param name="change">Thay đổi làm giảm phòng bán sắp ghi.</param>
    /// <param name="settings">Giờ chuẩn + đệm dọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các loại phòng bị thiếu (rỗng = đủ).</returns>
    Task<List<ReservationSupplyShortage>> CheckSupplyCutAsync(ReservationSupplyChange change, ReservationStockSettings settings, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm phòng-đơn Booked / Checkin KHÁC đang giữ <paramref name="roomId"/> trong khoảng (INV-15, kể cả đệm). Trả về: phòng-đơn đầu tiên trùng hoặc null.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="excludeReservationRoomId">Phòng-đơn loại trừ (chính phòng-đơn đang gán).</param>
    /// <param name="bufferMinutes">CF-17.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn trùng hoặc null.</returns>
    Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: như <see cref="FindConflictAsync(int, DateTime, DateTime, int, int, CancellationToken)"/> nhưng KHÔNG tự đọc đồng hồ — Checkin quá hạn tính theo
    /// <paramref name="businessNow"/> nơi gọi đã đọc MỘT lần cho cả lệnh (#116 W3 — review lần 6; cùng mẫu CheckDemandAsync của decisions #108). Trả về: phòng-đơn đầu tiên trùng hoặc null.
    /// </summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="excludeReservationRoomId">Phòng-đơn loại trừ (chính phòng-đơn đang gán).</param>
    /// <param name="bufferMinutes">CF-17.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại nơi gọi đã đọc (<see cref="BusinessNow"/>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn trùng hoặc null.</returns>
    Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, DateTime businessNow, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá phòng HIỆU LỰC giao [from, to) (R-06-03-8/9; hiệu lực rỗng không chặn). Trả về: khoá đầu tiên hoặc null.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá hoặc null.</returns>
    Task<RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tập phòng có khoá HIỆU LỰC giao [from, to) trong MỘT lần đọc (cùng định nghĩa <see cref="FindBlockAsync"/>; thay vòng lặp từng phòng — review #28 đợt 2). Trả về: Id các phòng bị khoá.</summary>
    /// <param name="roomIds">Các phòng cần xét.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tập Id phòng bị khoá (rỗng khi không có).</returns>
    Task<HashSet<int>> FindBlockedRoomIdsAsync(IReadOnlyCollection<int> roomIds, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default);
}
