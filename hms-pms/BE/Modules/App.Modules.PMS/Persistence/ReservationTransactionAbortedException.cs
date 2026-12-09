namespace App.Modules.PMS.Persistence;

/// <summary>
/// Giao dịch của lệnh đơn đặt phòng đã bị CSDL HUỶ (nạn nhân deadlock 1205, hoặc lỗi khi phiên bật <c>XACT_ABORT</c>) — <c>RowLockExtensions.LockRowsAsync</c> của lõi báo bằng <see cref="InvalidOperationException"/>
/// khi giao dịch còn mở phía EF nhưng đã chết phía SQL Server. Dịch vụ xử lý như bế tắc (A-146): tra RequestId (phát lại), chưa có ⇒ <c>ERR-BUSY</c> + «ghi cùng lúc», không lưu theo <c>RequestId</c>.
/// </summary>
public sealed class ReservationTransactionAbortedException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc của lõi (có thể null). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public ReservationTransactionAbortedException(Exception? inner = null) : base("Giao dịch đơn đặt phòng đã bị CSDL huỷ.", inner)
    {
    }
}
