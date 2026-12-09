namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình kho tệp tạm của file khai báo (A-130 mục 2), mục <c>Declaration:FileStore</c> của appsettings. Thư mục trống ⇒ mặc định <see cref="DefaultRoot"/> (ngoài thư mục tạm dùng chung của hệ điều hành).
/// </summary>
public sealed class DeclarationFileStoreOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Declaration:FileStore";

    /// <summary>Thư mục gốc (tuyệt đối). Trống ⇒ <see cref="DefaultRoot"/>.</summary>
    public string? Root { get; set; }

    /// <summary>Chu kỳ dọn file hết hạn (phút, tối thiểu 1; mặc định 5 — R-07-02-16).</summary>
    public int SweepMinutes { get; set; } = 5;

    /// <summary>
    /// Hàm làm gì: thư mục mặc định — dữ liệu ứng dụng của tài khoản chạy tiến trình (<c>LocalApplicationData/pms/declaration-files</c>); không có thì <c>App_Data/declaration-files</c> cạnh tệp chạy.
    /// Trả về: đường dẫn. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Thư mục mặc định.</returns>
    public static string DefaultRoot()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrWhiteSpace(local)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "declaration-files")
            : Path.Combine(local, "pms", "declaration-files");
    }
}
