namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng <c>Customer</c> quá hạn (phiên khác đang ẩn danh hoá / gộp / gán khách) — dịch vụ đổi thành <c>ERR-BUSY</c>, không ghi gì, KHÔNG lưu theo <c>RequestId</c> (F-03-05 «ERR-BUSY», A-129 mục 2).</summary>
public sealed class CustomerLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc (có thể null). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public CustomerLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng khách quá hạn.", inner)
    {
    }
}
