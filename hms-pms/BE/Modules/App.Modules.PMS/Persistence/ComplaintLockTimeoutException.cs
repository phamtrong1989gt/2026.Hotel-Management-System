namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng <c>Complaint</c> quá hạn (phiên khác đang ghi cùng khiếu nại) — dịch vụ đổi thành <c>ERR-BUSY</c>, không ghi gì, không lưu theo <c>RequestId</c>.</summary>
public sealed class ComplaintLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc (có thể null). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public ComplaintLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng khiếu nại quá hạn.", inner)
    {
    }
}
