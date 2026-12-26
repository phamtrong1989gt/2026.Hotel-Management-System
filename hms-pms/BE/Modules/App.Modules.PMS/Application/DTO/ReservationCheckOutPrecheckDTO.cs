using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dữ liệu hộp Check-out (F-06-07 R-06-07-4…6, -20, -26, -28, -30): câu xác nhận, giờ rời mặc định, rời sớm / Ra trong ngày nhận phòng, bill của Folio phòng-đơn còn số dư (VW-22) và vướng GATE-03 (chỉ đọc).
/// <see cref="BlockCode"/> có giá trị ⇒ hộp chỉ hiện thông báo, không cho Xác nhận.
/// </summary>
public class ReservationCheckOutPrecheckDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đơn.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Phòng đang ở — giao diện gửi lại làm <c>ExpectedRoomId</c>.</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Hình thức thuê.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Ngày hệ thống (giao diện gửi lại làm <c>ExpectedDate</c>).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả hiện tại.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Giờ rời mặc định (NGÀY HỆ THỐNG + giờ hiện tại của máy chủ UTC+7 lúc mở hộp — ĐỔI 2026-12-04 theo dev, decisions #102 mục 4; hoặc giờ ra đã dùng của tiền giờ / phụ phí về muộn — R-06-07-6).</summary>
    public DateTime DefaultCheckOutTime { get; set; }

    /// <summary>Ô Giờ rời thực chỉ đọc vì đã có tiền giờ / phụ phí về muộn hiệu lực (R-06-07-6).</summary>
    public bool ActualTimeLocked { get; set; }

    /// <summary>Rời sớm (thuê ngày, ngày trả &gt; ngày hệ thống + 1).</summary>
    public bool IsEarlyDeparture { get; set; }

    /// <summary>Ngày trả sau khi cắt khi rời sớm.</summary>
    public DateTime? EarlyCheckOutDate { get; set; }

    /// <summary>Số đêm bị bỏ khi rời sớm.</summary>
    public int EarlyCutNights { get; set; }

    /// <summary>Hiện công tắc «Ra trong ngày nhận phòng (0 đêm)» (thuê ngày, ngày hệ thống = ngày nhận).</summary>
    public bool CanSameDayCheckout { get; set; }

    /// <summary>Bill của Folio phòng-đơn còn số dư khác 0.</summary>
    public List<ReservationBillDTO> Bills { get; set; } = [];

    /// <summary>Vướng CHẶN của GATE-03 tại lúc mở hộp (kiểm lại dưới khoá khi lưu).</summary>
    public List<string> Blocks { get; set; } = [];

    /// <summary>Cảnh báo của GATE-03 (vd về muộn chưa có phụ phí).</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>Mã chặn mở hộp (NO_SYSTEM_DATE …).</summary>
    public string? BlockCode { get; set; }

    /// <summary>Câu chặn mở hộp.</summary>
    public string? BlockMessage { get; set; }

    /// <summary>Tên loại phòng (dev 2026-12-03, review vệ tinh A — khối đối tượng hộp Check-out). Chỉ đọc.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c> (G5, F-06-07 M2 (3)): của phòng-đơn, trống thì của khách sạn — cùng thứ tự với phép tính phụ phí của Folio. Chỉ đọc.</summary>
    public string? CheckOutTimeStandard { get; set; }

    /// <summary>Phút ân hạn của khách sạn (<c>Hotel.MinutesBlock</c>): trong khoảng này hộp không tính phụ phí về muộn (R-06-07-48). Chỉ đọc.</summary>
    public int MinutesBlock { get; set; }

    /// <summary>Câu cảnh báo «về muộn chưa có phụ phí» (R-06-07-14) nếu GATE-03 trả — cũng nằm trong <see cref="Warnings"/>; hộp bỏ dòng đó khi đang hiện khối phụ phí (R-06-07-48).</summary>
    public string? LateFeeWarning { get; set; }

    /// <summary>Đã ghi đủ tiền phòng theo VW-06 (G5): thuê ngày = mọi đêm tới ngày trả sau khi cắt; thuê giờ = có <c>ROOM_HOUR</c>. Trống khi Folio chưa trả được.</summary>
    public bool? RoomFeeEnough { get; set; }

    /// <summary>Số đêm ĐÃ có tiền phòng (<c>ROOM_DAY</c> gốc hiệu lực — VW-06 <c>ChargedNights</c>; G5). Thuê giờ = 0.</summary>
    public int ChargedNightCount { get; set; }

    /// <summary>Các đêm còn thiếu tiền phòng (thuê ngày, tính tới ngày trả sau khi cắt — VW-06 <c>MissingNights</c>; G5).</summary>
    public List<DateTime> MissingNights { get; set; } = [];

    /// <summary>Tổng tiền giờ <c>ROOM_HOUR</c> hiệu lực (thuê giờ — VW-06; G5); trống khi chưa có.</summary>
    public decimal? RoomHourTotal { get; set; }

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi khách sạn chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
