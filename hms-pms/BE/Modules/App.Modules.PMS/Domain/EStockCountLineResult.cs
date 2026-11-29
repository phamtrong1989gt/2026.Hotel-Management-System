using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Kết quả của MỘT dòng phiếu kiểm kê (<c>tinyint</c>; MOD-12, BR-M12-054 / 055, SM-10; <c>enums.md</c>; giá trị mới chỉ thêm ở cuối, không đổi số — CR-02). Là chi tiết của dòng, KHÔNG phải trạng thái của phiếu.</summary>
public enum EStockCountLineResult : byte
{
    /// <summary>Chưa ghi — dòng cần ghi, chưa chạy ghi hoặc lệch vượt giới hạn một dòng kho (BR-M12-076).</summary>
    [Display(Name = "Chưa ghi")]
    NotPosted = 0,

    /// <summary>Đã ghi — lệch khác 0, đã sinh đúng một dòng Điều chỉnh.</summary>
    [Display(Name = "Đã ghi")]
    Posted = 1,

    /// <summary>Khớp — số đếm bằng tồn lúc ghi, không sinh dòng kho.</summary>
    [Display(Name = "Khớp")]
    Matched = 2,

    /// <summary>Tồn đã đổi — tồn lúc ghi khác tồn dự kiến, không ghi (BR-M12-055).</summary>
    [Display(Name = "Tồn đã đổi")]
    StockChanged = 3,

    /// <summary>Bỏ qua do sản phẩm không còn theo dõi kho.</summary>
    [Display(Name = "Bỏ qua")]
    Skipped = 4,
}
