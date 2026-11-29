namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Bên nhận sự kiện ĐỒNG BỘ TỪ CHỐI (H3; F-11-01 R-11-01-4): ném lỗi này trong <see cref="IEventHandler{TEvent}.HandleAsync"/> làm giao dịch của nơi phát rollback. <see cref="Exception.Message"/> là câu ĐƯỢC PHÉP hiện cho người dùng
/// (câu nghiệp vụ do bên nhận soạn — KHÔNG đưa chi tiết kỹ thuật, dữ liệu nhạy cảm vào đây); nơi phát bắt NGOÀI giao dịch rồi trả đúng câu đó. Lỗi khác (hạ tầng) KHÔNG dùng kiểu này.
/// </summary>
public sealed class EventRejectedException : Exception
{
    /// <summary>
    /// Hàm làm gì: tạo lời từ chối. Tham số: <paramref name="code"/> — mã nghiệp vụ (cho nhật ký / test); <paramref name="userMessage"/> — câu hiện cho người dùng; <paramref name="innerException"/> — nguyên nhân kỹ thuật nếu có.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Mã nghiệp vụ của lời từ chối.</param>
    /// <param name="userMessage">Câu hiện cho người dùng.</param>
    /// <param name="innerException">Nguyên nhân kỹ thuật (nếu có).</param>
    public EventRejectedException(string code, string userMessage, Exception? innerException = null) : base(userMessage, innerException)
    {
        Code = code;
    }

    /// <summary>Mã nghiệp vụ của lời từ chối (vd <c>TIMESYSTEM_EXISTS</c>).</summary>
    public string Code { get; }
}
