namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng của giao dịch TX-14 (ca làm việc) quá hạn (CF-31 + 5 giây) ⇒ dịch vụ trả <c>ERR-BUSY</c> (R-10-01-19), không ghi gì, KHÔNG lưu theo <c>RequestId</c>.</summary>
public sealed class ShiftLockTimeoutException : Exception
{
    /// <summary>Tạo ngoại lệ quá hạn khoá; <paramref name="inner"/> là lỗi SQL 1222 gốc (nếu có).</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public ShiftLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng của giao dịch ca làm việc quá hạn.", inner)
    {
    }
}
