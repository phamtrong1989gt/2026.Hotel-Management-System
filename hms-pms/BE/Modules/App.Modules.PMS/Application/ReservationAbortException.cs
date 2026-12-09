namespace App.Modules.PMS.Application;

/// <summary>
/// Dừng GIỮA lệnh ghi của MOD-06 SAU khi đã ghi một phần (vd đặt cọc lúc tạo đơn bị Folio chặn khi đơn + phòng-đơn đã INSERT — R-06-02-38): ném để <c>ExecuteInTransactionAsync</c> ROLLBACK cả giao dịch
/// (trả một <c>Attempt</c> thì giao dịch vẫn COMMIT — lessons #26). <c>RunWriteAsync</c> bắt và trả từ chối KHÔNG lưu theo <c>RequestId</c>, kèm mã và ô lỗi.
/// </summary>
public sealed class ReservationAbortException : Exception
{
    /// <summary>Tạo ngoại lệ dừng.</summary>
    /// <param name="code">Mã kết quả (<c>Data.ResultCode</c>).</param>
    /// <param name="message">Câu hiện cho người dùng.</param>
    /// <param name="field">Ô của lệnh bị lỗi (vd <c>DepositServiceId</c>); null khi không gắn ô.</param>
    public ReservationAbortException(string code, string message, string? field = null) : base(message)
    {
        Code = code;
        Field = field;
    }

    /// <summary>Mã kết quả.</summary>
    public string Code { get; }

    /// <summary>Ô lỗi (tên thuộc tính của lệnh) hoặc null.</summary>
    public string? Field { get; }
}
