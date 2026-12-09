namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Truy vấn XEM TRƯỚC tiền của MỘT dòng sắp ghi (GET AmountPreview; dev 2026-12-03 «chọn dịch vụ đều hiện trước thuế, thuế suất, tiền thuế, sau thuế — giống bill»): máy chủ chọn đơn giá / thuế suất / phí / IsNET đúng như
/// đường ghi tương ứng rồi gọi CHUNG hàm <see cref="FolioMath.Compute"/> (DEV CHỐT 5, R-08-02-15). Chỉ đọc, KHÔNG khoá, KHÔNG ghi; không thay kiểm của lệnh ghi (trần, trạng thái phòng, cổng…).
/// </summary>
public class FolioAmountPreviewQuery
{
    /// <summary>Kiểu dòng: 0 = ghi dịch vụ (M5 / M7 / M14 — đơn giá × số lượng, chiết khấu, bán theo sản phẩm) · 1 = khoản giảm theo số tiền, số lượng −1 (M8 đền bù, M9 giảm giá số tiền) · 2 = giảm giá phần trăm (M9, R-08-02-45).</summary>
    public byte Kind { get; set; }

    /// <summary>Dịch vụ đã chọn. Trống ⇒ dùng <see cref="BindingCode"/>.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Mã gán khi hộp KHÔNG cho chọn dịch vụ — chỉ nhận <c>COMPENSATION</c> (M8: máy chủ tự lấy dịch vụ đền bù — R-08-02-37).</summary>
    public string? BindingCode { get; set; }

    /// <summary>M14 Huỷ và ghi lại: giao dịch cũ — cùng dịch vụ ⇒ thuế suất, phí, IsNET và giá niêm yết lấy theo snapshot của giao dịch cũ (R-08-04-33).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Đơn giá người dùng nhập (chỉ dùng khi dịch vụ cho sửa giá — R-08-02-10).</summary>
    public decimal? Price { get; set; }

    /// <summary>Số lượng (Kind 0, dịch vụ không theo sản phẩm).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Chiết khấu % (Kind 0).</summary>
    public decimal? DiscountRate { get; set; }

    /// <summary>Chiết khấu số tiền (Kind 0).</summary>
    public decimal? DiscountPrice { get; set; }

    /// <summary>Dòng sản phẩm (Kind 0, dịch vụ bán theo sản phẩm — R-08-02-14).</summary>
    public List<FolioProductLine>? Products { get; set; }

    /// <summary>Số tiền giảm (Kind 1).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Phần trăm giảm (Kind 2).</summary>
    public decimal? Percent { get; set; }

    /// <summary>Đơn (Kind 2 — cơ sở giảm % là tổng doanh thu của bill).</summary>
    public int? ReservationId { get; set; }

    /// <summary>Folio của bill (Kind 2; trống = MAIN).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang của bill (Kind 2).</summary>
    public int? Page { get; set; }
}
