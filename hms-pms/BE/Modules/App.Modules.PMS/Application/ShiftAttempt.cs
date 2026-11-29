using App.Modules.PMS.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Kết cục của MỘT lần chạy trong giao dịch TX-14: hoặc có <see cref="Response"/> (thành công / từ chối KHÔNG lưu theo <c>RequestId</c>), hoặc là ERR-STATE (<see cref="ReasonCode"/> + <see cref="StateMessage"/>) để dịch vụ lưu ở giao dịch RIÊNG sau khi giao dịch chính kết thúc không ghi gì.</summary>
/// <typeparam name="TResult">Kiểu kết quả của lệnh.</typeparam>
public sealed class ShiftAttempt<TResult> where TResult : class, ICommandRequestResult, new()
{
    /// <summary>Phản hồi cuối (null khi là ERR-STATE).</summary>
    public APIResponse<TResult>? Response { get; private init; }

    /// <summary>Mã nguyên nhân ERR-STATE.</summary>
    public string ReasonCode { get; private init; } = string.Empty;

    /// <summary>Thông điệp ERR-STATE.</summary>
    public string StateMessage { get; private init; } = string.Empty;

    /// <summary>Kết thúc bằng phản hồi <paramref name="response"/>.</summary>
    /// <param name="response">Phản hồi cuối.</param>
    /// <returns>Kết cục.</returns>
    public static ShiftAttempt<TResult> Done(APIResponse<TResult> response) => new() { Response = response };

    /// <summary>Kết thúc bằng ERR-STATE (lưu theo <c>RequestId</c>).</summary>
    /// <param name="reasonCode">Mã nguyên nhân.</param>
    /// <param name="message">Thông điệp.</param>
    /// <returns>Kết cục.</returns>
    public static ShiftAttempt<TResult> State(string reasonCode, string message) => new() { ReasonCode = reasonCode, StateMessage = message };
}
