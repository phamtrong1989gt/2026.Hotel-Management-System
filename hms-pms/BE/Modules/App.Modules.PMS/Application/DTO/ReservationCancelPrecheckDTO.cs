namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dữ liệu hộp Huỷ / NoShow MỘT phòng-đơn (F-06-08 R-06-08-5, -6, -9, -12, -14, -22, -28, -29): bill còn số dư của Folio phòng-đơn và sổ quỹ chung (VW-22), bill đích mặc định và phí gợi ý,
/// đã gán <c>CANCEL_FEE</c>, đơn tạm giữ, lý do bắt buộc, NoShow chưa tới ngày nhận, vướng GATE-04 (chỉ đọc).
/// </summary>
public class ReservationCancelPrecheckDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đơn.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Mã phòng (trống khi chưa xếp phòng).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Ngày hệ thống (giao diện gửi lại làm <c>ExpectedDate</c>).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Bill còn số dư khác 0 của Folio phòng-đơn và sổ quỹ chung.</summary>
    public List<ReservationBillDTO> Bills { get; set; } = [];

    /// <summary>Khách sạn đã gán dịch vụ <c>CANCEL_FEE</c> (R-06-08-12).</summary>
    public bool HasCancelFeeBinding { get; set; }

    /// <summary>Đơn tạm giữ — không có phí huỷ (R-06-08-28).</summary>
    public bool IsHold { get; set; }

    /// <summary>Người đang đăng nhập là người tạo đơn (R-06-08-29).</summary>
    public bool IsCreator { get; set; }

    /// <summary>Lý do bắt buộc (phòng-đơn đã từng hoàn tác Check-in — R-06-08-22).</summary>
    public bool ReasonRequired { get; set; }

    /// <summary>NoShow được (ngày hệ thống không nhỏ hơn ngày nhận — R-06-08-6).</summary>
    public bool NoShowAllowed { get; set; }

    /// <summary>Folio của bill đích mặc định của phí huỷ (trống = sổ quỹ chung).</summary>
    public int? DefaultFolioReservationRoomId { get; set; }

    /// <summary>Trang của bill đích mặc định.</summary>
    public int DefaultPage { get; set; } = 1;

    /// <summary>Phí gợi ý = |số dư âm| của bill đích (R-06-08-9).</summary>
    public decimal SuggestedFee { get; set; }

    /// <summary>Vướng CHẶN của GATE-04 tại lúc mở hộp.</summary>
    public List<string> Blocks { get; set; } = [];

    /// <summary>Mã chặn mở hộp (NO_SYSTEM_DATE …).</summary>
    public string? BlockCode { get; set; }

    /// <summary>Câu chặn mở hộp.</summary>
    public string? BlockMessage { get; set; }
}
