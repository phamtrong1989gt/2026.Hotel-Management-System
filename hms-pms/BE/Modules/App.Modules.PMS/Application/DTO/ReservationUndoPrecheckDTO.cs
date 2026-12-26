using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dữ liệu hộp hoàn tác MỘT phòng-đơn (ĐỢT 3, A-127; F-06-10 / F-06-14 / F-06-15): loại hoàn tác theo trạng thái, đối tượng (mã đơn, phòng, giờ), mục có hiện không
/// (<c>StatusDateSystem</c> = ngày hệ thống), vướng xem trước và cảnh báo. CHỈ ĐỌC — máy chủ vẫn kiểm lại toàn bộ dưới khoá khi bấm Xác nhận. Không có họ tên / giấy tờ khách (R-06-14-18).
/// </summary>
public class ReservationUndoPrecheckDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đơn.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Loại hoàn tác: <c>UndoCheckIn</c> · <c>UndoCheckOut</c> · <c>UndoCancel</c> (cũng là tên action / quyền).</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Trạng thái phòng-đơn hiện tại (giao diện gửi lại làm <c>ExpectedStatus</c>).</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Phòng hiện tại (giao diện gửi lại làm <c>ExpectedRoomId</c>); trống khi chưa xếp phòng.</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Ngày giờ nhận dự kiến.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả dự kiến.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Giờ vào thực (hoàn tác Check-in).</summary>
    public DateTime? ActualCheckInTime { get; set; }

    /// <summary>Giờ rời thực (hoàn tác Check-out).</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Lần đổi trạng thái gần nhất (mốc tính CF-48).</summary>
    public DateTime? StatusChangedAt { get; set; }

    /// <summary>CF-48 <c>Hotel.CheckInUndoWithinMinutes</c> (trống = 15).</summary>
    public int UndoWithinMinutes { get; set; }

    /// <summary>Ngày hệ thống (giao diện gửi lại làm <c>ExpectedDate</c>).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mục hoàn tác được hiện: <c>StatusDateSystem</c> bằng ngày hệ thống (R-06-10-22, R-06-14-22, R-06-15-22).</summary>
    public bool Available { get; set; }

    /// <summary>Mã vướng chặn đã biết (xem trước); trống khi chưa thấy vướng.</summary>
    public string? BlockCode { get; set; }

    /// <summary>Câu vướng chặn.</summary>
    public string? BlockMessage { get; set; }

    /// <summary>Cảnh báo không chặn (nhắc tiền giờ, phòng đã bị giữ ⇒ bỏ gán phòng). Vượt phòng trống KHÔNG còn là cảnh báo từ 2026-12-04: <see cref="BlockCode"/> = <c>HET_PHONG</c> (decisions #95).</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>Hoàn tác Check-in: số GIÂY còn lại của hạn CF-48 tính bằng giờ máy chủ của lệnh (âm = đã quá hạn) — giao diện trừ thời gian trôi, không đọc đồng hồ máy trạm (A-233). Trống khi không áp hạn / chưa có mốc đổi trạng thái.</summary>
    public int? UndoRemainingSeconds { get; set; }
}
