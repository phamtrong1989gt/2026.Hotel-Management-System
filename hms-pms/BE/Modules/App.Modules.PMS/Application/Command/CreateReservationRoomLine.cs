using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng loại phòng của lệnh tạo đơn (R-06-02-6/8/12/26): <c>Count</c> phòng-đơn cùng loại, ngày nhận / trả riêng (mặc định theo đơn), giá nhập tay tuỳ chọn.</summary>
public class CreateReservationRoomLine
{
    /// <summary>Loại phòng (cùng khách sạn).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Số phòng-đơn của dòng (≥ 1; trần chống tràn số — quá CF-10 ⇒ ERR-LIMIT).</summary>
    [Range(1, 1_000_000, ErrorMessage = "Số phòng từ 1 đến 1.000.000")]
    public int Count { get; set; }

    /// <summary>Số người lớn mỗi phòng (0…100); trống = <c>RoomType.GuestNumber</c>.</summary>
    public int? Adults { get; set; }

    /// <summary>Ngày giờ nhận riêng của dòng; trống = theo đơn.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả riêng của dòng; trống = theo đơn.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Bật giá nhập tay (chỉ thuê ngày).</summary>
    public bool UseManualPrice { get; set; }

    /// <summary>MỘT giá cho mọi đêm.</summary>
    public decimal? ManualPrice { get; set; }

    /// <summary>Giá theo từng đêm (thay <see cref="ManualPrice"/> khi có).</summary>
    public List<ReservationManualPriceItem>? ManualPrices { get; set; }

    /// <summary>Lý do giá nhập tay (bắt buộc, ≤ 500 ký tự).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? ManualPriceReason { get; set; }
}
