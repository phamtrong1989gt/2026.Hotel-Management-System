using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần LƯU CẢ BẢNG của <see cref="TicketPriceForHourService"/>: tên, «đang áp dụng» và toàn bộ mốc trong MỘT giao dịch Serializable — lỗi ở bất kỳ bước nào thì không ghi dòng nào.
/// Khoá lạc quan một mốc thời gian cho cả bảng: MỌI thay đổi (kể cả chỉ đổi giá mốc) đều đẩy <c>UpdatedDate</c> của bảng.
/// </summary>
public partial class TicketPriceForHourService
{
    /// <summary>Tạo mới hoặc sửa một bảng giá cùng mọi mốc của nó.</summary>
    /// <param name="model">Bảng sau khi sửa: tên, cờ áp dụng, danh sách mốc đầy đủ; khi sửa kèm mốc khoá lạc quan.</param>
    /// <param name="canRemoveTiers">Người gọi giữ quyền Xoá (controller kiểm bằng <c>PermissionFilter.Holds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng đã lưu kèm mốc; hoặc câu lỗi (giá trị, trùng tên, người khác vừa sửa, xung đột áp dụng, còn tham chiếu, thiếu quyền xoá).</returns>
    /// <remarks>
    /// [Rule] Kiểm giá trị mốc trước (R-04-02-14…17) → trong giao dịch: bảng thuộc khách sạn đang mở (khác ⇒ 403) → mốc thời gian khớp → loại phòng / nhóm không đổi (R-04-02-8) → tên không trùng trong khách sạn (R-04-02-6)
    /// → bỏ bớt mốc cần quyền Xoá và không còn tham chiếu DC-12 (R-04-02-22) → áp dụng thì phải có ≥ 1 mốc (R-04-02-10) và tắt bảng đang áp dụng khác của cùng cặp (R-04-02-11). Không đổi gì ⇒ không ghi.
    /// [Side-effect] INSERT / UPDATE / DELETE + một dòng nhật ký mỗi trường đổi dưới Id bảng (R-04-02-42) + MỘT EV-22 (R-04-02-41).
    /// </remarks>
    public async Task<APIResponse<TicketPriceForHourTableDTO>> SaveTableAsync(SaveTicketPriceForHourTableCommand model, bool canRemoveTiers, CancellationToken ct = default)
    {
        var write = new TicketPriceForHourTableWrite();
        try
        {
            // [Guard] Đường gọi trực tiếp dịch vụ (đường API đã chặn bởi [Required]).
            if (model.IsActive is not { } isActive)
                return Fail("Trạng thái áp dụng không được để trống", nameof(model.IsActive));
            if (model.Items is not { } tiers)
                return Fail("Thiếu danh sách mốc giờ", nameof(model.Items));
            if (TicketPriceForHourRules.ValidateTiers(tiers) is { } invalid)
                return Fail(invalid.Message, invalid.Field);
            if (isActive && tiers.Count == 0)
                return Fail(TicketPriceForHourRules.MsgNoItems, nameof(model.IsActive));

            var isNew = model.Id.GetValueOrDefault() == 0;
            var failure = await _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceForHourTableDTO>?>(async () =>
                isNew
                    ? await InsertTableAsync(model, isActive, tiers, write, ct)
                    : await UpdateTableAsync(model, isActive, tiers, canRemoveTiers, write, ct),
                IsolationLevel.Serializable, ct);

            if (failure != null)
                return failure;

            var items = await _itemRepository.GetAllAsync(x => x.TicketPriceForHourId == write.Header!.Id, ct);
            return APIResponseWith<TicketPriceForHourTableDTO>.StatusOk(ToTableDto(write.Header!, items));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Dòng chạm 0 là bảng KHÁC đang bị tắt khi áp dụng ⇒ câu xung đột áp dụng (R-04-02-12); còn lại ⇒ người khác vừa đổi chính bảng này.
            if (write.Activating && ex.Entries.Any(e => e.Entity is TicketPriceForHour other && other.Id != model.Id.GetValueOrDefault()))
                return Fail(TicketPriceForHourRules.MsgActiveConflict, nameof(model.IsActive));
            _logger.LogInformation("Bảng giá giờ {HeaderId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<TicketPriceForHourTableDTO>();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Giao dịch đã rollback. Chỉ mục duy nhất nào: tên bảng → «đang áp dụng» → mốc (người khác vừa thêm cùng giờ).
            var name = model.Name ?? string.Empty;
            if (name.Length > 0 && await IsNameTakenAsync(name, model.Id.GetValueOrDefault() == 0 ? null : model.Id))
                return Fail(TicketPriceForHourRules.MsgDuplicateName, nameof(model.Name));
            return write.Activating
                ? Fail(TicketPriceForHourRules.MsgActiveConflict, nameof(model.IsActive))
                : CatalogEditStamp.StateChanged<TicketPriceForHourTableDTO>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205: SQL Server ĐÃ rollback cả giao dịch (A-142).
            _logger.LogInformation("Deadlock khi lưu bảng giá giờ {HeaderId} — giao dịch đã huỷ.", model.Id);
            return write.Activating
                ? Fail(TicketPriceForHourRules.MsgActiveConflict, nameof(model.IsActive))
                : Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourTableDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nhánh TẠO MỚI (gọi trong giao dịch). Loại phòng / nhóm phải thuộc khách sạn đang mở, đọc lại TRONG giao dịch cùng INSERT (A-145 — không có khoá ngoại); tên trống ⇒ tên mặc định. Trả về: lỗi hoặc <c>null</c> = đã ghi.
    /// </summary>
    private async Task<APIResponse<TicketPriceForHourTableDTO>?> InsertTableAsync(
        SaveTicketPriceForHourTableCommand model, bool isActive, List<TicketPriceForHourTierCommand> tiers, TicketPriceForHourTableWrite write, CancellationToken ct)
    {
        if (model.RoomTypeId is not { } roomTypeId || !await _roomTypeRepository.ExistsInSameHotelAsync(roomTypeId, ct))
            return Fail(TicketPriceForHourRules.MsgRoomTypeInvalid, nameof(model.RoomTypeId));
        if (model.PartnerGroupId is not { } partnerGroupId || !await _partnerGroupRepository.ExistsInSameHotelAsync(partnerGroupId, ct))
            return Fail(TicketPriceForHourRules.MsgPartnerGroupInvalid, nameof(model.PartnerGroupId));

        var header = new TicketPriceForHour
        {
            RoomTypeId = roomTypeId,
            PartnerGroupId = partnerGroupId,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };
        var (roomTypeNames, partnerGroupNames) = await LoadNamesAsync([header], ct);
        var roomTypeName = roomTypeNames.GetValueOrDefault(roomTypeId);
        var partnerGroupName = partnerGroupNames.GetValueOrDefault(partnerGroupId);

        var name = model.Name ?? string.Empty;
        if (name.Length == 0)
            name = await DefaultNameAsync(roomTypeName, partnerGroupName) ?? string.Empty;
        else if (await IsNameTakenAsync(name, excludeId: null))
            name = string.Empty;
        if (name.Length == 0)
            return Fail(TicketPriceForHourRules.MsgDuplicateName, nameof(model.Name));
        header.Name = name;

        if (isActive)
        {
            write.Activating = true;
            await DeactivateSiblingsAsync(header, ct);   // tắt bảng cũ và LƯU trước khi chèn bảng đang áp dụng (chỉ mục duy nhất lọc)
            header.IsActive = true;
        }

        await _repository.AddAsync(header, ct);
        await _repository.SaveChangesAsync(ct);
        var added = tiers.OrderBy(x => x.Hour).Select(x => NewItem(header.Id, x)).ToList();
        foreach (var item in added)
            await _itemRepository.AddAsync(item, ct);
        await _itemRepository.SaveChangesAsync(ct);

        await WriteLogAsync(header, TicketPriceForHourChangeLog.HeaderCreated(header, roomTypeName, partnerGroupName));
        await WriteLogAsync(header, added.SelectMany(TicketPriceForHourChangeLog.ItemCreated));
        await _repository.SaveChangesAsync(ct);
        await PublishPriceChangedAsync(header, ct);
        write.Header = header;
        return null;
    }

    /// <summary>
    /// Hàm làm gì: nhánh SỬA (gọi trong giao dịch). Ghi theo thứ tự: tắt bảng khác → bảng này (mốc thời gian chặn người sửa chen) → xoá mốc → sửa mốc → thêm mốc, để chỉ mục duy nhất (bảng, giờ) không vướng khi các mốc đổi giờ cho nhau. Trả về: lỗi hoặc <c>null</c>.
    /// </summary>
    private async Task<APIResponse<TicketPriceForHourTableDTO>?> UpdateTableAsync(
        SaveTicketPriceForHourTableCommand model, bool isActive, List<TicketPriceForHourTierCommand> tiers, bool canRemoveTiers, TicketPriceForHourTableWrite write, CancellationToken ct)
    {
        var header = await _repository.GetByIdAsync(model.Id!.Value, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
        if (header == null)
            return Fail(ResponseMessages.NotFound);
        if (model.ExpectedUpdatedDate is null)
            return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
        if (!CatalogEditStamp.Matches(header.UpdatedDate, header.CreatedDate, model.ExpectedUpdatedDate.Value))
            return CatalogEditStamp.StateChanged<TicketPriceForHourTableDTO>();
        if (model.RoomTypeId is { } roomTypeId && roomTypeId != header.RoomTypeId)
            return Fail(TicketPriceForHourRules.MsgRoomTypeImmutable, nameof(model.RoomTypeId));
        if (model.PartnerGroupId is { } partnerGroupId && partnerGroupId != header.PartnerGroupId)
            return Fail(TicketPriceForHourRules.MsgPartnerGroupImmutable, nameof(model.PartnerGroupId));
        var name = model.Name ?? string.Empty;
        if (name.Length == 0)
            return Fail(TicketPriceForHourRules.MsgNameMissing, nameof(model.Name));
        if (await IsNameTakenAsync(name, header.Id))
            return Fail(TicketPriceForHourRules.MsgDuplicateName, nameof(model.Name));

        var current = await _itemRepository.SearchAsync(false, x => x.TicketPriceForHourId == header.Id, q => q.OrderBy(x => x.Hour), cancellationToken: ct);
        var byId = current.ToDictionary(x => x.Id);
        var sent = tiers.Where(x => x.Id > 0).ToList();
        if (sent.Any(x => !byId.ContainsKey(x.Id!.Value)))
            return CatalogEditStamp.StateChanged<TicketPriceForHourTableDTO>();   // mốc đã bị xoá, hoặc Id của bảng khác

        var sentIds = sent.Select(x => x.Id!.Value).ToHashSet();
        var removed = current.Where(x => !sentIds.Contains(x.Id)).ToList();
        // Câu nhật ký dựng TRƯỚC khi gán giá trị mới; mốc không đổi gì thì không có dòng và không bị ghi.
        var changed = sent.Select(x => (Item: byId[x.Id!.Value], Tier: x, Lines: TicketPriceForHourChangeLog.ItemChanged(byId[x.Id!.Value], x)))
            .Where(x => x.Lines.Count > 0)
            .ToList();
        var fresh = tiers.Where(x => x.Id.GetValueOrDefault() == 0).ToList();
        var headerLines = TicketPriceForHourChangeLog.HeaderChanged(header, name, isActive);
        write.Header = header;
        if (headerLines.Count == 0 && removed.Count == 0 && changed.Count == 0 && fresh.Count == 0)
            return null;   // không đổi gì ⇒ không ghi, không nhật ký, không EV-22

        if (removed.Count > 0 && !canRemoveTiers)
            return Fail(TicketPriceForHourRules.MsgTierDeleteForbidden, nameof(model.Items));

        // Mốc đổi giờ sang giờ mà một mốc đổi giờ khác đang giữ (đổi chỗ / dồn chỗ) thì không cập nhật tại chỗ được: xoá rồi chèn lại cả nhóm đổi giờ.
        var moving = changed.Where(x => x.Item.Hour != x.Tier.Hour).ToList();
        var leaving = moving.Select(x => x.Item.Hour).ToHashSet();
        var recreate = moving.Any(x => leaving.Contains(x.Tier.Hour!.Value)) ? moving : [];

        foreach (var item in removed.Concat(recreate.Select(x => x.Item)))
        {
            var references = await _referenceCounter.CountItemAsync(item.Id, ct);   // DC-12 trước mỗi lần xoá thật (R-04-02-22)
            if (references.Sum(x => x.Count) > 0)
                return Fail(TicketPriceForHourRules.InUseMessage(references));
        }

        write.Activating = isActive && !header.IsActive;
        if (write.Activating)
            await DeactivateSiblingsAsync(header, ct);

        header.Name = name;
        header.IsActive = isActive;
        header.UpdatedDate = CatalogEditStamp.Next(header.UpdatedDate, header.CreatedDate);   // mốc KHÔNG lùi (A-141)
        header.UpdatedUser = _currentUser.UserId;
        _repository.Update(header);
        await _repository.SaveChangesAsync(ct);

        foreach (var item in removed.Concat(recreate.Select(x => x.Item)))
            _itemRepository.Delete(item);
        await _itemRepository.SaveChangesAsync(ct);

        foreach (var (item, tier, _) in changed.Except(recreate))
        {
            Apply(item, tier);
            _itemRepository.Update(item);
        }
        await _itemRepository.SaveChangesAsync(ct);

        var added = fresh.Select(x => NewItem(header.Id, x)).ToList();
        foreach (var item in added.Concat(recreate.Select(x => NewItem(header.Id, x.Tier))).OrderBy(x => x.Hour))
            await _itemRepository.AddAsync(item, ct);
        await _itemRepository.SaveChangesAsync(ct);

        await WriteLogAsync(header, headerLines);
        await WriteLogAsync(header, removed.SelectMany(TicketPriceForHourChangeLog.ItemDeleted));
        await WriteLogAsync(header, changed.SelectMany(x => x.Lines));
        await WriteLogAsync(header, added.SelectMany(TicketPriceForHourChangeLog.ItemCreated));
        await _repository.SaveChangesAsync(ct);
        await PublishPriceChangedAsync(header, ct);
        return null;
    }
}
