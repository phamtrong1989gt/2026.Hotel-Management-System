using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch dịch vụ của F-15-17 (R-15-17-17…21) — hàng Tổng dùng cùng kiểu (Count + năm cột tiền).</summary>
public class GuestReportServiceUsageRowDTO
{
    /// <summary>Mã giao dịch (0 ở hàng Tổng / dòng con khi Xuất).</summary>
    public int Id { get; set; }

    /// <summary>Ngày (DateSystem).</summary>
    public DateTime? DateSystem { get; set; }

    /// <summary>Mã đơn.</summary>
    public string? BookingReference { get; set; }

    /// <summary>Số phòng đã chép («-» khi không có).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Khách (RepresentativeGuestName, không có thì OrdererFullName).</summary>
    public string? GuestName { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string? ServiceCode { get; set; }

    /// <summary>Tên dịch vụ đã chép (dòng con: tên sản phẩm).</summary>
    public string? ServiceName { get; set; }

    /// <summary>Nhóm dịch vụ.</summary>
    public string? ServiceTypeName { get; set; }

    /// <summary>Số lượng có dấu.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal? Price { get; set; }

    /// <summary>Chiết khấu (TotalDiscount); trống ở dòng con sản phẩm (không in số 0 thừa).</summary>
    public decimal? Discount { get; set; }

    /// <summary>Doanh thu thuần (TotalFirstTax); trống ở dòng con sản phẩm.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Phí dịch vụ; trống ở dòng con sản phẩm.</summary>
    public decimal? ServiceCharge { get; set; }

    /// <summary>Thuế; trống ở dòng con sản phẩm.</summary>
    public decimal? Tax { get; set; }

    /// <summary>Tổng cộng (Total); trống ở dòng con sản phẩm (thành tiền sản phẩm nằm ở <see cref="ItemTotal"/>).</summary>
    public decimal? Total { get; set; }

    /// <summary>Giá đã gồm thuế phí (IsNET) — chỉ hiển thị.</summary>
    public bool? IsNet { get; set; }

    /// <summary>Nhãn Loại giao dịch.</summary>
    public string? TransactionKind { get; set; }

    /// <summary>Lệch Total − (thuần + phí + thuế) (null khi không lệch).</summary>
    public decimal? Mismatch { get; set; }

    /// <summary>Ghi chú (CHỈ màn — KHÔNG xuất / in, OQ-M15-043).</summary>
    public string? Note { get; set; }

    /// <summary>Số giao dịch (hàng Tổng).</summary>
    public int? Count { get; set; }

    /// <summary>Dòng con sản phẩm (Xuất: thành tiền sản phẩm).</summary>
    public decimal? ItemTotal { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi (lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Tên người ghi để hiện / xuất («Hệ thống» khi CreatedUser = 0 — R-15-17-21).</summary>
    public string CreatedUserName => Id == 0 ? string.Empty : CreatedUserObject?.DisplayName is { Length: > 0 } name ? name : CreatedUser == 0 ? GuestReportRules.LabelSystemUser : CreatedUser.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Dòng con sản phẩm.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportServiceItemDTO> Items { get; set; } = [];
}
