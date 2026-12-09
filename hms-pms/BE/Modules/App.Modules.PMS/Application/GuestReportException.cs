namespace App.Modules.PMS.Application;

/// <summary>Lỗi nghiệp vụ của Báo cáo khách (bộ mã chung MOD-15 C15 + mã riêng — PRD §2): mang mã + thông điệp hiển thị + ô gây lỗi; <see cref="GuestReportService"/> đổi sang <c>APIResponse</c>.</summary>
public sealed class GuestReportException : Exception
{
    /// <summary>Hàm làm gì: tạo lỗi nghiệp vụ. Tham số: <paramref name="code"/> — mã (C15); <paramref name="message"/> — thông điệp cho người dùng; <paramref name="field"/> — ô / phép kiểm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã lỗi.</param>
    /// <param name="message">Thông điệp.</param>
    /// <param name="field">Ô gây lỗi hoặc tên phép kiểm.</param>
    public GuestReportException(string code, string message, string? field = null) : base(message)
    {
        Code = code;
        Field = field;
    }

    /// <summary>Mã lỗi (C15).</summary>
    public string Code { get; }

    /// <summary>Ô gây lỗi hoặc tên phép kiểm (REPORT_FAILED).</summary>
    public string? Field { get; }
}
