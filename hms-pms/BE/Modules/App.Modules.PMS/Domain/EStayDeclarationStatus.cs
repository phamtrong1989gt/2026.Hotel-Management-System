using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái hồ sơ khai báo lưu trú (<c>tinyint</c>; MOD-07, SM-07, enums.md ◐ tên giá trị theo SRS; giá trị mới chỉ thêm ở cuối — CR-02).</summary>
public enum EStayDeclarationStatus : byte
{
    /// <summary>Chưa đủ thông tin.</summary>
    [Display(Name = "Chưa đủ")]
    Incomplete = 0,

    /// <summary>Sẵn sàng khai báo.</summary>
    [Display(Name = "Sẵn sàng")]
    Ready = 1,

    /// <summary>Đã xuất file.</summary>
    [Display(Name = "Đã xuất")]
    Exported = 2,

    /// <summary>Đã khai báo.</summary>
    [Display(Name = "Đã khai báo")]
    Declared = 3,

    /// <summary>Lỗi.</summary>
    [Display(Name = "Lỗi")]
    Error = 4,
}
