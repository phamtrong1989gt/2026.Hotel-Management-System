namespace App.Modules.PMS.Application.DTO;

/// <summary>Số đếm của hàng chip Loại ở danh sách nhật ký (GET CountByAction; F-11-04 M1).</summary>
public class NightAuditActionCountDTO
{
    /// <summary>Tất cả.</summary>
    public int All { get; set; }

    /// <summary>Đóng ngày.</summary>
    public int Close { get; set; }

    /// <summary>Mở lại ngày.</summary>
    public int Reopen { get; set; }

    /// <summary>Sửa ngày hệ thống.</summary>
    public int SetDate { get; set; }
}
