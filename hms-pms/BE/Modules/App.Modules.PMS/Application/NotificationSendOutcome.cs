using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lần chạy khung gửi: có ghi dòng không (trùng DedupKey ⇒ không), Id dòng, trạng thái, lý do.</summary>
/// <param name="Written">Đã ghi một dòng.</param>
/// <param name="LogId">Id dòng mới.</param>
/// <param name="Status">Trạng thái của dòng.</param>
/// <param name="ReasonCode">Mã lý do.</param>
public sealed record NotificationSendOutcome(bool Written, int? LogId, ENotificationLogStatus? Status, string? ReasonCode)
{
    /// <summary>Không ghi (đã có dòng cùng khoá).</summary>
    public static NotificationSendOutcome Duplicate { get; } = new(false, null, null, null);
}
