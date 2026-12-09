using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch thanh toán của F-15-18 (R-15-18-17…21): Số tiền = −Total.</summary>
public class GuestReportPaymentRowDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ngày giờ ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Mã đơn.</summary>
    public string? BookingReference { get; set; }

    /// <summary>Số phòng / «Sổ quỹ chung» / «-».</summary>
    public string RoomLabel { get; set; } = "-";

    /// <summary>Khách thanh toán.</summary>
    public string? GuestName { get; set; }

    /// <summary>Hình thức (tên dịch vụ).</summary>
    public string? ServiceName { get; set; }

    /// <summary>PaymentKind đã chép.</summary>
    public int PaymentKind { get; set; }

    /// <summary>Nhãn Loại.</summary>
    public string PaymentKindLabel { get; set; } = string.Empty;

    /// <summary>Số tiền = số đối của Total (OQ-M15-052).</summary>
    public decimal Amount { get; set; }

    /// <summary>Mã tham chiếu («-» khi trống).</summary>
    public string PaymentRef { get; set; } = "-";

    /// <summary>Ca («Không gắn ca» khi trống).</summary>
    public string ShiftLabel { get; set; } = string.Empty;

    /// <summary>Nhãn Loại giao dịch.</summary>
    public string TransactionKind { get; set; } = string.Empty;

    /// <summary>Người thu.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người thu (lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Tên người thu để hiện / xuất («Hệ thống» khi 0).</summary>
    public string CreatedUserName => CreatedUserObject?.DisplayName is { Length: > 0 } name ? name : CreatedUser == 0 ? GuestReportRules.LabelSystemUser : CreatedUser.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
