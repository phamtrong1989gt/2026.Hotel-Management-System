namespace App.Modules.PMS.Application;

/// <summary>
/// Lỗi NGHIỆP VỤ của báo cáo doanh thu (MOD-15) ném từ tầng tính toán để dừng cả lần chạy (không trả nửa vời — R-15-01-35): dịch vụ bắt và trả <c>APIResponse</c> Status false với <see cref="Exception.Message"/>
/// (+ <see cref="Field"/>). Thông điệp là câu cho NGƯỜI DÙNG (bộ mã chung C15), không chứa dữ liệu khách.
/// </summary>
public sealed class RevenueReportException : Exception
{
    /// <summary>Hàm làm gì: tạo lỗi. Tham số: <paramref name="code"/> — mã (vd <c>REPORT_FAILED</c>); <paramref name="message"/> — câu cho người dùng; <paramref name="field"/> — tên ô gây lỗi (tuỳ chọn). Tác dụng phụ: không.</summary>
    /// <param name="code">Mã lỗi chung MOD-15.</param>
    /// <param name="message">Câu cho người dùng.</param>
    /// <param name="field">Tên ô gây lỗi.</param>
    public RevenueReportException(string code, string message, string? field = null) : base(message)
    {
        Code = code;
        Field = field;
    }

    /// <summary>Mã lỗi chung MOD-15 (C15).</summary>
    public string Code { get; }

    /// <summary>Tên ô gây lỗi (FE báo dưới ô) hoặc <c>null</c>.</summary>
    public string? Field { get; }
}
