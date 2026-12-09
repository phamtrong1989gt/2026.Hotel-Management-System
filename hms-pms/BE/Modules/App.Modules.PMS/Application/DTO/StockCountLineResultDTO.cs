using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả / lỗi của MỘT dòng trong lệnh ghi phiếu (bảng kết quả của Ghi phiếu / Duyệt — R-12-04-32; lỗi dưới dòng — R-12-04-20).</summary>
public class StockCountLineResultDTO
{
    /// <summary>Id dòng.</summary>
    public int LineId { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Tên sản phẩm (dựng lại khi phát lại — không lưu ở CommandRequest).</summary>
    public string? ProductName { get; set; }

    /// <summary>Kết quả sau lệnh.</summary>
    public EStockCountLineResult Result { get; set; }

    /// <summary>Tồn lúc ghi.</summary>
    public decimal? StockAtPosting { get; set; }

    /// <summary>Lệch đã ghi.</summary>
    public decimal? Difference { get; set; }

    /// <summary>Dòng sổ kho đã ghi.</summary>
    public int? StockMovementId { get; set; }

    /// <summary>Dòng không ghi vì đổi so với ảnh chụp của giao dịch đầu phiếu (A-139 (2)).</summary>
    public bool NeedsReview { get; set; }

    /// <summary>Thông điệp (lỗi dưới dòng hoặc ResultMessage).</summary>
    public string? Message { get; set; }
}
