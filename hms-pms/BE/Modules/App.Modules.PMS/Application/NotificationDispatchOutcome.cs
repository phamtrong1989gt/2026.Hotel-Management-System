using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả gửi của lõi đã quy về cột của dòng nhật ký PMS (DEV CHỐT 2, A-147; R-14-04-19, R-14-04-58). <see cref="IsRouteMissing"/> = lõi chưa có tuyến (<c>route_not_configured</c>).
/// </summary>
/// <param name="Status">Trạng thái của dòng.</param>
/// <param name="ReasonCode">Mã lý do (trống khi Sent).</param>
/// <param name="ErrorMessage">Thông điệp lỗi nguyên văn (Failed / Bounced), đã cắt 1000.</param>
/// <param name="ProviderCode">Mã nhà cung cấp (cắt 50).</param>
/// <param name="ProviderMessageId">Mã tin của nhà cung cấp (cắt 100).</param>
/// <param name="IsRouteMissing">Lõi chưa có tuyến gửi.</param>
public sealed record NotificationDispatchOutcome(ENotificationLogStatus Status, string? ReasonCode, string? ErrorMessage, string? ProviderCode, string? ProviderMessageId, bool IsRouteMissing);
