using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch trong hộp chi tiết đơn (R-15-19-26, 27): Số tiền giữ DẤU LƯU.</summary>
public class GuestReportOrderDetailRowDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Giờ ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Số phòng đã chép.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Dịch vụ (tên đã chép).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Nhóm (Tiền phòng / Dịch vụ khác / Giảm giá toàn đơn / Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ).</summary>
    public string Group { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Số tiền (giữ dấu lưu).</summary>
    public decimal Total { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Nhãn Loại giao dịch.</summary>
    public string TransactionKind { get; set; } = string.Empty;

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi (lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Tên người ghi để hiện («Hệ thống» khi 0).</summary>
    public string CreatedUserName => CreatedUserObject?.DisplayName is { Length: > 0 } name ? name : CreatedUser == 0 ? GuestReportRules.LabelSystemUser : CreatedUser.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
