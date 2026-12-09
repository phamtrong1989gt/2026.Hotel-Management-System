using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// HÀM THUẦN quy đổi <see cref="MessageDispatchResult"/> của lõi sang cột nhật ký PMS — DEV CHỐT 2 (A-147), thay bảng [AI đề xuất] của R-14-04-58:
/// Accepted · Delivered · Simulated → Sent; Failed · Undelivered → Failed <c>NHA_CUNG_CAP_LOI</c> (tự thử lại); Bounced → Bounced <c>THU_TRA_LAI</c>; SubmissionUnknown → Failed <c>KHONG_RO_KET_QUA</c> (KHÔNG tự thử lại);
/// ErrorCode <c>route_not_configured</c> → Skipped <c>CHUA_CAU_HINH_TUYEN</c>. Submitting / Pending (lõi chưa chốt) → Failed <c>KHONG_RO_KET_QUA</c> [AI-PROPOSED — DEV CHỐT 2 không nêu, chọn hướng không gửi trùng].
/// </summary>
public static class NotificationDispatchMapper
{
    /// <summary>Mã lỗi của lõi khi chưa có tuyến gửi.</summary>
    public const string RouteNotConfiguredCode = "route_not_configured";

    /// <summary>
    /// Hàm làm gì: quy đổi kết quả của lõi. Tham số: <paramref name="result"/> — kết quả <c>DispatchAsync</c>. Trả về: cột của dòng nhật ký (độ dài đã cắt theo cột PMS). Tác dụng phụ: không.
    /// </summary>
    /// <param name="result">Kết quả của lõi.</param>
    /// <returns>Kết quả đã quy đổi.</returns>
    public static NotificationDispatchOutcome Map(MessageDispatchResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var provider = NotificationLogRules.Cut(Blank(result.ProviderCode), NotificationLogRules.ProviderCodeMax);
        var messageId = NotificationLogRules.Cut(Blank(result.ProviderMessageId), NotificationLogRules.ProviderMessageIdMax);
        var error = NotificationLogRules.Cut(Blank(result.ErrorMessage) ?? Blank(result.ErrorCode), NotificationLogRules.ErrorMessageMax);

        if (string.Equals(result.ErrorCode, RouteNotConfiguredCode, StringComparison.OrdinalIgnoreCase))
            return new(ENotificationLogStatus.Skipped, NotificationReasonCodes.RouteNotConfigured, null, null, null, true);

        return result.Status switch
        {
            MessageDeliveryStatus.Accepted or MessageDeliveryStatus.Delivered or MessageDeliveryStatus.Simulated
                => new(ENotificationLogStatus.Sent, null, null, provider, messageId, false),
            MessageDeliveryStatus.Bounced
                => new(ENotificationLogStatus.Bounced, NotificationReasonCodes.Bounced, error ?? NotificationReasonCodes.Bounced, provider, messageId, false),
            MessageDeliveryStatus.Failed or MessageDeliveryStatus.Undelivered
                => new(ENotificationLogStatus.Failed, NotificationReasonCodes.ProviderError, error ?? NotificationReasonCodes.ProviderError, provider, messageId, false),
            _ => new(ENotificationLogStatus.Failed, NotificationReasonCodes.UnknownResult, error ?? result.Status.ToString(), provider, messageId, false),
        };
    }

    /// <summary>Hàm làm gì: chuỗi trống / toàn khoảng trắng ⇒ null. Tác dụng phụ: không.</summary>
    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
