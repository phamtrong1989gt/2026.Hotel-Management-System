using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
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
/// Dịch vụ tham số giá giờ của khách sạn đang mở (F-04-02, CF-18): mỗi khách sạn tối đa MỘT dòng (R-04-02-30), chỉ tạo hoặc cập nhật. Repository có phạm vi khách sạn nên đọc / ghi đúng dòng của khách sạn đang mở (R-04-02-1).
/// Phần ghi ở tệp này; cảnh báo mềm sau lưu ở <c>TicketPriceHourSettingService.Warnings.cs</c>.
/// </summary>
public partial class TicketPriceHourSettingService : ITicketPriceHourSettingService
{
    /// <summary>Tên đối tượng nhật ký = tên controller; Id 0 vì dòng tham số không thuộc tiêu đề nào (hiện ở Lịch sử của danh sách, không lẫn vào lịch sử một tiêu đề). [AI-PROPOSED]</summary>
    private const string LogObjectName = "TicketPriceForHour";

    private readonly ILogger _logger;
    private readonly ITicketPriceHourSettingRepository _repository;
    private readonly ITicketPriceForHourRepository _headerRepository;
    private readonly ITicketPriceForHourItemRepository _itemRepository;
    private readonly ITicketPriceEALCheckInRepository _ealRepository;
    private readonly ITicketPriceEALCheckInItemRepository _ealItemRepository;
    private readonly ITicketPriceForDayRepository _dayRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IHotelContext _hotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với log kỹ thuật, repository tham số, các repository chỉ đọc để tính cảnh báo (tiêu đề / mốc giá giờ, tiêu đề / mốc phụ phí, giá ngày, loại phòng, nhóm), cổng sự kiện, nhật ký, người dùng, giao dịch.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository tham số (có phạm vi).</param>
    /// <param name="headerRepository">Tiêu đề giá giờ.</param>
    /// <param name="itemRepository">Mốc giá giờ.</param>
    /// <param name="ealRepository">Tiêu đề phụ phí (chỉ đọc).</param>
    /// <param name="ealItemRepository">Mốc phụ phí (chỉ đọc).</param>
    /// <param name="dayRepository">Giá ngày (chỉ đọc).</param>
    /// <param name="roomTypeRepository">Loại phòng (chỉ đọc).</param>
    /// <param name="partnerGroupRepository">Nhóm nguồn khách (chỉ đọc).</param>
    /// <param name="events">Cổng phát sự kiện.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public TicketPriceHourSettingService(
        ILogger<TicketPriceHourSettingService> logger,
        ITicketPriceHourSettingRepository repository,
        ITicketPriceForHourRepository headerRepository,
        ITicketPriceForHourItemRepository itemRepository,
        ITicketPriceEALCheckInRepository ealRepository,
        ITicketPriceEALCheckInItemRepository ealItemRepository,
        ITicketPriceForDayRepository dayRepository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IEventPublisher events,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IHotelContext hotelContext)
    {
        _logger = logger;
        _repository = repository;
        _headerRepository = headerRepository;
        _itemRepository = itemRepository;
        _ealRepository = ealRepository;
        _ealItemRepository = ealItemRepository;
        _dayRepository = dayRepository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _events = events;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chưa có dòng ⇒ cách chọn 0, số giờ trống, <c>IsDefault = true</c> (R-04-02-30). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<TicketPriceHourSettingDTO>> GetAsync(CancellationToken ct = default)
    {
        try
        {
            var setting = await _repository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
            var dto = ToDto(setting);
            dto.HotelId = setting?.HotelId ?? await _hotelContext.GetHotelIdAsync(ct);   // khách sạn của hộp LÚC MỞ — giao diện gửi lại khi lưu (A-142)
            return APIResponseWith<TicketPriceHourSettingDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceHourSettingDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá trị (R-04-02-31) → trong giao dịch: chưa có dòng ⇒ tạo (kể cả khi bằng mặc định — R-04-02-30); đã có và đổi ⇒ cập nhật; không đổi ⇒ không ghi, không nhật ký, không EV-22.
    /// Hai người tạo cùng lúc (chỉ mục duy nhất theo khách sạn) hoặc deadlock ⇒ rollback + câu «hãy tải lại». Cảnh báo mềm tính SAU khi ghi (R-04-02-33), không chặn: tính lỗi thì vẫn báo lưu thành công, không kèm cảnh báo.
    /// [Side-effect] INSERT / UPDATE một dòng + nhật ký từng trường (R-04-02-42) + EV-22 để trống loại phòng và nhóm (R-04-02-41) trong cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<TicketPriceHourSettingDTO>> SaveAsync(SaveTicketPriceHourSettingCommand command, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Miền giá trị (đường gọi trực tiếp dịch vụ; đường API đã chặn bởi bộ kiểm của lệnh) — R-04-02-31.
            if (command.HourTierMode is not { } mode || !Enum.IsDefined(mode))
                return Fail(TicketPriceForHourRules.MsgTierModeInvalid, nameof(command.HourTierMode));
            var afterHours = command.HourToDayAfterHours;
            if (afterHours is < TicketPriceForHourRules.MinToDayAfterHours or > TicketPriceForHourRules.MaxToDayAfterHours)
                return Fail(TicketPriceForHourRules.MsgToDayHoursInvalid, nameof(command.HourToDayAfterHours));

            // [Guard] Khách sạn của hộp BẮT BUỘC (A-143): thiếu (đường gọi trực tiếp dịch vụ / bản giao diện cũ trong bộ nhớ đệm) ⇒ TỪ CHỐI. Không còn nhánh «bỏ qua chốt»: hộp mở lúc khách sạn A CHƯA có dòng (mốc trống) sẽ INSERT nhầm sang khách sạn B.
            if (command.HotelId is not { } openedHotel)
                return Fail(TicketPriceForHourRules.MsgSettingHotelMissing, nameof(command.HotelId));
            // [Guard] Khách sạn của hộp ≠ khách sạn đang làm việc (người dùng đổi vai trò / khách sạn khi hộp đang mở) ⇒ TỪ CHỐI, không ghi tham số của khách sạn khác (A-142(4) — Dev chốt; chốt thứ hai ở máy chủ sau chặn hotelChanged ở giao diện).
            // HotelId chỉ để ĐỐI CHIẾU; phạm vi ghi vẫn là khách sạn đang làm việc (A-83).
            if (openedHotel != await _hotelContext.RequireHotelIdAsync(ct))
                return Fail(TicketPriceForHourRules.MsgSettingHotelChanged, nameof(command.HotelId));

            TicketPriceHourSetting? saved = null;
            var stale = false;
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var existing = await _repository.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
                // [Guard] Khoá lạc quan (A-142): đã có dòng mà hộp mở lúc CHƯA có (mốc trống) hoặc mốc lệch (người khác vừa lưu) ⇒ ERR-STATE, KHÔNG ghi đè (thay «người ghi sau thắng»).
                // Chưa có dòng ⇒ thêm mới; hai người cùng thêm lần đầu ⇒ chỉ mục duy nhất HotelId chặn người sau (câu R-04-02-34).
                if (existing != null && (command.ExpectedUpdatedDate is not { } expected || !CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, expected)))
                {
                    stale = true;
                    return;
                }
                if (existing == null)
                {
                    saved = new TicketPriceHourSetting { HourTierMode = mode, HourToDayAfterHours = afterHours, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
                    await _repository.AddAsync(saved, ct);
                    await _repository.SaveChangesAsync(ct);
                    await WriteLogAsync(TicketPriceForHourChangeLog.SettingCreated(saved));
                    await PublishPriceChangedAsync(saved.HotelId, ct);
                    return;
                }

                saved = existing;
                var lines = TicketPriceForHourChangeLog.SettingChanged(existing, mode, afterHours);
                if (lines.Count == 0)
                    return;

                existing.HourTierMode = mode;
                existing.HourToDayAfterHours = afterHours;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc KHÔNG lùi (A-141)
                existing.UpdatedUser = _currentUser.UserId;
                _repository.Update(existing);
                await WriteLogAsync(lines);
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(existing.HotelId, ct);
            }, cancellationToken: ct);

            if (stale)
                return APIResponseWith<TicketPriceHourSettingDTO>.WithMessage(false, TicketPriceForHourRules.MsgSettingConflict, CatalogEditStamp.Field);

            var dto = ToDto(saved);
            dto.Warnings = await TryBuildWarningsAsync(saved!, ct);
            return APIResponseWith<TicketPriceHourSettingDTO>.StatusOk(dto);
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (TicketPriceHourSettingConfiguration — A-142): người khác lưu giữa lúc nạp và lúc ghi ⇒ ERR-STATE, giao diện nạp lại.
            _logger.LogInformation("Tham số giá giờ đổi khi đang lưu — trả ERR-STATE.");
            return APIResponseWith<TicketPriceHourSettingDTO>.WithMessage(false, TicketPriceForHourRules.MsgSettingConflict, CatalogEditStamp.Field);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && RatePriceRules.IsWriteConflict(ex))
        {
            _logger.LogInformation("Xung đột khi lưu tham số giá giờ — huỷ giao dịch.");
            return Fail(TicketPriceForHourRules.MsgSettingConflict);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceHourSettingDTO>(ex); }
    }

    /// <summary>Hàm làm gì: dòng tham số (hoặc chưa có) → DTO. Tham số: <paramref name="setting"/>. Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="setting">Dòng đã lưu hoặc <c>null</c>.</param>
    /// <returns>DTO.</returns>
    private static TicketPriceHourSettingDTO ToDto(TicketPriceHourSetting? setting) => new()
    {
        HourTierMode = setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow,
        HourToDayAfterHours = setting?.HourToDayAfterHours,
        IsDefault = setting is null,
        HotelId = setting?.HotelId,
        CreatedDate = setting?.CreatedDate,
        UpdatedDate = setting?.UpdatedDate,
    };

    /// <summary>Hàm làm gì: dựng phản hồi lỗi kèm khoá trường (nếu có). Tham số: <paramref name="message"/>, <paramref name="field"/>. Trả về: phản hồi lỗi. Tác dụng phụ: không.</summary>
    /// <param name="message">Câu báo.</param>
    /// <param name="field">Tên trường.</param>
    /// <returns>Phản hồi lỗi.</returns>
    private static APIResponse<TicketPriceHourSettingDTO> Fail(string message, string? field = null)
        => field is null
            ? APIResponseWith<TicketPriceHourSettingDTO>.WithMessage(false, message)
            : APIResponseWith<TicketPriceHourSettingDTO>.WithMessage(false, message, field);

    /// <summary>Hàm làm gì: ghi các dòng nhật ký của tham số (R-04-02-42; khách sạn của dòng là khách sạn của vai trò). Tham số: <paramref name="lines"/>. Trả về: tác vụ. Tác dụng phụ: ghi adm.Log.</summary>
    /// <param name="lines">Các dòng.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private async Task WriteLogAsync(IEnumerable<string> lines)
    {
        foreach (var line in lines)
            await _logService.AddLogAsync(LogObjectName, 0, line);
    }

    /// <summary>Hàm làm gì: phát EV-22 khi sửa tham số — bộ giá Hour, loại phòng và nhóm để trống nghĩa là mọi cặp của khách sạn (R-04-02-41), gọi trong giao dịch ghi. Tham số: <paramref name="hotelId"/>, <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: bên nhận chạy đồng bộ.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private Task PublishPriceChangedAsync(int hotelId, CancellationToken ct)
        => _events.PublishAsync(new RatePriceChangedEvent(hotelId, RatePriceChangedEvent.Hour, [], null, null, null), ct);
}
