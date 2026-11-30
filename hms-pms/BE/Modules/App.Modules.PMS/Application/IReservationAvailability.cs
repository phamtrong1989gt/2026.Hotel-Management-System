using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// VW-02 dạng loại phòng + kiểm trùng lịch INV-15 + khoá phòng hiệu lực (F-06-03 R-06-03-4/7/8/9/15) — hợp đồng trong tiến trình dùng bởi Tạo đơn, Xếp phòng, Phòng trống; MOD-05 / MOD-15 đọc về sau. Chỉ đọc, luôn trong khách sạn của request.
/// Khoảng chiếm [CheckInTime, CheckOutTime) tính theo PHÚT cộng đệm CF-17; chỉ phòng-đơn Booked / Checkin giữ phòng.
/// </summary>
public interface IReservationAvailability
{
    /// <summary>Hàm làm gì: Tồn theo loại phòng cho [from, to) (một loại hoặc mọi loại đang Sử dụng). Tồn của khoảng = nhỏ nhất theo đêm (có thể ÂM). Tác dụng phụ: không ghi.</summary>
    /// <param name="roomTypeId">Loại phòng hoặc null = tất cả.</param>
    /// <param name="from">Ngày nhận.</param>
    /// <param name="to">Ngày trả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn từng loại phòng.</returns>
    Task<List<ReservationAvailabilityDTO>> GetByRoomTypeAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Tồn từng ĐÊM của loại phòng (hoặc mọi loại) trong [from, to) — nền để cộng dồn nhu cầu của nhiều dòng cùng loại (A-109). Tác dụng phụ: không ghi.</summary>
    /// <param name="roomTypeId">Loại phòng hoặc null.</param>
    /// <param name="from">Ngày nhận.</param>
    /// <param name="to">Ngày trả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi (loại phòng, đêm) một dòng.</returns>
    Task<List<ReservationNightAvailabilityDTO>> GetNightlyAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm phòng-đơn Booked / Checkin KHÁC đang giữ <paramref name="roomId"/> trong khoảng (INV-15, kể cả đệm). Trả về: phòng-đơn đầu tiên trùng hoặc null.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="excludeReservationRoomId">Phòng-đơn loại trừ (chính phòng-đơn đang gán).</param>
    /// <param name="bufferMinutes">CF-17.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn trùng hoặc null.</returns>
    Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá phòng HIỆU LỰC giao [from, to) (R-06-03-8/9; hiệu lực rỗng không chặn). Trả về: khoá đầu tiên hoặc null.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá hoặc null.</returns>
    Task<RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default);
}
