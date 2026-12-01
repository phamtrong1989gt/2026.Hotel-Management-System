namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng của giao dịch ghi tiền Folio quá hạn (Đóng ngày hoặc phiên khác đang giữ) — dịch vụ đổi thành <c>ERR-BUSY</c>, không ghi gì, không lưu theo <c>RequestId</c> (R-08-02-20).</summary>
public sealed class FolioLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc (có thể null). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public FolioLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng giao dịch Folio quá hạn.", inner)
    {
    }
}
