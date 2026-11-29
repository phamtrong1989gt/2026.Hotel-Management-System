using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationSettingService"/> (F-14-03). Mọi đọc / ghi đi qua repository CÓ PHẠM VI khách sạn (H1). Chức năng chỉ ghi <c>NotificationHotelSetting</c> + nhật ký;
/// <c>NotificationRule</c> và <c>NotificationLog</c> CHỈ ĐỌC để dựng cảnh báo, không che địa chỉ nào (F-14-04). F-14-03 không đặt <c>RequestId</c> hay khoá lạc quan.
/// </summary>
public class NotificationSettingService : INotificationSettingService
{
    private const string MsgNotFound = "Dữ liệu không tồn tại";
    private const string MsgConflict = "Tham số vừa được người khác lưu, vui lòng tải lại rồi lưu lại.";

    private readonly ILogger _logger;
    private readonly INotificationHotelSettingRepository _repository;
    private readonly INotificationRuleRepository _rules;
    private readonly INotificationLogRepository _notificationLogs;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Tham số: repository tham số / quy tắc / nhật ký gửi / khách sạn, ngữ cảnh khách sạn, nhật ký, người dùng, giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log.</param>
    /// <param name="repository">Tham số gửi thông báo (theo khách sạn).</param>
    /// <param name="rules">Quy tắc thông báo (chỉ đọc).</param>
    /// <param name="notificationLogs">Nhật ký gửi (chỉ đọc).</param>
    /// <param name="hotels">Khách sạn (chỉ đọc).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public NotificationSettingService(
        ILogger<NotificationSettingService> logger,
        INotificationHotelSettingRepository repository,
        INotificationRuleRepository rules,
        INotificationLogRepository notificationLogs,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _rules = rules;
        _notificationLogs = notificationLogs;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationSettingDTO>> GetSettingAsync(CancellationToken ct = default)
    {
        try
        {
            var hotel = await LoadHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<NotificationSettingDTO>.WithMessage(false, MsgNotFound);

            var row = await _repository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
            return APIResponseWith<NotificationSettingDTO>.StatusOk(ToDto(row, hotel));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationSettingDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: khách sạn còn → khoảng từng ô → kiểm chéo chặn → cảnh báo cần xác nhận (còn cảnh báo chưa có cờ ⇒ trả MỌI cảnh báo đang áp, KHÔNG ghi) → giao dịch.
    /// Trong giao dịch, điều kiện «hạ hạn lưu» kiểm LẠI trên hàng vừa đọc: người khác nâng hạn xen giữa làm lệnh trở thành hạ hạn chưa xác nhận thì cũng không ghi (R-14-03-26).
    /// Chưa có hàng ⇒ tạo; có hàng mà không tham số nào đổi ⇒ không ghi. Hai lệnh đồng thời (vỡ chỉ mục duy nhất / deadlock / hàng bị đổi hoặc xoá giữa lúc nạp và lúc lưu) ⇒ báo người dùng tải lại.
    /// Kiểm lại trong giao dịch chặn ghi mà tính lại không còn gì cần xác nhận (hạn vừa đổi lần nữa) ⇒ cũng báo tải lại, không trả «cần xác nhận» rỗng.
    /// </remarks>
    public async Task<APIResponse<NotificationSettingSaveResultDTO>> Edit(EditNotificationSettingCommand model, CancellationToken ct = default)
    {
        try
        {
            var hotel = await LoadHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<NotificationSettingSaveResultDTO>.WithMessage(false, MsgNotFound);

            var invalid = NotificationSettingRules.Validate(model, out var values);
            if (invalid is not null)
                return APIResponseWith<NotificationSettingSaveResultDTO>.WithMessage(false, invalid.Message, invalid.Field);

            if (NotificationSettingRules.ExceedsRetryWindow(values))
                return Rejected(NotificationSettingRules.MsgRetryWindowExceeded, new NotificationSettingSaveResultDTO { ResultCode = NotificationSettingSaveResultDTO.CodeRetryWindowExceeded });

            var warnings = await EvaluateWarningsAsync(values, ct);
            if (warnings.Any(warning => !IsConfirmed(model, warning.Code)))
                return ConfirmRequired(warnings);

            var saved = await _transaction.ExecuteInTransactionAsync(
                () => SaveRowAsync(values, model.ConfirmAddressRetention == true, hotel, ct), cancellationToken: ct);
            if (saved is null)
            {
                var again = await EvaluateWarningsAsync(values, ct);
                return again.Any(warning => !IsConfirmed(model, warning.Code))
                    ? ConfirmRequired(again)
                    : APIResponseWith<NotificationSettingSaveResultDTO>.WithMessage(false, MsgConflict);
            }

            return APIResponseWith<NotificationSettingSaveResultDTO>.StatusOk(new NotificationSettingSaveResultDTO { Item = saved });
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex)))
        {
            _logger.LogInformation("Xung đột khi lưu tham số gửi thông báo — huỷ giao dịch, yêu cầu tải lại");
            return APIResponseWith<NotificationSettingSaveResultDTO>.WithMessage(false, MsgConflict);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationSettingSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: mọi cảnh báo đang áp cho bộ giá trị sắp lưu: chu kỳ quét lớn so với số phút nhắc nhỏ nhất của quy tắc loại phút đang bật (R-14-03-25) và hạ hạn lưu địa chỉ nhận so với giá trị đang áp, kèm số dòng sẽ bị che (R-14-03-26).
    /// Tham số: <paramref name="values"/> — giá trị sắp lưu; <paramref name="ct"/> — token huỷ. Trả về: danh sách (rỗng = không cần xác nhận). Tác dụng phụ: chỉ đọc (theo khách sạn của request).
    /// </summary>
    /// <param name="values">Giá trị sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cảnh báo.</returns>
    private async Task<List<NotificationSettingWarningDTO>> EvaluateWarningsAsync(NotificationSettingValues values, CancellationToken ct)
    {
        var warnings = new List<NotificationSettingWarningDTO>();

        var minuteRules = await _rules.GetAllAsync(x => x.IsActive && x.LeadOffset != null
            && (x.TriggerCode == NotificationTriggerCodes.CheckOutReminder || x.TriggerCode == NotificationTriggerCodes.HoldUntilAlert), ct);
        var tightest = minuteRules.OrderBy(x => x.LeadOffset).ThenBy(x => x.TriggerCode, StringComparer.Ordinal).FirstOrDefault();
        if (tightest?.LeadOffset is int leadOffset && NotificationSettingRules.IsScanTooSlow(values.ScanIntervalMinutes, leadOffset))
        {
            var triggerName = NotificationTriggerCodes.FromCode(tightest.TriggerCode).ToDisplayName();
            warnings.Add(new NotificationSettingWarningDTO
            {
                Code = NotificationSettingWarningDTO.CodeScanInterval,
                Message = NotificationSettingRules.ScanWarning(values.ScanIntervalMinutes, leadOffset, triggerName),
            });
        }

        var row = await _repository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var applied = row?.AddressRetentionDays ?? NotificationSettingDefaults.Values.AddressRetentionDays;
        if (values.AddressRetentionDays < applied)
        {
            var cutoff = AppClock.Now.AddDays(-values.AddressRetentionDays);
            var count = await _notificationLogs.CountAsync(
                x => !x.IsAddressMasked && x.RecipientAddress != null && x.RecipientAddress != "" && x.CreatedDate < cutoff, ct);
            warnings.Add(new NotificationSettingWarningDTO
            {
                Code = NotificationSettingWarningDTO.CodeAddressRetention,
                Message = NotificationSettingRules.RetentionWarning(count),
            });
        }

        return warnings;
    }

    /// <summary>
    /// Hàm làm gì: tạo hoặc cập nhật hàng tham số của khách sạn và ghi nhật ký (gộp một lần lưu) — chạy TRONG giao dịch của <see cref="Edit"/>. Tham số: <paramref name="values"/> — giá trị hợp lệ; <paramref name="retentionConfirmed"/> — đã xác nhận hạ hạn lưu; <paramref name="hotel"/> — khách sạn của vai trò; <paramref name="ct"/> — token huỷ.
    /// Trả về: tham số sau khi ghi; <c>null</c> khi lệnh là hạ hạn lưu chưa xác nhận (KHÔNG ghi gì). Tác dụng phụ: thêm / sửa tối đa MỘT hàng <c>NotificationHotelSetting</c> + các dòng <c>adm.Log</c>.
    /// </summary>
    /// <param name="values">Giá trị hợp lệ.</param>
    /// <param name="retentionConfirmed">Đã xác nhận hạ hạn lưu.</param>
    /// <param name="hotel">Khách sạn của vai trò.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số sau khi ghi hoặc null.</returns>
    private async Task<NotificationSettingDTO?> SaveRowAsync(NotificationSettingValues values, bool retentionConfirmed, Hotel hotel, CancellationToken ct)
    {
        var row = await _repository.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
        var before = row is null ? NotificationSettingDefaults.Values : NotificationSettingValues.From(row);
        if (values.AddressRetentionDays < before.AddressRetentionDays && !retentionConfirmed)
            return null;

        List<string> lines;
        if (row is null)
        {
            // HotelId do repository có phạm vi đóng dấu (A-83). Id chỉ có sau lần lưu đầu — nhật ký ghi sau, cùng giao dịch.
            row = new NotificationHotelSetting { CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
            values.ApplyTo(row);
            await _repository.AddAsync(row, ct);
            await _repository.SaveChangesAsync(ct);
            lines = NotificationSettingChangeLog.Created(values);
        }
        else
        {
            lines = NotificationSettingChangeLog.Changed(before, values);
            if (lines.Count == 0)
                return ToDto(row, hotel);

            values.ApplyTo(row);
            row.UpdatedDate = AppClock.Now;
            row.UpdatedUser = _currentUser.UserId;
            _repository.Update(row);
        }

        // Ghi GỘP một lần lưu, cùng giao dịch: mỗi tham số đổi một dòng. Tên đối tượng để trống ⇒ lõi lấy theo hàm của request như bản ghi theo Id số.
        var id = row.Id.ToString(CultureInfo.InvariantCulture);
        await _logService.AddLogsAsync(lines.Select(line => new LogLine(string.Empty, id, line)).ToList());
        await _repository.SaveChangesAsync(ct);

        return ToDto(row, hotel);
    }

    /// <summary>Hàm làm gì: khách sạn của vai trò (R-14-03-1). Tham số: <paramref name="ct"/> — token huỷ. Trả về: khách sạn hoặc <c>null</c> khi không còn. Tác dụng phụ: một lần đọc; đơn vị chưa gán khách sạn ⇒ ném (fail-closed).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn hoặc null.</returns>
    private async Task<Hotel?> LoadHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: người gọi đã gửi cờ xác nhận cho cảnh báo này chưa (cờ trống = chưa; mã cảnh báo lạ = chưa). Tham số: <paramref name="model"/> — lệnh; <paramref name="warningCode"/> — mã cảnh báo. Trả về: đã xác nhận hay chưa. Tác dụng phụ: không.</summary>
    /// <param name="model">Lệnh Lưu.</param>
    /// <param name="warningCode">Mã cảnh báo.</param>
    /// <returns>Đã xác nhận.</returns>
    private static bool IsConfirmed(EditNotificationSettingCommand model, string warningCode) => warningCode switch
    {
        NotificationSettingWarningDTO.CodeScanInterval => model.ConfirmScanInterval == true,
        NotificationSettingWarningDTO.CodeAddressRetention => model.ConfirmAddressRetention == true,
        _ => false,
    };

    /// <summary>Hàm làm gì: phản hồi «cần xác nhận» (chưa ghi) mang mọi cảnh báo, câu là các cảnh báo mỗi câu một dòng. Tham số: <paramref name="warnings"/> — cảnh báo đang áp. Trả về: phản hồi không thành công. Tác dụng phụ: không.</summary>
    /// <param name="warnings">Cảnh báo đang áp.</param>
    /// <returns>Phản hồi cần xác nhận.</returns>
    private static APIResponse<NotificationSettingSaveResultDTO> ConfirmRequired(List<NotificationSettingWarningDTO> warnings)
        => Rejected(
            string.Join(Environment.NewLine, warnings.Select(x => x.Message)),
            new NotificationSettingSaveResultDTO { ResultCode = NotificationSettingSaveResultDTO.CodeConfirmRequired, Warnings = warnings });

    /// <summary>Hàm làm gì: phản hồi không thành công nhưng vẫn mang dữ liệu kết quả (mã kết quả để giao diện phân nhánh). Tham số: <paramref name="message"/> — câu; <paramref name="result"/> — dữ liệu kết quả. Trả về: phản hồi. Tác dụng phụ: không.</summary>
    /// <param name="message">Câu hiện cho người dùng.</param>
    /// <param name="result">Dữ liệu kết quả.</param>
    /// <returns>Phản hồi không thành công.</returns>
    private static APIResponse<NotificationSettingSaveResultDTO> Rejected(string message, NotificationSettingSaveResultDTO result)
    {
        var response = APIResponseWith<NotificationSettingSaveResultDTO>.WithMessage(false, message);
        response.Data = result;
        return response;
    }

    /// <summary>Hàm làm gì: dựng DTO từ hàng đã lưu, hoặc từ mặc định khi chưa có hàng (R-14-03-21). Tham số: <paramref name="row"/> — hàng (null = chưa có); <paramref name="hotel"/> — khách sạn của vai trò. Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="row">Hàng tham số hoặc null.</param>
    /// <param name="hotel">Khách sạn của vai trò.</param>
    /// <returns>DTO tham số.</returns>
    private static NotificationSettingDTO ToDto(NotificationHotelSetting? row, Hotel hotel)
    {
        var dto = new NotificationSettingDTO
        {
            HotelId = hotel.Id,
            HotelName = hotel.Name,
            IsDefault = row is null,
            UpdatedDate = row?.UpdatedDate,
            UpdatedUser = row?.UpdatedUser,
        };
        Fill(dto, row is null ? NotificationSettingDefaults.Values : NotificationSettingValues.From(row));
        Fill(dto.Defaults, NotificationSettingDefaults.Values);
        return dto;
    }

    /// <summary>Hàm làm gì: chép chín giá trị sang DTO. Tham số: <paramref name="target"/> — đích; <paramref name="values"/> — nguồn. Trả về: không. Tác dụng phụ: sửa <paramref name="target"/>.</summary>
    /// <param name="target">DTO đích.</param>
    /// <param name="values">Bộ giá trị.</param>
    private static void Fill(NotificationSettingValuesDTO target, NotificationSettingValues values)
    {
        target.GroupThreshold = values.GroupThreshold;
        target.RetryCount = values.RetryCount;
        target.RetryIntervalMinutes = values.RetryIntervalMinutes;
        target.RetryWindowHours = values.RetryWindowHours;
        target.BatchWaitRetryCount = values.BatchWaitRetryCount;
        target.BatchWaitMinutes = values.BatchWaitMinutes;
        target.ScanIntervalMinutes = values.ScanIntervalMinutes;
        target.AddressRetentionDays = values.AddressRetentionDays;
        target.SendChannelOrderNotices = values.SendChannelOrderNotices;
    }
}
