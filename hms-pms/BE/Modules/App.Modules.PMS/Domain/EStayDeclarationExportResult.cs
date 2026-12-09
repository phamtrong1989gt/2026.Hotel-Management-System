using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Kết quả một lô xuất file khai báo (<c>tinyint</c>; R-07-02-17; giá trị mới chỉ thêm ở cuối — CR-02).</summary>
public enum EStayDeclarationExportResult : byte
{
    /// <summary>Đang tạo (từ giao dịch A tới khi dựng xong file).</summary>
    [Display(Name = "Đang tạo")]
    Creating = 0,

    /// <summary>Mọi hồ sơ vào file.</summary>
    [Display(Name = "Thành công")]
    Succeeded = 1,

    /// <summary>Có hồ sơ vào file và có hồ sơ Lỗi.</summary>
    [Display(Name = "Thành công một phần")]
    PartiallySucceeded = 2,

    /// <summary>Không hồ sơ nào vào file hoặc lỗi dựng file.</summary>
    [Display(Name = "Lỗi")]
    Failed = 3,
}
