namespace App.Modules.PMS.Application;

/// <summary>Từ chối có mã của Rà soát dữ liệu (F-11-06 «Ngoại lệ & mã lỗi»): dịch vụ đổi thành <c>APIResponse</c> Status false + câu, không ghi log lỗi.</summary>
public sealed class NightAuditScanException : Exception
{
    /// <summary>Hàm làm gì: tạo từ chối. Tham số: mã, câu. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã (vd SCAN_RUN_EXPIRED).</param>
    /// <param name="message">Câu hiện cho người dùng.</param>
    public NightAuditScanException(string code, string message) : base(message) => Code = code;

    /// <summary>Mã từ chối.</summary>
    public string Code { get; }
}
