namespace App.Modules.PMS.Application;

/// <summary>Việc làm với MỘT giá trị bí mật của cấu hình (R-09-04-9: null = giữ · rỗng = xoá · giá trị mới = thay).</summary>
public enum EInvoiceSecretAction
{
    /// <summary>Giữ giá trị đang lưu (kể cả trống) — không ghi, không nhật ký.</summary>
    Keep = 0,

    /// <summary>Thay bằng giá trị mới — nhật ký «đã đổi».</summary>
    Replace = 1,

    /// <summary>Xoá giá trị đang có (cột trống) — nhật ký «đã đổi».</summary>
    Clear = 2,
}
