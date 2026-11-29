using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỒNG Ý NHẬN THÔNG BÁO của <see cref="CustomerService"/> (F-03-04): hộp thoại (GetConsents / SaveConsents) và ô tick của form thêm khách (CMD-09 hai kênh).</summary>
public partial class CustomerService
{
    /// <summary>Câu từ chối khi khách đã ẩn danh hoá (R-03-04-8).</summary>
    public const string ConsentAnonymizedMessage = "Khách đã ẩn danh hoá, không đổi được đồng ý nhận thông báo";

    /// <summary>Câu từ chối khi khách đã bị gộp [AI-PROPOSED].</summary>
    public const string ConsentMergedMessage = "Khách đã gộp, không đổi được đồng ý nhận thông báo";

    /// <summary>Kênh MOD-03 lưu (R-03-04-2).</summary>
    private static readonly ENotificationChannel[] _consentChannels = [ENotificationChannel.Email, ENotificationChannel.Sms];

    /// <summary>Nạp hộp «Đồng ý nhận thông báo».</summary>
    /// <param name="customerId">Id khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi kênh một hàng; khách chỉ đọc ⇒ không hàng nào kèm lý do; «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403.</returns>
    public async Task<APIResponse<CustomerConsentSheetDTO>> GetConsents(int customerId, CancellationToken ct = default)
    {
        try
        {
            var customer = await _repository.GetByIdAsync(customerId, cancellationToken: ct);
            if (customer == null)
                return APIResponseWith<CustomerConsentSheetDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<CustomerConsentSheetDTO>.StatusOk(await BuildSheetAsync(customer, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerConsentSheetDTO>(ex); }
    }

    /// <summary>Lưu hộp «Đồng ý nhận thông báo».</summary>
    /// <param name="model">Khách + giá trị công tắc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hộp sau khi lưu, hoặc lỗi.</returns>
    /// <remarks>
    /// [Rule] Giao dịch đọc lại khách trước khi ghi (R-03-04-14); khách ẩn danh / gộp ⇒ từ chối (R-03-04-8); chỉ ghi kênh ĐỔI; bật ⇒ <c>HOP_THOAI</c> (ghi đè nguồn cũ), tắt ⇒ nguồn trống (R-03-04-9/11).
    /// [Side-effect] Ghi <c>CustomerChannelConsent</c> + một dòng nhật ký mỗi trường đổi, cùng giao dịch (R-03-04-13).
    /// </remarks>
    public async Task<APIResponse<CustomerConsentSheetDTO>> SaveConsents(SaveCustomerConsentsCommand model, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(model.HotelId, ct);

            var items = model.Channels ?? [];
            // [Guard] Mỗi kênh tối đa một lần, chỉ Email / SMS, công tắc bắt buộc (bỏ trường không được hiểu là «tắt»).
            if (items.Count == 0 || items.Any(x => x.IsAllowed is null || x.Channel is not { } c || !_consentChannels.Contains(c))
                || items.Select(x => x.Channel).Distinct().Count() != items.Count)
                return APIResponseWith<CustomerConsentSheetDTO>.WithMessage(false, CustomerCommands.ChannelInvalidMessage, nameof(SaveCustomerConsentsCommand.Channels));

            var refused = await _transaction.ExecuteInTransactionAsync<string?>(async () =>
            {
                var customer = await _repository.GetByIdAsync(model.CustomerId, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
                if (customer == null)
                    return ResponseMessages.NotFound;
                if (CustomerRules.IsReadOnly(customer))
                    return customer.MergedIntoId is null ? ConsentAnonymizedMessage : ConsentMergedMessage;

                foreach (var item in items)
                    await ApplyDialogSwitchAsync(customer, item.Channel!.Value, item.IsAllowed!.Value, ct);
                await _consents.SaveChangesAsync(ct);
                return null;
            }, cancellationToken: ct);

            if (refused != null)
                return APIResponseWith<CustomerConsentSheetDTO>.WithMessage(false, refused);

            return await GetConsents(model.CustomerId, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<CustomerConsentSheetDTO>.WithMessage(false, CustomerCommands.BusyMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerConsentSheetDTO>(ex); }
    }

    /// <summary>Hàm làm gì: áp MỘT công tắc của hộp thoại; không đổi thì không ghi.</summary>
    private async Task ApplyDialogSwitchAsync(Customer customer, ENotificationChannel channel, bool allowed, CancellationToken ct)
    {
        var row = await _consents.FirstOrDefaultAsync(x => x.CustomerId == customer.Id && x.Channel == channel, asNoTracking: false, cancellationToken: ct);
        var oldAllowed = row?.IsAllowed ?? false;
        if (oldAllowed == allowed)
            return;

        var oldSource = row?.ConsentSource;
        EConsentSource? newSource = allowed ? EConsentSource.ConsentDialog : null;
        if (row == null)
        {
            await _consents.AddAsync(
                new CustomerChannelConsent { CustomerId = customer.Id, Channel = channel, IsAllowed = allowed, ConsentSource = newSource, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId }, ct);
        }
        else
        {
            row.IsAllowed = allowed;
            row.ConsentSource = newSource;
            row.UpdatedDate = AppClock.Now;
            row.UpdatedUser = _currentUser.UserId;
        }
        foreach (var line in CustomerChangeLog.ConsentLines(channel, oldAllowed, allowed, oldSource, newSource))
            await _logService.AddLogAsync(customer.Id, line);
    }

    /// <summary>Hàm làm gì: dựng dữ liệu hộp đồng ý của một khách đã nạp qua repository có phạm vi.</summary>
    private async Task<CustomerConsentSheetDTO> BuildSheetAsync(Customer customer, CancellationToken ct)
    {
        var sheet = new CustomerConsentSheetDTO
        {
            CustomerId = customer.Id,
            CustomerName = CustomerRules.ListName(customer.IsAnonymized, customer.MergedIntoId, customer.FullName, null),
        };
        // [Guard] Khách ẩn danh / đã gộp: hộp không có kênh nào (R-03-04-8).
        if (CustomerRules.IsReadOnly(customer))
        {
            sheet.IsReadOnly = true;
            sheet.ReadOnlyReason = customer.MergedIntoId is null ? ConsentAnonymizedMessage : ConsentMergedMessage;
            return sheet;
        }

        var rows = await _consents.GetAllAsync(x => x.CustomerId == customer.Id, ct);
        var names = await UserNamesAsync(rows.Select(x => x.UpdatedUser ?? x.CreatedUser), ct);
        foreach (var channel in _consentChannels)
        {
            var row = rows.FirstOrDefault(x => x.Channel == channel);
            int? changedUser = row == null ? null : row.UpdatedUser ?? row.CreatedUser;
            sheet.Channels.Add(new CustomerConsentDTO
            {
                Channel = channel,
                ChannelName = channel.ToDisplayName(),
                IsAllowed = row?.IsAllowed ?? false,
                ConsentSource = row?.ConsentSource,
                ConsentSourceName = row?.ConsentSource?.ToDisplayName(),
                ChangedUser = changedUser,
                ChangedUserName = changedUser switch { null => null, 0 => "Hệ thống", { } id => names.GetValueOrDefault(id) },
                ChangedDate = row == null ? null : row.UpdatedDate ?? row.CreatedDate,
                IsDefaultRow = row?.UpdatedDate == null,
            });
        }
        return sheet;
    }

    /// <summary>
    /// Hàm làm gì: ô tick của form thêm khách — gọi CMD-09 HAI lần (Email rồi SMS), mỗi lệnh một <c>RequestId</c> và một giao dịch riêng; lỗi lệnh này không chặn lệnh kia (R-03-03-28, R-03-04-19). Trả về: kênh CHƯA ghi được.
    /// </summary>
    private async Task<List<ENotificationChannel>> GrantFormConsentsAsync(int hotelId, int customerId, CancellationToken ct)
    {
        var failed = new List<ENotificationChannel>();
        foreach (var channel in _consentChannels)
        {
            var result = await _commands.GrantConsentAsync(new GrantCustomerConsentCommand
            {
                HotelId = hotelId,
                CustomerId = customerId,
                Channel = channel,
                IsAllowed = true,
                ConsentSource = EConsentSource.GuestForm,
                RequestId = Guid.NewGuid().ToString("N"),
            }, ct);
            if (!result.Status)
            {
                _logger.LogWarning("Chưa ghi được đồng ý kênh {Channel} cho khách {CustomerId} vừa thêm.", channel, customerId);
                failed.Add(channel);
            }
        }
        return failed;
    }

    /// <summary>Hàm làm gì: câu «Đã thêm khách; chưa ghi được đồng ý …» (R-03-03-29).</summary>
    private static string ConsentFailedMessage(List<ENotificationChannel> failed)
        => $"Đã thêm khách; chưa ghi được đồng ý nhận thông báo qua {string.Join(" và ", failed.Select(x => x.ToDisplayName()))}, hãy bật ở hộp thoại Đồng ý nhận thông báo";
}
