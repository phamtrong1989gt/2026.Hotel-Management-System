using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Trạng thái LỌC / CHIP của danh sách khoá (<c>tinyint</c>; MOD-02 · F-02-06, R-02-06-28) — KHÔNG là cột lưu và KHÔNG là mã trạng thái KP.* (A-17): <see cref="Open"/> khi <c>ActualEndDate</c> trống, <see cref="Closed"/> khi đã đóng.
/// Nhãn «Quá hạn dự kiến» là <c>IsOverdue</c> của dòng <see cref="Open"/> (R-02-06-23), không là giá trị riêng. Gói <c>categoryData.RoomBlockStates</c> nuôi cột Trạng thái và hàng chip; giá trị mới chỉ thêm ở cuối (CR-02).
/// </summary>
[CategoryEnum]
public enum ERoomBlockState : byte
{
    /// <summary>Đang hiệu lực — chưa có <c>ActualEndDate</c>.</summary>
    [Display(Name = "Đang hiệu lực")]
    Open = 0,

    /// <summary>Đã đóng — có <c>ActualEndDate</c>.</summary>
    [Display(Name = "Đã đóng")]
    Closed = 1,
}
