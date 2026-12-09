using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng của lệnh Commit tiền phòng (R-08-06-27): phòng-đơn và số tiền tạm tính lúc mở hộp xác nhận; lệch lúc ghi ⇒ «Cần xác nhận lại», không ghi.</summary>
public class FolioRoomChargeLine
{
    /// <summary>Phòng-đơn.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Tổng tạm tính (Total) đã hiện cho người dùng.</summary>
    public decimal? ExpectedTotal { get; set; }

    /// <summary>Cơ sở giá đã hiện (Day / Hour / EAL) — khác lúc ghi ⇒ «Cần xác nhận lại» (R-08-06-11); trống = không so.</summary>
    [MaxLength(10)]
    public string? ExpectedPriceBasis { get; set; }
}
