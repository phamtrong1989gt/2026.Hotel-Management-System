using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Truy vấn XEM TRƯỚC tiền phòng hệ thống (GET RoomChargePreview; F-08-06 K14, M17 — R-08-06-2…16, 22, 23, 27): máy chủ lập danh sách phòng-đơn Checkin phù hợp biến thể, tính số tiền từng dòng, đánh dấu dòng lỗi / trùng / chỉ xem,
/// lọc Tầng · Đơn (khớp ĐÚNG mã đặt phòng hoặc Id đơn) · Loại thuê ở máy chủ, phân trang 50 (tối đa 100). Chỉ đọc, KHÔNG giữ khoá.
/// </summary>
public class FolioRoomChargePreviewQuery
{
    /// <summary>Mã gán của biến thể (BẮT BUỘC): ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT (R-08-06-4).</summary>
    [Required(ErrorMessage = "Vui lòng chọn loại tiền phòng")]
    [MaxLength(20)]
    public string? BindingCode { get; set; }

    /// <summary>Phạm vi «Đơn này» (R-08-06-3); trống = toàn khách sạn.</summary>
    public int? ReservationId { get; set; }

    /// <summary>Mở từ Folio của MỘT phòng-đơn (hoặc hộp Check-out của MOD-06): chỉ xét phòng-đơn này.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Giờ ra tính tiền do hộp Check-out truyền (R-08-06-9 a) — chỉ dùng cùng <see cref="ReservationRoomId"/>.</summary>
    public DateTime? CheckoutTime { get; set; }

    /// <summary>Lọc Tầng (R-08-06-22).</summary>
    public int? FloorId { get; set; }

    /// <summary>Lọc Đơn: khớp ĐÚNG mã đặt phòng (không phân biệt hoa thường) hoặc ĐÚNG Id đơn; không khớp một phần (R-08-06-22).</summary>
    [MaxLength(50)]
    public string? Booking { get; set; }

    /// <summary>Lọc Loại thuê (0 ngày · 1 giờ).</summary>
    public byte? RentalType { get; set; }

    /// <summary>Lọc trạng thái dòng: trống = tất cả · <c>HOP_LE</c> · <c>LOI</c> · <c>TRUNG</c> (chip của hàng công cụ).</summary>
    [MaxLength(20)]
    public string? RowFilter { get; set; }

    /// <summary>true ⇒ trả kèm TẬP CHỌN «Chọn tất cả theo bộ lọc» (mọi dòng hợp lệ khớp bộ lọc, mọi trang — R-08-06-23, 27).</summary>
    public bool SelectAll { get; set; }

    /// <summary>Trang (bắt đầu từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang (mặc định 50, tối đa 100).</summary>
    public int PageSize { get; set; } = FolioRules.DefaultPageSize;
}
