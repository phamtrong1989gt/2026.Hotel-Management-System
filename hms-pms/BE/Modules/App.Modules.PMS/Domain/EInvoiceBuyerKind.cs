using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Kiểu người mua theo NĐ 254/2026 (quyết định EInvoice #38; <c>tinyint</c>, cột cho phép trống — hoá đơn lập trước đó chưa có kiểu; <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02).
/// Cột <c>EInvoice.BuyerKind</c> lưu kiểu <c>byte?</c> — dịch vụ đổi qua lại khi đọc / ghi. Gói categoryData tự suy (R63).
/// </summary>
[CategoryEnum]
public enum EInvoiceBuyerKind : byte
{
    /// <summary>Cá nhân: tên + địa chỉ + số định danh (khách nước ngoài: tên + hộ chiếu + quốc tịch).</summary>
    [Display(Name = "Cá nhân")]
    Individual = 0,

    /// <summary>Đơn vị: tên + địa chỉ + mã số thuế hoặc mã đơn vị quan hệ ngân sách.</summary>
    [Display(Name = "Đơn vị")]
    Organization = 1,

    /// <summary>Người tiêu dùng không lấy hoá đơn: không nhập gì.</summary>
    [Display(Name = "Người tiêu dùng")]
    Consumer = 2,
}
