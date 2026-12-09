namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng của lệnh hoá đơn TX-15 quá thời hạn (CF-31 + 5 giây — R-09-02-36) — dịch vụ đổi thành <c>ERR-BUSY</c>, KHÔNG lưu theo <c>RequestId</c>.</summary>
public sealed class EInvoiceLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: dựng ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc của lệnh khoá (nếu có). Trả về: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public EInvoiceLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng của lệnh hoá đơn quá hạn.", inner)
    {
    }
}
