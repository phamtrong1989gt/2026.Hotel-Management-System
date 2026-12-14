using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng lưới M3 / M5 (R-12-04-16, R-12-06-10). Giá trị tính ra (không lưu): <see cref="ExpectedDifference"/>, <see cref="DifferenceValue"/>, <see cref="OverThreshold"/>, <see cref="CurrentStock"/>…
/// ĐẾM MÙ (DEV CHỐT 1, A-132): phiếu Nháp + dòng cần ghi chưa từng ghi ⇒ <see cref="StockHidden"/> = true và mọi giá trị dựa trên tồn sổ = null.
/// </summary>
public class StockCountLineDTO
{
    /// <summary>Id dòng.</summary>
    public int Id { get; set; }

    /// <summary>Phiếu.</summary>
    public int StockCountId { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Đơn vị tính.</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Tồn lúc bắt đầu đếm (null khi đếm mù).</summary>
    public decimal? ExpectedStock { get; set; }

    /// <summary>Số đếm.</summary>
    public decimal? CountedQuantity { get; set; }

    /// <summary>Đơn giá đã chép (R-12-04-14) — là giá bán sản phẩm, không lộ tồn sổ nên trả cả khi đếm mù.</summary>
    public decimal? UnitPrice { get; set; }

    /// <summary>Kết quả của dòng.</summary>
    public EStockCountLineResult Result { get; set; }

    /// <summary>Tồn lúc ghi (lần ghi gần nhất).</summary>
    public decimal? StockAtPosting { get; set; }

    /// <summary>Lệch đã ghi.</summary>
    public decimal? Difference { get; set; }

    /// <summary>Dòng sổ kho Điều chỉnh đã ghi.</summary>
    public int? StockMovementId { get; set; }

    /// <summary>Thông điệp của lần ghi gần nhất.</summary>
    public string? ResultMessage { get; set; }

    /// <summary>Ghi chú dòng.</summary>
    public string? Note { get; set; }

    /// <summary>Tồn sổ bị ẩn (đếm mù).</summary>
    public bool StockHidden { get; set; }

    /// <summary>Lệch dự kiến = số đếm − tồn lúc bắt đầu đếm (Tồn đã đổi: số đếm − tồn lúc ghi = «Lệch mới»).</summary>
    public decimal? ExpectedDifference { get; set; }

    /// <summary>Giá trị lệch = |lệch| × đơn giá, làm tròn về đồng: phiếu Đã ghi theo lệch ĐÃ GHI (không ghi gì ⇒ trống), phiếu khác theo lệch dự kiến.</summary>
    public decimal? DifferenceValue { get; set; }

    /// <summary>Vượt ngưỡng CF-21 (ngưỡng lúc gửi với phiếu đã gửi; ngưỡng hiện tại với phiếu Nháp).</summary>
    public bool? OverThreshold { get; set; }

    /// <summary>Tồn hiện tại tại ngày hệ thống (phiếu Chờ duyệt — R-12-06-10).</summary>
    public decimal? CurrentStock { get; set; }

    /// <summary>Lệch hiện tại = số đếm − tồn hiện tại.</summary>
    public decimal? CurrentDifference { get; set; }

    /// <summary>Giá trị lệch hiện tại.</summary>
    public decimal? CurrentDifferenceValue { get; set; }

    /// <summary>Tồn hiện tại khác tồn lúc bắt đầu đếm (cảnh báo vàng).</summary>
    public bool StockDiffers { get; set; }

    /// <summary>Mốc sửa của dòng.</summary>
    public DateTime? UpdatedDate { get; set; }
}
