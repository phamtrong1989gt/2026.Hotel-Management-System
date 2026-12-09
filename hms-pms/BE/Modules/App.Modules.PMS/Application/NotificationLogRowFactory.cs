using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// HÀM THUẦN dựng dòng <see cref="NotificationLog"/> đúng các CHECK của bảng (R-14-04-20, 21, 23, 34): ReasonCode trống khi Sent; RecipientAddress chỉ khi Sent / Failed / Bounced; ErrorMessage chỉ khi Failed / Bounced; SentDate chỉ khi Sent (Email / SMS);
/// RenderedSubject / RenderedBody chỉ kênh Internal; RenderContext ở dòng Failed Email / SMS và ở dòng Sent / Skipped nhóm giao dịch; IsHighAlert chỉ EV-10. Không có CreatedUser (OQ-M14-011).
/// </summary>
public static class NotificationLogRowFactory
{
    /// <summary>
    /// Hàm làm gì: dựng dòng mới. Tham số: yêu cầu, trạng thái, lý do, địa chỉ, thông điệp lỗi, nhà cung cấp, mã tin, tiêu đề / nội dung (Internal), có ghi kênh + mẫu không, bây giờ.
    /// Trả về: thực thể chưa lưu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="request">Yêu cầu.</param>
    /// <param name="status">Trạng thái.</param>
    /// <param name="reasonCode">Mã lý do.</param>
    /// <param name="address">Địa chỉ đã chuẩn hoá.</param>
    /// <param name="errorMessage">Thông điệp lỗi.</param>
    /// <param name="providerCode">Mã nhà cung cấp.</param>
    /// <param name="providerMessageId">Mã tin.</param>
    /// <param name="subject">Tiêu đề (Internal).</param>
    /// <param name="body">Nội dung (Internal).</param>
    /// <param name="withRule">Ghi Channel + TemplateId.</param>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <returns>Dòng mới.</returns>
    public static NotificationLog Build(NotificationSendRequest request, ENotificationLogStatus status, string? reasonCode, string? address, string? errorMessage,
        string? providerCode, string? providerMessageId, string? subject, string? body, bool withRule, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(request);
        var internalChannel = request.Channel == ENotificationChannel.Internal;
        var keepsAddress = status is ENotificationLogStatus.Sent or ENotificationLogStatus.Failed or ENotificationLogStatus.Bounced;
        var keepsError = status is ENotificationLogStatus.Failed or ENotificationLogStatus.Bounced;
        var keepsContext = !internalChannel && (status == ENotificationLogStatus.Failed
            || (NotificationLogRules.IsTransactional(request.TriggerCode) && status is ENotificationLogStatus.Sent or ENotificationLogStatus.Skipped));
        return new NotificationLog
        {
            HotelId = request.HotelId,
            TriggerCode = request.TriggerCode,
            Channel = withRule ? (byte)request.Channel : null,
            TemplateId = withRule ? request.TemplateId : null,
            ReservationId = request.ReservationId,
            ReservationRoomId = request.ReservationRoomId,
            EInvoiceId = request.EInvoiceId,
            CustomerId = request.CustomerId,
            RecipientAddress = keepsAddress && !internalChannel ? NotificationLogRules.Cut(address, NotificationLogRules.AddressMax) : null,
            IsAddressMasked = false,
            Status = (byte)status,
            ReasonCode = status == ENotificationLogStatus.Sent ? null : reasonCode,
            ErrorMessage = keepsError ? NotificationLogRules.Cut(errorMessage, NotificationLogRules.ErrorMessageMax) : null,
            ProviderCode = internalChannel ? null : NotificationLogRules.Cut(providerCode, NotificationLogRules.ProviderCodeMax),
            ProviderMessageId = internalChannel ? null : NotificationLogRules.Cut(providerMessageId, NotificationLogRules.ProviderMessageIdMax),
            SentDate = status == ENotificationLogStatus.Sent && !internalChannel ? now : null,
            RenderedSubject = internalChannel && withRule ? NotificationLogRules.Cut(subject, NotificationLogRules.SubjectMax) : null,
            RenderedBody = internalChannel && withRule ? NotificationLogRules.Cut(body, NotificationLogRules.InternalBodyMax) : null,
            DedupKey = request.DedupKey,
            SourceEventId = NotificationLogRules.Cut(request.SourceEventId, 50),
            BatchId = NotificationLogRules.Cut(request.BatchId, 50),
            AttemptNo = Math.Max(1, request.AttemptNo),
            PreviousLogId = request.PreviousLogId,
            IsManualResend = request.IsManualResend,
            RenderContext = keepsContext ? NotificationLogRules.Cut(request.RenderContext, NotificationLogRules.RenderContextMax) : null,
            IsHighAlert = request.IsHighAlert && request.TriggerCode == NotificationTriggerCodes.NightAuditWarningAlert,
            CreatedDate = now,
        };
    }
}
