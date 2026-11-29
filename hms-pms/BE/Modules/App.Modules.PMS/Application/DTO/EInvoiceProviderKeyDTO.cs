namespace App.Modules.PMS.Application.DTO;

/// <summary>Trạng thái MỘT khoá riêng của cấu hình — KHÔNG có giá trị (R-09-04-38).</summary>
public class EInvoiceProviderKeyDTO
{
    /// <summary>Tên khoá.</summary>
    public string KeyName { get; set; } = string.Empty;

    /// <summary>Bắt buộc.</summary>
    public bool IsRequired { get; set; }

    /// <summary>Mặc định khai ở bộ chuyển đổi (không phải giá trị đang lưu).</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Đã đặt.</summary>
    public bool IsSet { get; set; }

    /// <summary>Bị khoá vì dòng đã được dùng (R-09-04-16).</summary>
    public bool IsLocked { get; set; }

    /// <summary>Cho nút «Xoá giá trị»: đã đặt, không bắt buộc, không khoá (R-09-04-9).</summary>
    public bool CanClear { get; set; }
}
