namespace App.Modules.PMS.Application;

/// <summary>
/// Dừng GIỮA giao dịch ghi tiền khi lưới an toàn bắt được sai lệch SAU khi đã ghi (vd. tổng <c>Balance</c> của đơn lệch sau khi chuyển — R-08-05-11): ném để <c>ExecuteInTransactionAsync</c> ROLLBACK cả giao dịch
/// (trả một <c>FolioAttempt</c> thì giao dịch vẫn commit). <c>ExecuteAsync</c> bắt và trả từ chối KHÔNG lưu theo <c>RequestId</c>.
/// </summary>
public sealed class FolioAbortException : Exception
{
    /// <summary>Tạo ngoại lệ dừng với mã lỗi và thông điệp hiện cho người dùng.</summary>
    /// <param name="code">Mã kết quả (<c>Data.ResultCode</c>).</param>
    /// <param name="message">Thông điệp hiện cho người dùng.</param>
    public FolioAbortException(string code, string message) : base(message) => Code = code;

    /// <summary>Mã kết quả.</summary>
    public string Code { get; }
}
