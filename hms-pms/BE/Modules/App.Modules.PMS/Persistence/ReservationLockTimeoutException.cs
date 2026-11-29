namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng của giao dịch đơn đặt phòng quá hạn (Đóng ngày hoặc phiên khác đang giữ) — dịch vụ đổi thành <c>ERR-BUSY</c>, không ghi gì, không lưu theo <c>RequestId</c>.</summary>
public sealed class ReservationLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc (có thể null). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public ReservationLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng đơn đặt phòng quá hạn.", inner)
    {
    }
}
