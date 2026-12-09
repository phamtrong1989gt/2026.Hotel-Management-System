namespace App.Modules.PMS.Application;

/// <summary>Dừng lệnh hoá đơn trong giao dịch (hoàn lại cả giao dịch): <see cref="IsState"/> true ⇒ ERR-STATE (lưu theo <c>RequestId</c>), false ⇒ từ chối KHÔNG lưu.</summary>
public sealed class EInvoiceAbortException : Exception
{
    /// <summary>Hàm làm gì: dựng ngoại lệ. Tham số: mã, thông điệp, có phải ERR-STATE, ô lỗi. Trả về: không.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="message">Thông điệp.</param>
    /// <param name="isState">ERR-STATE.</param>
    /// <param name="field">Ô lỗi.</param>
    public EInvoiceAbortException(string code, string message, bool isState = false, string? field = null) : base(message)
    {
        Code = code;
        IsState = isState;
        Field = field;
    }

    /// <summary>Mã.</summary>
    public string Code { get; }

    /// <summary>ERR-STATE.</summary>
    public bool IsState { get; }

    /// <summary>Ô lỗi.</summary>
    public string? Field { get; }
}
