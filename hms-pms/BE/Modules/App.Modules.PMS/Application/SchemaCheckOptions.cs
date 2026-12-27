namespace App.Modules.PMS.Application;

/// <summary>Cấu hình chốt «CSDL đã đủ script» lúc khởi động (mục <c>Pms:SchemaCheck</c>, A-237 · K5-5).</summary>
public sealed class SchemaCheckOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Pms:SchemaCheck";

    /// <summary><c>Block</c> = thiếu script thì không khởi động · <c>Warn</c> = chỉ ghi lỗi rồi chạy · không khai = theo môi trường (Production chặn).</summary>
    public string? Mode { get; set; }
}
