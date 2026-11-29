namespace App.Modules.PMS.Application.Command;

/// <summary>Cách CMD-04 xử lý khi có ứng viên trùng (<c>Duplicate</c> — R-03-03-47).</summary>
public enum ECustomerDuplicatePolicy
{
    /// <summary>Dùng ứng viên Id nhỏ nhất (trả <c>Existing</c>).</summary>
    UseExisting = 0,

    /// <summary>Không tạo, trả <c>Duplicate</c> kèm ứng viên.</summary>
    Hold = 1,

    /// <summary>Tạo khách mới (trả <c>Created</c>).</summary>
    ForceCreate = 2,
}
