using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại khoá phòng (<c>tinyint</c>; MOD-02 · F-02-06, enums.md ◐ tên giá trị theo SRS; giá trị mới chỉ thêm ở cuối — CR-02). Gói <c>categoryData.RoomBlockTypes</c> nuôi cột Loại và ô chọn Loại ở giao diện (enum không phụ thuộc khách sạn; [CategoryEnum] thêm ở #12).
/// </summary>
[CategoryEnum]
public enum ERoomBlockType : byte
{
    /// <summary>Hỏng tạm thời (có ngày cuối khoá dự kiến).</summary>
    [Display(Name = "Hỏng tạm thời")]
    OutOfOrder = 0,

    /// <summary>Ngừng phục vụ dài hạn (không có ngày cuối khoá dự kiến).</summary>
    [Display(Name = "Ngừng phục vụ")]
    OutOfService = 1,
}
