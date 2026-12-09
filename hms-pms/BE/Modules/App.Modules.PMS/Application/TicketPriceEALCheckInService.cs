using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của tiêu đề phụ phí đến sớm / về muộn (MOD-04 · F-04-03) — dữ liệu THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò (R-04-03-1) nhờ repository có phạm vi; mốc (không có <c>HotelId</c>) chỉ chạm qua tiêu đề đã nạp có phạm vi (R-04-03-21).
/// KHÔNG tiêm <c>IPmsDbContext</c>, KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục.
/// <para>Phần ghi (tệp này): Create (IsActive luôn tắt), Edit (đổi Tên / Hoạt động; bật = tắt tiêu đề đang bật khác của bộ ba trong cùng giao dịch), Delete (chặn khi còn mốc / còn tham chiếu, đếm và xoá cùng giao dịch). Mỗi lần ghi đổi dữ liệu: nhật ký từng trường + EV-22 trong giao dịch.
/// Phần đọc: <c>TicketPriceEALCheckInService.Read.cs</c>; hàng loạt: <c>.Batch.cs</c>; hàm dùng chung: <c>.Helpers.cs</c>.</para>
/// </summary>
public partial class TicketPriceEALCheckInService : ITicketPriceEALCheckInService
{
    /// <summary>Cỡ trang mặc định (R-04-03-25).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (R-04-03-25).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — bằng cỡ trang tối đa (chỉ chọn trong trang hiện tại).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Số mục tối đa của một ô chọn.</summary>
    private const int MaxOptions = 20;

    /// <summary>Cột cho phép sắp xếp (model.yaml search.sortableFields); cột khác rơi về Id giảm dần.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Name", "IsActive", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly ITicketPriceEALCheckInRepository _repository;
    private readonly ITicketPriceEALCheckInItemRepository _itemRepository;
    private readonly ITicketPriceHourSettingRepository _hourSettingRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly ITicketPriceEALReferenceCounter _referenceCounter;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với log kỹ thuật, các repository (tiêu đề + tham số giờ + loại phòng + nhóm có phạm vi; mốc thường), bộ đếm DC-12, cổng sự kiện, nhật ký, ánh xạ, người dùng, giao dịch, hàng loạt, gắn người tạo / sửa.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository tiêu đề (có phạm vi).</param>
    /// <param name="itemRepository">Repository mốc (không phạm vi — chỉ chạm qua tiêu đề đã kiểm).</param>
    /// <param name="hourSettingRepository">Tham số giá theo giờ của khách sạn (chỉ đọc).</param>
    /// <param name="roomTypeRepository">Loại phòng (chỉ đọc).</param>
    /// <param name="partnerGroupRepository">Nhóm nguồn khách (chỉ đọc).</param>
    /// <param name="referenceCounter">Hàm đếm tham chiếu DC-12.</param>
    /// <param name="events">Cổng phát sự kiện trong tiến trình.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi phân trang.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="batchExecutor">Bộ chạy hàng loạt của lõi.</param>
    /// <param name="userMapping">Gắn thông tin người tạo / sửa.</param>
    public TicketPriceEALCheckInService(
        ILogger<TicketPriceEALCheckInService> logger,
        ITicketPriceEALCheckInRepository repository,
        ITicketPriceEALCheckInItemRepository itemRepository,
        ITicketPriceHourSettingRepository hourSettingRepository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        ITicketPriceEALReferenceCounter referenceCounter,
        IEventPublisher events,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _itemRepository = itemRepository;
        _hourSettingRepository = hourSettingRepository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _referenceCounter = referenceCounter;
        _events = events;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm tiêu đề phụ phí mới (luôn ở trạng thái tắt).</summary>
    /// <param name="model">Loại phòng, nhóm nguồn khách, tên (đã cắt khoảng trắng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề vừa lưu kèm thông tin chi tiết; hoặc lỗi trùng tên / tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: bắt buộc chọn → trùng Tên trong khách sạn, kể cả tiêu đề đã tắt, không phân biệt hoa thường (R-04-03-6) → loại phòng rồi nhóm thuộc đúng khách sạn (R-04-03-2; của khách sạn khác ⇒ 403, không tồn tại ⇒ lỗi dưới đúng ô) — đọc lại TRONG giao dịch Serializable cùng INSERT (A-145); bế tắc ⇒ ConcurrentWrite.
    /// <c>IsActive</c> luôn false (R-04-03-9) và KHÔNG tắt tiêu đề đang bật khác. <c>HotelId</c> do repository có phạm vi đặt.
    /// [Side-effect] INSERT + MỘT dòng nhật ký mỗi trường (R-04-03-41) + EV-22 (R-04-03-40) trong CÙNG giao dịch.
    /// </remarks>
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Create(CreateTicketPriceEALCheckInCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Thiếu loại phòng / nhóm (đường gọi trực tiếp dịch vụ; đường API đã chặn bởi [Required]) — R-04-03-7.
            if (model.RoomTypeId is not { } roomTypeId)
                return Fail(TicketPriceEALRules.MsgRoomTypeInvalid, nameof(model.RoomTypeId));
            if (model.PartnerGroupId is not { } partnerGroupId)
                return Fail(TicketPriceEALRules.MsgPartnerGroupInvalid, nameof(model.PartnerGroupId));

            // [Guard] Trùng Tên trong khách sạn (R-04-03-6) — câu nguyên văn của chức năng.
            if (await IsNameTakenAsync(model.Name, excludeId: null))
                return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));

            // [Guard] Khoá ngoại tới entity theo khách sạn phải cùng khách sạn (R-04-03-2) — khách sạn khác ⇒ 403, không tồn tại ⇒ lỗi dưới đúng ô.
            // Đọc lại loại phòng / nhóm TRONG giao dịch Serializable của lệnh Thêm (A-145): không có khoá ngoại ⇒ xoá loại phòng / nhóm chen giữa kiểm và INSERT không được để lại tiêu đề mồ côi.
            TicketPriceEALCheckIn? data = null;
            var refused = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceEALCheckInDTO>?>(async () =>
            {
                if (!await _roomTypeRepository.ExistsInSameHotelAsync(roomTypeId, ct))
                    return Fail(TicketPriceEALRules.MsgRoomTypeInvalid, nameof(model.RoomTypeId));
                if (!await _partnerGroupRepository.ExistsInSameHotelAsync(partnerGroupId, ct))
                    return Fail(TicketPriceEALRules.MsgPartnerGroupInvalid, nameof(model.PartnerGroupId));

                data = new TicketPriceEALCheckIn
                {
                    RoomTypeId = roomTypeId,
                    PartnerGroupId = partnerGroupId,
                    Name = model.Name,
                    IsActive = false,   // R-04-03-9: luôn tắt khi thêm
                    CreatedDate = AppClock.Now,
                    CreatedUser = _currentUser.UserId,
                };
                var (roomTypeNames, partnerGroupNames) = await LoadNamesAsync([data], ct);

                // Khoá chỉ có sau lần lưu đầu → bản ghi + nhật ký + sự kiện = nhiều lần ghi ⇒ một giao dịch.
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in TicketPriceEALChangeLog.HeaderCreated(data, roomTypeNames.GetValueOrDefault(data.RoomTypeId), partnerGroupNames.GetValueOrDefault(data.PartnerGroupId)))
                    await _logService.AddLogAsync(data.Id, line);
                await PublishPriceChangedAsync(data, ct);
                return null;
            }, IsolationLevel.Serializable, ct);
            if (refused != null)
                return refused;

            return APIResponseWith<TicketPriceEALCheckInDTO>.StatusOk(await ToDetailDtoAsync(data!, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));   // hai người cùng thêm một tên: chỉ mục duy nhất chặn (tiêu đề mới luôn tắt nên không thể là chỉ mục lọc)
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 khi Thêm (Serializable đọc lại loại phòng / nhóm): SQL Server ĐÃ rollback ⇒ báo «thử lại» (A-145).
            _logger.LogInformation("Deadlock khi thêm tiêu đề phụ phí — giao dịch đã huỷ, báo người dùng thử lại.");
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceEALCheckInDTO>(ex); }
    }

    /// <summary>Sửa Tên và / hoặc công tắc Hoạt động của tiêu đề.</summary>
    /// <param name="model">Id, tên, cờ Hoạt động (bắt buộc), tuỳ chọn loại phòng / nhóm để đối chiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi bất biến / trùng tên / chưa có mốc / xung đột bật.</returns>
    /// <remarks>
    /// [Rule] Trong MỘT giao dịch: nạp theo Id (khách sạn khác ⇒ 403) → từ chối đổi loại phòng / nhóm (R-04-03-8) → trùng Tên loại trừ chính nó (R-04-03-6) → không đổi gì ⇒ không ghi →
    /// bật: phải có ≥ 1 mốc (R-04-03-10); tắt mọi tiêu đề đang bật KHÁC của (khách sạn, loại phòng, nhóm), ghi nhật ký và LƯU TRƯỚC rồi mới bật tiêu đề này (chỉ mục duy nhất lọc <c>IsActive = 1</c> — R-04-03-11); máy chủ tự đối chiếu, không dựa vào hộp xác nhận.
    /// Vi phạm duy nhất / deadlock khi đang bật ⇒ rollback toàn bộ (không bật, không tắt, không nhật ký, không EV-22) + câu R-04-03-12. Tắt không điều kiện.
    /// [Side-effect] UPDATE (kể cả tiêu đề bị tắt, điền UpdatedDate / UpdatedUser) + nhật ký từng trường + MỘT EV-22 (cùng cặp loại phòng, nhóm).
    /// </remarks>
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Edit(EditTicketPriceEALCheckInCommand model, CancellationToken ct = default)
    {
        var activating = false;
        try
        {
            // [Guard] Cờ Hoạt động bắt buộc — không ánh xạ trống thành «tắt» lặng lẽ.
            if (model.IsActive is not { } isActive)
                return Fail("Trạng thái hoạt động không được để trống", nameof(model.IsActive));

            TicketPriceEALCheckIn? saved = null;
            var failure = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceEALCheckInDTO>?>(async () =>
            {
                var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
                if (existing == null)
                    return Fail(ResponseMessages.NotFound);

                // [Guard] Khoá lạc quan (A-141 — Dev chốt theo đề xuất reviewer 2026-12-03, A-142): thiếu mốc / mốc lệch (người khác đã sửa, bật-tắt / tắt hàng loạt sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại.
                if (model.ExpectedUpdatedDate is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                    return CatalogEditStamp.StateChanged<TicketPriceEALCheckInDTO>();

                // [Guard] Loại phòng / nhóm bất biến sau lần lưu đầu (R-04-03-8).
                if (model.RoomTypeId is { } roomTypeId && roomTypeId != existing.RoomTypeId)
                    return Fail(TicketPriceEALRules.MsgRoomTypeImmutable, nameof(model.RoomTypeId));
                if (model.PartnerGroupId is { } partnerGroupId && partnerGroupId != existing.PartnerGroupId)
                    return Fail(TicketPriceEALRules.MsgPartnerGroupImmutable, nameof(model.PartnerGroupId));
                if (await IsNameTakenAsync(model.Name, existing.Id))
                    return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));

                saved = existing;
                var lines = TicketPriceEALChangeLog.HeaderChanged(existing, model.Name, isActive);
                if (lines.Count == 0)
                    return null;   // không đổi gì ⇒ không ghi, không nhật ký, không EV-22

                activating = isActive && !existing.IsActive;
                if (activating)
                {
                    // [Guard] Chỉ bật khi có ít nhất một mốc ở một trong hai loại (R-04-03-10).
                    if (!(await _itemRepository.CountByHeaderAsync([existing.Id], ct)).ContainsKey(existing.Id))
                        return Fail(TicketPriceEALRules.MsgNoItems, nameof(model.IsActive));
                    await DeactivateSiblingsAsync(existing, ct);
                }

                existing.Name = model.Name;
                existing.IsActive = isActive;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc KHÔNG lùi (A-141)
                existing.UpdatedUser = _currentUser.UserId;
                _repository.Update(existing);
                foreach (var line in lines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(existing, ct);
                return null;
            }, cancellationToken: ct);

            if (failure != null)
                return failure;

            return APIResponseWith<TicketPriceEALCheckInDTO>.StatusOk(await ToDetailDtoAsync(saved!, ct));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // UpdatedDate là concurrency token (TicketPriceEALCheckInConfiguration — A-141): người khác đã sửa / tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng.
            // Dòng chạm 0 là tiêu đề KHÁC đang bị tắt khi bật (người khác vừa đổi nó) ⇒ câu xung đột bật (R-04-03-12); là chính tiêu đề ⇒ ERR-STATE như lệch ExpectedUpdatedDate (giao diện nạp lại; đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            if (activating && ex.Entries.Any(e => e.Entity is TicketPriceEALCheckIn other && other.Id != model.Id))
            {
                _logger.LogInformation("Xung đột bật tiêu đề phụ phí {HeaderId}: tiêu đề cùng bộ ba vừa bị đổi — huỷ giao dịch (R-04-03-12).", model.Id);
                return Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive));
            }
            _logger.LogInformation("Tiêu đề phụ phí {HeaderId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<TicketPriceEALCheckInDTO>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && activating && RatePriceRules.IsWriteConflict(ex))
        {
            // Giao dịch đã rollback toàn bộ. Vi phạm duy nhất có thể đến từ chỉ mục Tên (đổi tên + bật cùng lệnh) ⇒ kiểm lại tên trước khi kết luận là xung đột bật.
            if (await IsNameTakenAsync(model.Name, model.Id))
                return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));
            _logger.LogInformation("Xung đột bật tiêu đề phụ phí {HeaderId} — huỷ giao dịch (R-04-03-12).", model.Id);
            return Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 khi KHÔNG bật (đổi tên / tắt): SQL Server ĐÃ rollback cả giao dịch ⇒ báo «thử lại», không phải lỗi hệ thống (A-142).
            _logger.LogInformation("Deadlock khi sửa tiêu đề phụ phí {HeaderId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceEALCheckInDTO>(ex); }
    }

    /// <summary>Xoá THẬT một tiêu đề không còn mốc.</summary>
    /// <param name="id">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề vừa xoá; "Dữ liệu không tồn tại"; "Không thể xoá vì còn N mốc giờ"; hoặc còn bản ghi tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm mốc CẢ HAI loại (R-04-03-22) rồi hàm đếm DC-12 (R-04-03-23) và xoá trong CÙNG giao dịch mức Serializable (mốc không chen được giữa đếm và xoá). Khách sạn khác ⇒ 403. Tên dùng lại được sau khi xoá.
    /// [Side-effect] DELETE + MỘT dòng nhật ký mỗi trường (giá trị mới trống) + EV-22.
    /// </remarks>
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            TicketPriceEALCheckIn? entity = null;
            // Nạp + đếm + xoá trong CÙNG giao dịch Serializable (A-142, Room decisions #30): bản ghi nạp SAU khi khoá ⇒ concurrency token UpdatedDate không lệch vì lượt sửa chen giữa lúc nạp và lúc xoá.
            var blocked = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
                if (entity == null)
                    return ResponseMessages.NotFound;

                var (roomTypeNames, partnerGroupNames) = await LoadNamesAsync([entity], ct);
                var block = await CheckDeleteBlockedAsync(entity.Id, ct);
                if (block != null)
                    return block.Value.Message;

                _repository.Delete(entity);
                foreach (var line in TicketPriceEALChangeLog.HeaderDeleted(entity, roomTypeNames.GetValueOrDefault(entity.RoomTypeId), partnerGroupNames.GetValueOrDefault(entity.PartnerGroupId)))
                    await _logService.AddLogAsync(entity.Id, line);
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(entity, ct);
                return null;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn mốc / còn tham chiếu → chặn, giao dịch trên đã không ghi gì.
            if (blocked != null)
                return Fail(blocked);

            return _response.StatusOk<TicketPriceEALCheckInDTO>(entity!);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Tiêu đề phụ phí {HeaderId} không còn khi xoá — trả 'Dữ liệu không tồn tại'.", id);
            return Fail(ResponseMessages.NotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt thêm mốc / ghi khác — A-142): SQL Server ĐÃ rollback ⇒ báo «thử lại».
            _logger.LogInformation("Deadlock khi xoá tiêu đề phụ phí {HeaderId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceEALCheckInDTO>(ex); }
    }
}
