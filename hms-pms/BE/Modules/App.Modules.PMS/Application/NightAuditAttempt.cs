using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả thân giao dịch TX-08 của <see cref="NightAuditService"/> (mẫu <c>ShiftAttempt</c>): <see cref="Response"/> = trả ngay (thành công hoặc từ chối KHÔNG lưu); <see cref="Blocked"/> = cổng có vướng Chặn (ra ngoài giao dịch chạy lại xem trước — R-11-02-38);
/// còn lại = <c>ERR-STATE</c> lưu theo <c>RequestId</c> (<see cref="ReasonCode"/>, <see cref="StateMessage"/>).
/// </summary>
public sealed class NightAuditAttempt
{
    /// <summary>Việc chạy SAU khi TX-08 commit (phát EV-10 / EV-11 — A-123(1), R-11-02-45); trống khi không có.</summary>
    public Func<CancellationToken, Task>? AfterCommit { get; private init; }

    /// <summary>Phản hồi trả ngay.</summary>
    public APIResponse<NightAuditCommandResultDTO>? Response { get; private init; }

    /// <summary>Cổng bị chặn.</summary>
    public bool Blocked { get; private init; }

    /// <summary>Số vướng Chặn của lần chạy trong TX-08.</summary>
    public int BlockCount { get; private init; }

    /// <summary>Ngày hệ thống lúc bị chặn.</summary>
    public DateTime BusinessDate { get; private init; }

    /// <summary>Mã lý do của ERR-STATE.</summary>
    public string ReasonCode { get; private init; } = string.Empty;

    /// <summary>Câu của ERR-STATE.</summary>
    public string StateMessage { get; private init; } = string.Empty;

    /// <summary>Mã kiểm thiếu lý do (ERR-STATE của Đóng ngày).</summary>
    public IReadOnlyList<string> MissingReasonCodes { get; private init; } = [];

    /// <summary>Hàm làm gì: trả ngay. Tham số: <paramref name="response"/> — phản hồi. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="response">Phản hồi.</param>
    /// <returns>Kết quả.</returns>
    public static NightAuditAttempt Done(APIResponse<NightAuditCommandResultDTO> response) => new() { Response = response };

    /// <summary>Hàm làm gì: thành công, kèm việc chạy SAU commit. Tham số: phản hồi, việc sau commit. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="response">Phản hồi.</param>
    /// <param name="afterCommit">Việc sau commit.</param>
    /// <returns>Kết quả.</returns>
    public static NightAuditAttempt Committed(APIResponse<NightAuditCommandResultDTO> response, Func<CancellationToken, Task> afterCommit) => new() { Response = response, AfterCommit = afterCommit };

    /// <summary>Hàm làm gì: cổng bị chặn. Tham số: số vướng Chặn, ngày hệ thống. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="blockCount">Số vướng Chặn.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <returns>Kết quả.</returns>
    public static NightAuditAttempt Block(int blockCount, DateTime businessDate) => new() { Blocked = true, BlockCount = blockCount, BusinessDate = businessDate };

    /// <summary>Hàm làm gì: ERR-STATE lưu theo <c>RequestId</c>. Tham số: mã lý do, câu, mã kiểm thiếu lý do. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="reasonCode">Mã lý do.</param>
    /// <param name="message">Câu.</param>
    /// <param name="missing">Mã kiểm thiếu lý do.</param>
    /// <returns>Kết quả.</returns>
    public static NightAuditAttempt State(string reasonCode, string message, IReadOnlyList<string>? missing = null)
        => new() { ReasonCode = reasonCode, StateMessage = message, MissingReasonCodes = missing ?? [] };
}
