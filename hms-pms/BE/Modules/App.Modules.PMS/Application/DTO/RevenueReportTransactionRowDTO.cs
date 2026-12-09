using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch của hộp chi tiết M6 (R-15-04-30) và bảng giao dịch M7 (R-15-08-22) — KHÔNG họ tên khách; Ghi chú chỉ ở màn M7 (R-15-08-24).</summary>
public class RevenueReportTransactionRowDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string? BookingReference { get; set; }

    /// <summary>Phòng (snapshot RoomId; trống ⇒ «Sổ quỹ chung»).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Folio (phòng-đơn chịu ghi nợ).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Dịch vụ (tên đã chép lúc ghi).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Loại dịch vụ.</summary>
    public string? ServiceTypeName { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Doanh thu thuần.</summary>
    public decimal NetAmount { get; set; }

    /// <summary>Phí dịch vụ.</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Thuế.</summary>
    public decimal Tax { get; set; }

    /// <summary>Tổng cộng (giữ dấu lưu).</summary>
    public decimal Total { get; set; }

    /// <summary>Ca.</summary>
    public int? ShiftId { get; set; }

    /// <summary>Loại giao dịch (R-15-04-31).</summary>
    public string TransactionKind { get; set; } = string.Empty;

    /// <summary>Ghi chú (chỉ màn M7, KHÔNG xuất / in).</summary>
    public string? Note { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi (lõi; 0 ⇒ «Hệ thống»).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Tên người ghi cho Xuất (R-15-08-30: tên thay cho mã; 0 ⇒ «Hệ thống» — R-15-04-32).</summary>
    public string CreatedUserName => CreatedUserObject?.DisplayName is { Length: > 0 } name ? name : CreatedUser == 0 ? "Hệ thống" : CreatedUser.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
