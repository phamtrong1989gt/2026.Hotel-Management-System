namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả của CMD-04 (R-03-03-46…48).</summary>
public enum ECustomerCommandOutcome
{
    /// <summary>Chưa có kết quả.</summary>
    None = 0,

    /// <summary>Tạo khách mới (chế độ Check: dự kiến sẽ tạo).</summary>
    Created = 1,

    /// <summary>Dùng khách đã có.</summary>
    Existing = 2,

    /// <summary>Có ứng viên trùng, không tạo.</summary>
    Duplicate = 3,
}
