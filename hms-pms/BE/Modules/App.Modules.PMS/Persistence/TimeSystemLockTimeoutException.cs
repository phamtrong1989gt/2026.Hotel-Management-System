namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá của TX-08 (Đóng ngày / Mở lại ngày) quá CF-31 ⇒ dịch vụ trả <c>ERR-BUSY</c> «Hệ thống đang bận, thử lại sau ít phút», không ghi gì, KHÔNG lưu theo <c>RequestId</c> (R-11-02-35, R-11-03-20).</summary>
public sealed class TimeSystemLockTimeoutException : Exception
{
    /// <summary>Tạo ngoại lệ quá hạn khoá; <paramref name="inner"/> là lỗi SQL 1222 gốc (nếu có).</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public TimeSystemLockTimeoutException(Exception? inner = null) : base("Chờ khoá ngày hệ thống của giao dịch đóng ngày quá hạn.", inner)
    {
    }
}
