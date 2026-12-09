namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả xem trước tiền của MỘT dòng (GET AmountPreview): các thành phần như MỘT dòng bill (Giá · SL · CK · Trước thuế phí · Phí · Thuế · Tổng) kèm thuế suất, tỷ lệ phí, IsNET — tính bằng CHUNG hàm
/// <c>FolioMath.Compute</c> của đường ghi. <see cref="Ready"/> false ⇒ chưa đủ / sai dữ liệu nhập (lý do ở <see cref="Message"/>), các số để trống.
/// </summary>
public class FolioAmountPreviewDTO
{
    /// <summary>true = đã tính được bốn thành phần.</summary>
    public bool Ready { get; set; }

    /// <summary>Lý do chưa tính được, hoặc cảnh báo (vd thành tiền vượt giới hạn) — câu của máy chủ, cùng câu lệnh ghi sẽ trả.</summary>
    public string? Message { get; set; }

    /// <summary>Dịch vụ dùng để tính.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Giá đã gồm thuế phí (tách ngược) hay chưa (cộng thêm).</summary>
    public bool IsNET { get; set; }

    /// <summary>Thuế suất (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí phục vụ (%).</summary>
    public decimal ServiceRate { get; set; }

    /// <summary>Đơn giá dùng để tính (bán theo sản phẩm: tổng dòng sản phẩm; khoản giảm: số tiền giảm).</summary>
    public decimal? Price { get; set; }

    /// <summary>Số lượng có dấu (khoản giảm: −1).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Giảm giá %: cơ sở = tổng doanh thu của bill lúc xem (R-08-02-45).</summary>
    public decimal? Basis { get; set; }

    /// <summary>Chiết khấu.</summary>
    public decimal? TotalDiscount { get; set; }

    /// <summary>Trước thuế phí.</summary>
    public decimal? TotalFirstTax { get; set; }

    /// <summary>Phí phục vụ.</summary>
    public decimal? TotalService { get; set; }

    /// <summary>Tiền thuế.</summary>
    public decimal? TotalTax { get; set; }

    /// <summary>Tổng (sau thuế phí) có dấu.</summary>
    public decimal? Total { get; set; }
}
