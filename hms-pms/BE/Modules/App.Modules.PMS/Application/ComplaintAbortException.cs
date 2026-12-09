namespace App.Modules.PMS.Application;

/// <summary>
/// Dừng MỘT lệnh ghi khiếu nại TRONG giao dịch để giao dịch HOÀN LẠI (kể cả dòng sổ cái Folio đã ghi ở K55 — R-13-02-18 / 32): <see cref="IsState"/> = true ⇒ dịch vụ lưu <c>ERR-STATE</c> theo <c>RequestId</c> ở giao dịch riêng;
/// false ⇒ từ chối KHÔNG lưu (mã + thông điệp + ô). Chỉ dùng nội bộ <see cref="ComplaintService"/>.
/// </summary>
public sealed class ComplaintAbortException : Exception
{
    /// <summary>Hàm làm gì: tạo ngoại lệ dừng. Tham số: <paramref name="code"/> — mã nguyên nhân / mã từ chối; <paramref name="message"/> — thông điệp; <paramref name="isState"/> — là xung đột trạng thái (lưu ERR-STATE); <paramref name="field"/> — ô gây lỗi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã.</param>
    /// <param name="message">Thông điệp.</param>
    /// <param name="isState">Là ERR-STATE.</param>
    /// <param name="field">Ô gây lỗi.</param>
    public ComplaintAbortException(string code, string message, bool isState, string? field = null) : base(message)
    {
        Code = code;
        IsState = isState;
        Field = field;
    }

    /// <summary>Mã nguyên nhân (ERR-STATE) hoặc mã từ chối.</summary>
    public string Code { get; }

    /// <summary>Là xung đột trạng thái (lưu theo RequestId).</summary>
    public bool IsState { get; }

    /// <summary>Ô gây lỗi (trống = lỗi chung).</summary>
    public string? Field { get; }
}
