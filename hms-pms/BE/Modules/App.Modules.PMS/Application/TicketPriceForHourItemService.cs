using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của mốc giờ giá theo giờ (F-04-02). Bảng mốc KHÔNG có <c>HotelId</c>: MỌI hàm nạp tiêu đề cha bằng truy vấn theo ĐIỀU KIỆN trên repository có phạm vi — tiêu đề khách sạn khác, hoặc mốc không thuộc tiêu đề đã nêu, coi như không tìm thấy (R-04-02-20).
/// Mỗi lần ghi: một giao dịch gồm mốc + nhật ký từng trường dưới tiêu đề cha + EV-22 (R-04-02-41/42). Mọi lần ghi mốc đặt <c>IsNET = true</c> (R-04-02-19).
/// </summary>
public class TicketPriceForHourItemService : ITicketPriceForHourItemService
{
    /// <summary>Tên đối tượng nhật ký của mốc = tên controller, để nút Lịch sử của module thấy cả dòng của mốc dưới Id tiêu đề.</summary>
    private const string LogObjectName = "TicketPriceForHour";

    /// <summary>Cỡ trang mặc định (lớn hơn tối đa 25 mốc — R-04-02-26).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa.</summary>
    private const int MaxPageSize = 100;

    private readonly ILogger _logger;
    private readonly ITicketPriceForHourItemRepository _repository;
    private readonly ITicketPriceForHourRepository _headerRepository;
    private readonly ITicketPriceForHourReferenceCounter _referenceCounter;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ mốc với log kỹ thuật, repository mốc, repository tiêu đề có phạm vi, bộ đếm DC-12, cổng sự kiện, nhật ký, phản hồi, ánh xạ và giao dịch. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository mốc.</param>
    /// <param name="headerRepository">Repository tiêu đề (có phạm vi khách sạn).</param>
    /// <param name="referenceCounter">Hàm đếm tham chiếu DC-12.</param>
    /// <param name="events">Cổng phát sự kiện.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="response">Bộ dựng phản hồi phân trang.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public TicketPriceForHourItemService(
        ILogger<TicketPriceForHourItemService> logger,
        ITicketPriceForHourItemRepository repository,
        ITicketPriceForHourRepository headerRepository,
        ITicketPriceForHourReferenceCounter referenceCounter,
        IEventPublisher events,
        ILogService logService,
        IResponseService response,
        IMapper mapper,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _headerRepository = headerRepository;
        _referenceCounter = referenceCounter;
        _events = events;
        _logService = logService;
        _response = response;
        _mapper = mapper;
        _transaction = transaction;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <inheritdoc />
    /// <remarks>[Rule] Kiểm tiêu đề cha trước; lọc đúng tiêu đề; sắp Giờ tăng dần (chỉ nhận thêm sắp theo Id) (R-04-02-26). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<TicketPriceForHourItemDTO>>> SearchPagedAsync(TicketPriceForHourItemSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.TicketPriceForHourId is not { } headerId || await FindHeaderAsync(headerId, ct) == null)
                return APIResponseWith<List<TicketPriceForHourItemDTO>>.WithMessage(false, ResponseMessages.NotFound);

            var byId = string.Equals(command.SortBy, "Id", StringComparison.OrdinalIgnoreCase);
            var descending = !string.IsNullOrWhiteSpace(command.SortBy) && !ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize),
                x => x.TicketPriceForHourId == headerId,
                q => byId
                    ? (descending ? q.OrderByDescending(x => x.Id) : q.OrderBy(x => x.Id))
                    : (descending ? q.OrderByDescending(x => x.Hour) : q.OrderBy(x => x.Hour)),
                cancellationToken: ct);
            return await _response.WithSearchPaged<TicketPriceForHourItem, TicketPriceForHourItemDTO>(data);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<TicketPriceForHourItemDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<TicketPriceForHourItemDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var item = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn mốc, hoặc tiêu đề cha không thuộc khách sạn đang mở ⇒ cùng một câu «không tồn tại» (R-04-02-20).
            if (item == null || await FindHeaderAsync(item.TicketPriceForHourId, ct) == null)
                return Fail(ResponseMessages.NotFound);

            return APIResponseWith<TicketPriceForHourItemDTO>.StatusOk(_mapper.Map<TicketPriceForHourItemDTO>(item));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourItemDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá trị (giờ 0..24, đủ bảy giá nguyên đồng — R-04-02-14/16/17) → trong giao dịch: tiêu đề cha thuộc khách sạn đang mở (R-04-02-20) → giờ chưa dùng (R-04-02-15; chỉ mục duy nhất là trọng tài khi hai người thêm cùng lúc) → ghi → đọc LẠI tiêu đề cha: bị xoá giữa chừng thì huỷ giao dịch (không có khoá ngoại vật lý nên không để mốc mồ côi).
    /// <c>IsNET = true</c> (R-04-02-19). Cảnh báo giá bất thường là việc của giao diện, máy chủ không chặn (R-04-02-18).
    /// </remarks>
    public async Task<APIResponse<TicketPriceForHourItemDTO>> Create(CreateTicketPriceForHourItemCommand model, CancellationToken ct = default)
    {
        var headerGone = false;
        try
        {
            if (TicketPriceForHourRules.ValidateItem(model) is { } invalid)
                return Fail(invalid.Message, invalid.Field);

            var item = new TicketPriceForHourItem { TicketPriceForHourId = model.TicketPriceForHourId.GetValueOrDefault() };
            Apply(item, model);

            var failure = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceForHourItemDTO>?>(async () =>
            {
                if (await FindHeaderAsync(item.TicketPriceForHourId, ct) == null)
                    return Fail(ResponseMessages.NotFound);
                if (await IsHourTakenAsync(item, ct))
                    return Fail(TicketPriceForHourRules.MsgDuplicateHour, nameof(model.Hour));

                await _repository.AddAsync(item, ct);
                await _repository.SaveChangesAsync(ct);

                var header = await FindHeaderAsync(item.TicketPriceForHourId, ct);
                if (header == null)
                {
                    headerGone = true;
                    throw new InvalidOperationException("Tiêu đề cha bị xoá khi đang thêm mốc");   // rollback mốc vừa thêm
                }

                await WriteLogAsync(item, TicketPriceForHourChangeLog.ItemCreated(item));
                await PublishPriceChangedAsync(header, ct);
                return null;
            }, cancellationToken: ct);

            return failure ?? APIResponseWith<TicketPriceForHourItemDTO>.StatusOk(_mapper.Map<TicketPriceForHourItemDTO>(item));
        }
        catch (InvalidOperationException) when (headerGone)
        {
            _logger.LogInformation("Tiêu đề giá giờ {HeaderId} bị xoá khi đang thêm mốc — huỷ giao dịch.", model.TicketPriceForHourId);
            return Fail(ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(TicketPriceForHourRules.MsgDuplicateHour, nameof(model.Hour));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (thêm mốc giá giờ tranh khoá với lượt ghi mốc / xoá tiêu đề khác): SQL Server ĐÃ rollback cả giao dịch ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi thêm mốc giá giờ — giao dịch đã huỷ, báo người dùng thử lại.");
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourItemDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá trị → trong giao dịch: mốc còn và thuộc đúng tiêu đề đã nêu, tiêu đề thuộc khách sạn đang mở (R-04-02-20) → giờ chưa dùng (loại trừ chính mốc, R-04-02-15) → không đổi gì (kể cả NET đã true) ⇒ không ghi, không nhật ký, không EV-22; mốc nạp ngoài có NET trống thì lần lưu này đặt true (R-04-02-19).
    /// </remarks>
    public async Task<APIResponse<TicketPriceForHourItemDTO>> Edit(EditTicketPriceForHourItemCommand model, CancellationToken ct = default)
    {
        try
        {
            if (TicketPriceForHourRules.ValidateItem(model) is { } invalid)
                return Fail(invalid.Message, invalid.Field);

            TicketPriceForHourItem? saved = null;
            var failure = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceForHourItemDTO>?>(async () =>
            {
                var item = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);
                if (item == null || item.TicketPriceForHourId != model.TicketPriceForHourId)
                    return Fail(ResponseMessages.NotFound);
                var header = await FindHeaderAsync(item.TicketPriceForHourId, ct);
                if (header == null)
                    return Fail(ResponseMessages.NotFound);
                var candidate = new TicketPriceForHourItem { Id = item.Id, TicketPriceForHourId = item.TicketPriceForHourId, Hour = model.Hour.GetValueOrDefault() };
                if (await IsHourTakenAsync(candidate, ct))
                    return Fail(TicketPriceForHourRules.MsgDuplicateHour, nameof(model.Hour));

                // [Guard] Khoá lạc quan của mốc (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): thiếu bản chụp lúc mở / giờ hoặc một trong bảy giá đã bị người khác đổi ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại mốc.
                if (model.Expected is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!RatePriceRules.SameTier(model.Expected, item.Hour, item.PriceMonday, item.PriceTuesday, item.PriceWednesday, item.PriceThursday, item.PriceFriday, item.PriceSaturday, item.PriceSunday))
                    return CatalogEditStamp.StateChanged<TicketPriceForHourItemDTO>();

                saved = item;
                var lines = TicketPriceForHourChangeLog.ItemChanged(item, model);
                if (lines.Count == 0)
                    return null;

                Apply(item, model);
                _repository.Update(item);
                await WriteLogAsync(item, lines);
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(header, ct);
                return null;
            }, cancellationToken: ct);

            return failure ?? APIResponseWith<TicketPriceForHourItemDTO>.StatusOk(_mapper.Map<TicketPriceForHourItemDTO>(saved!));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Giờ + bảy giá là concurrency token (cấu hình EF của bảng mốc — A-142): người khác đổi / xoá mốc giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ ERR-STATE (giao diện nạp lại; đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            _logger.LogInformation("Mốc {ItemId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<TicketPriceForHourItemDTO>();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(TicketPriceForHourRules.MsgDuplicateHour, nameof(model.Hour));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (sửa mốc giá giờ tranh khoá với lượt ghi mốc / xoá tiêu đề khác): SQL Server ĐÃ rollback cả giao dịch ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi sửa mốc giá giờ — giao dịch đã huỷ, báo người dùng thử lại.");
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourItemDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Không bị chặn bởi giá, kể cả mốc cuối của tiêu đề đang bật (R-04-02-23); gọi hàm đếm DC-12 trước khi xoá, trong cùng giao dịch (R-04-02-22). Mốc của khách sạn khác ⇒ "Dữ liệu không tồn tại".
    /// </remarks>
    public async Task<APIResponse<TicketPriceForHourItemDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            TicketPriceForHourItem? deleted = null;
            var failure = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceForHourItemDTO>?>(async () =>
            {
                var item = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
                if (item == null)
                    return Fail(ResponseMessages.NotFound);
                var header = await FindHeaderAsync(item.TicketPriceForHourId, ct);
                if (header == null)
                    return Fail(ResponseMessages.NotFound);
                var references = await _referenceCounter.CountItemAsync(item.Id, ct);
                if (references.Sum(x => x.Count) > 0)
                    return Fail(TicketPriceForHourRules.InUseMessage(references));

                deleted = item;
                _repository.Delete(item);
                await WriteLogAsync(item, TicketPriceForHourChangeLog.ItemDeleted(item));
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(header, ct);
                return null;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; trước là RepeatableRead mặc định): đếm tham chiếu + xoá giữ khoá khoảng tới khi commit

            return failure ?? APIResponseWith<TicketPriceForHourItemDTO>.StatusOk(_mapper.Map<TicketPriceForHourItemDTO>(deleted!));
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng (giờ + bảy giá là concurrency token — A-142): hàng CÒN ⇒ người khác vừa sửa ⇒ ERR-STATE như nhánh Sửa; hàng MẤT ⇒ «Dữ liệu không tồn tại» (A-143 — Dev chốt theo đề xuất reviewer 2026-12-03).
            if (await ItemStillExistsAsync(id, ct))
            {
                _logger.LogInformation("Mốc {ItemId} đã đổi khi xoá — trả ERR-STATE.", id);
                return CatalogEditStamp.StateChanged<TicketPriceForHourItemDTO>();
            }
            _logger.LogInformation("Mốc {ItemId} không còn khi xoá (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id);
            return Fail(ResponseMessages.NotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (xoá mốc giá giờ tranh khoá với lượt ghi mốc / xoá tiêu đề khác): SQL Server ĐÃ rollback cả giao dịch ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi xoá mốc giá giờ — giao dịch đã huỷ, báo người dùng thử lại.");
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourItemDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>Hàm làm gì: mốc giá giờ còn trong CSDL không (đọc không theo dõi, sau lỗi đồng thời khi xoá). Tham số: <paramref name="id"/>, <paramref name="ct"/>. Trả về: true khi còn; không đọc được ⇒ coi là còn (khuôn RoomService). Tác dụng phụ: không.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Huỷ yêu cầu.</param>
    /// <returns>true khi mốc còn.</returns>
    private async Task<bool> ItemStillExistsAsync(int id, CancellationToken ct)
    {
        try { return (await _repository.SearchAsync(x => x.Id == id, select: x => x.Id, cancellationToken: ct)).Count > 0; }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không kiểm được mốc {ItemId} còn hay không sau lỗi đồng thời — coi là còn.", id);
            return true;
        }
    }

    /// <summary>Hàm làm gì: dựng phản hồi lỗi kèm khoá trường (nếu có). Tham số: <paramref name="message"/>, <paramref name="field"/>. Trả về: phản hồi lỗi. Tác dụng phụ: không.</summary>
    /// <param name="message">Câu báo.</param>
    /// <param name="field">Tên trường.</param>
    /// <returns>Phản hồi lỗi.</returns>
    private static APIResponse<TicketPriceForHourItemDTO> Fail(string message, string? field = null)
        => field is null
            ? APIResponseWith<TicketPriceForHourItemDTO>.WithMessage(false, message)
            : APIResponseWith<TicketPriceForHourItemDTO>.WithMessage(false, message, field);

    /// <summary>Hàm làm gì: chép giờ + bảy giá của lệnh ĐÃ KIỂM lên mốc và đặt cờ NET (R-04-02-19). Tham số: <paramref name="item"/>, <paramref name="command"/>. Trả về: không. Tác dụng phụ: đổi đối tượng trong bộ nhớ.</summary>
    /// <param name="item">Mốc đích.</param>
    /// <param name="command">Lệnh nguồn.</param>
    private static void Apply(TicketPriceForHourItem item, TicketPriceForHourItemCommandBase command)
    {
        item.Hour = command.Hour!.Value;
        item.PriceMonday = command.PriceMonday!.Value;
        item.PriceTuesday = command.PriceTuesday!.Value;
        item.PriceWednesday = command.PriceWednesday!.Value;
        item.PriceThursday = command.PriceThursday!.Value;
        item.PriceFriday = command.PriceFriday!.Value;
        item.PriceSaturday = command.PriceSaturday!.Value;
        item.PriceSunday = command.PriceSunday!.Value;
        item.IsNET = true;
    }

    /// <summary>
    /// Hàm làm gì: nạp tiêu đề cha bằng truy vấn theo ĐIỀU KIỆN trên repository có phạm vi (khách sạn khác ⇒ không thấy, không 403 — R-04-02-20). Tham số: <paramref name="headerId"/>, <paramref name="ct"/>. Trả về: tiêu đề hoặc <c>null</c>. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="headerId">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề cha.</returns>
    private Task<TicketPriceForHour?> FindHeaderAsync(int headerId, CancellationToken ct)
        => _headerRepository.FirstOrDefaultAsync(x => x.Id == headerId, cancellationToken: ct);

    /// <summary>Hàm làm gì: kiểm giờ đã dùng trong cùng tiêu đề, loại trừ chính mốc (R-04-02-15). Tham số: <paramref name="item"/> — mốc dự kiến; <paramref name="ct"/>. Trả về: true khi trùng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="item">Mốc dự kiến.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có trùng hay không.</returns>
    private Task<bool> IsHourTakenAsync(TicketPriceForHourItem item, CancellationToken ct)
        => _repository.AnyAsync(x => x.TicketPriceForHourId == item.TicketPriceForHourId && x.Hour == item.Hour && x.Id != item.Id, ct);

    /// <summary>Hàm làm gì: ghi các dòng nhật ký của một mốc DƯỚI TIÊU ĐỀ CHA (R-04-02-42; khách sạn của dòng là khách sạn của vai trò = của tiêu đề). Tham số: <paramref name="item"/>, <paramref name="lines"/>. Trả về: tác vụ. Tác dụng phụ: ghi adm.Log.</summary>
    /// <param name="item">Mốc.</param>
    /// <param name="lines">Các dòng.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private async Task WriteLogAsync(TicketPriceForHourItem item, IEnumerable<string> lines)
    {
        foreach (var line in lines)
            await _logService.AddLogAsync(LogObjectName, item.TicketPriceForHourId, line);
    }

    /// <summary>Hàm làm gì: phát EV-22 với loại phòng + nhóm của tiêu đề cha (R-04-02-41), gọi trong giao dịch ghi. Tham số: <paramref name="header"/>, <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: bên nhận chạy đồng bộ.</summary>
    /// <param name="header">Tiêu đề cha.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private Task PublishPriceChangedAsync(TicketPriceForHour header, CancellationToken ct)
        => _events.PublishAsync(new RatePriceChangedEvent(header.HotelId, RatePriceChangedEvent.Hour, [header.RoomTypeId], header.PartnerGroupId, null, null), ct);
}
