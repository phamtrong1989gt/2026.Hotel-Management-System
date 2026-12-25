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
/// Phần LƯU CẢ BẢNG của <see cref="TicketPriceEALCheckInService"/>: tên, «đang áp dụng» và toàn bộ mốc của hai phần trong MỘT giao dịch Serializable — lỗi ở bất kỳ bước nào thì không ghi dòng nào.
/// Khoá lạc quan một mốc thời gian cho cả bảng (R-04-03-48): MỌI thay đổi (kể cả chỉ đổi giá mốc) đều đẩy <c>UpdatedDate</c> của bảng.
/// </summary>
public partial class TicketPriceEALCheckInService
{
    /// <summary>Tạo mới hoặc sửa một bảng phụ phí cùng mọi mốc của nó.</summary>
    /// <param name="model">Bảng sau khi sửa: tên, cờ áp dụng, danh sách mốc đầy đủ; khi sửa kèm mốc khoá lạc quan.</param>
    /// <param name="canRemoveTiers">Người gọi giữ quyền Xoá (controller kiểm bằng <c>PermissionFilter.Holds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng đã lưu kèm mốc; hoặc câu lỗi (giá trị, trùng tên, người khác vừa sửa, xung đột áp dụng, còn tham chiếu, thiếu quyền xoá).</returns>
    /// <remarks>
    /// [Rule] Kiểm giá trị mốc trước (R-04-03-14…18) → trong giao dịch: bảng thuộc khách sạn đang mở (khác ⇒ 403) → mốc thời gian khớp → loại phòng / nhóm không đổi (R-04-03-8) → tên không trùng trong khách sạn (R-04-03-6)
    /// → loại của mốc đã lưu không đổi (R-04-03-14) → bỏ bớt mốc cần quyền Xoá và không còn tham chiếu DC-12 (R-04-03-22/23) → áp dụng thì phải có ≥ 1 mốc (R-04-03-10) và tắt bảng đang áp dụng khác của cùng cặp (R-04-03-11). Không đổi gì ⇒ không ghi.
    /// [Side-effect] INSERT / UPDATE / DELETE + một dòng nhật ký mỗi trường đổi dưới Id bảng (R-04-03-41) + MỘT EV-22 (R-04-03-40).
    /// </remarks>
    public async Task<APIResponse<TicketPriceEALTableDTO>> SaveTableAsync(SaveTicketPriceEALTableCommand model, bool canRemoveTiers, CancellationToken ct = default)
    {
        var write = new TicketPriceEALTableWrite();
        try
        {
            // [Guard] Đường gọi trực tiếp dịch vụ (đường API đã chặn bởi [Required]).
            if (model.IsActive is not { } isActive)
                return Fail("Trạng thái áp dụng không được để trống", nameof(model.IsActive));
            if (model.Items is not { } tiers)
                return Fail("Thiếu danh sách mốc giờ", nameof(model.Items));
            if (TicketPriceEALRules.ValidateTiers(tiers) is { } invalid)
                return Fail(invalid.Message, invalid.Field);
            if (isActive && tiers.Count == 0)
                return Fail(TicketPriceEALRules.MsgNoItems, nameof(model.IsActive));

            var isNew = model.Id.GetValueOrDefault() == 0;
            // [Rule] Chụp TRƯỚC lượt đầu, không đợi lượt đầu tự đọc: deadlock có thể nổ ở một câu đọc sớm hơn, lượt chạy lại sẽ coi bảng người khác vừa bật là sẵn có rồi tắt nó (R-04-03-12, A-213).
            if (isActive)
                write.ActiveSeen = await ReadActiveSiblingIdsAsync(model, ct);
            var failure = await DeadlockRetry.RunAsync(() => _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceEALTableDTO>?>(async () =>
                isNew
                    ? await InsertTableAsync(model, isActive, tiers, write, ct)
                    : await UpdateTableAsync(model, isActive, tiers, canRemoveTiers, write, ct),
                IsolationLevel.Serializable, ct), _logger, ct);

            if (failure != null)
                return failure;

            var items = await _itemRepository.GetAllAsync(x => x.TicketPriceEALCheckInId == write.Header!.Id, ct);
            return APIResponseWith<TicketPriceEALTableDTO>.StatusOk(ToTableDto(write.Header!, items));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Dòng chạm 0 là bảng KHÁC đang bị tắt khi áp dụng ⇒ câu xung đột áp dụng (R-04-03-12); còn lại ⇒ người khác vừa đổi chính bảng này.
            if (write.Activating && ex.Entries.Any(e => e.Entity is TicketPriceEALCheckIn other && other.Id != model.Id.GetValueOrDefault()))
                return Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive));
            _logger.LogInformation("Bảng phụ phí {HeaderId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Giao dịch đã rollback. Chỉ mục duy nhất nào: tên bảng → «đang áp dụng» → mốc (người khác vừa thêm cùng giờ).
            var name = model.Name ?? string.Empty;
            if (name.Length > 0 && await IsNameTakenAsync(name, model.Id.GetValueOrDefault() == 0 ? null : model.Id))
                return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));
            return write.Activating
                ? Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive))
                : CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 ở cả lượt chạy lại cuối cùng: SQL Server ĐÃ rollback cả giao dịch (A-142, A-213).
            _logger.LogInformation("Deadlock khi lưu bảng phụ phí {HeaderId} — hết lượt chạy lại, giao dịch đã huỷ.", model.Id);
            return write.Activating
                ? Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive))
                : Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceEALTableDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nhánh TẠO MỚI (gọi trong giao dịch). Loại phòng / nhóm phải thuộc khách sạn đang mở, đọc lại TRONG giao dịch cùng INSERT (A-145 — không có khoá ngoại); tên trống ⇒ tên mặc định. Trả về: lỗi hoặc <c>null</c> = đã ghi.
    /// </summary>
    private async Task<APIResponse<TicketPriceEALTableDTO>?> InsertTableAsync(
        SaveTicketPriceEALTableCommand model, bool isActive, List<TicketPriceEALTierCommand> tiers, TicketPriceEALTableWrite write, CancellationToken ct)
    {
        if (model.RoomTypeId is not { } roomTypeId || !await _roomTypeRepository.ExistsInSameHotelAsync(roomTypeId, ct))
            return Fail(TicketPriceEALRules.MsgRoomTypeInvalid, nameof(model.RoomTypeId));
        if (model.PartnerGroupId is not { } partnerGroupId || !await _partnerGroupRepository.ExistsInSameHotelAsync(partnerGroupId, ct))
            return Fail(TicketPriceEALRules.MsgPartnerGroupInvalid, nameof(model.PartnerGroupId));

        var header = new TicketPriceEALCheckIn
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
            return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));
        header.Name = name;

        if (isActive)
        {
            write.Activating = true;
            if (!await DeactivateSiblingsAsync(header, write, ct))   // tắt bảng cũ và LƯU trước khi chèn bảng đang áp dụng (chỉ mục duy nhất lọc)
                return Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive));
            header.IsActive = true;
        }

        await _repository.AddAsync(header, ct);
        await _repository.SaveChangesAsync(ct);
        var added = Ordered(tiers).Select(x => NewItem(header.Id, x)).ToList();
        foreach (var item in added)
            await _itemRepository.AddAsync(item, ct);
        await _itemRepository.SaveChangesAsync(ct);

        await WriteLogAsync(header, TicketPriceEALChangeLog.HeaderCreated(header, roomTypeName, partnerGroupName));
        await WriteLogAsync(header, added.SelectMany(TicketPriceEALChangeLog.ItemCreated));
        await _repository.SaveChangesAsync(ct);
        await PublishPriceChangedAsync(header, ct);
        write.Header = header;
        return null;
    }

    /// <summary>
    /// Hàm làm gì: nhánh SỬA (gọi trong giao dịch). Ghi theo thứ tự: tắt bảng khác → bảng này (mốc thời gian chặn người sửa chen) → xoá mốc → sửa mốc → thêm mốc, để chỉ mục duy nhất (bảng, loại, giờ) không vướng khi các mốc đổi giờ cho nhau. Trả về: lỗi hoặc <c>null</c>.
    /// </summary>
    private async Task<APIResponse<TicketPriceEALTableDTO>?> UpdateTableAsync(
        SaveTicketPriceEALTableCommand model, bool isActive, List<TicketPriceEALTierCommand> tiers, bool canRemoveTiers, TicketPriceEALTableWrite write, CancellationToken ct)
    {
        var header = await _repository.GetByIdAsync(model.Id!.Value, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
        if (header == null)
            return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();   // người khác vừa xoá ⇒ màn nạp lại
        if (model.ExpectedUpdatedDate is null)
            return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
        if (!CatalogEditStamp.Matches(header.UpdatedDate, header.CreatedDate, model.ExpectedUpdatedDate.Value))
            return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();
        if (model.RoomTypeId is { } roomTypeId && roomTypeId != header.RoomTypeId)
            return Fail(TicketPriceEALRules.MsgRoomTypeImmutable, nameof(model.RoomTypeId));
        if (model.PartnerGroupId is { } partnerGroupId && partnerGroupId != header.PartnerGroupId)
            return Fail(TicketPriceEALRules.MsgPartnerGroupImmutable, nameof(model.PartnerGroupId));
        var name = model.Name ?? string.Empty;
        if (name.Length == 0)
            return Fail(TicketPriceEALRules.MsgNameMissing, nameof(model.Name));
        if (await IsNameTakenAsync(name, header.Id))
            return Fail(TicketPriceEALRules.MsgDuplicateName, nameof(model.Name));

        var current = await _itemRepository.SearchAsync(false, x => x.TicketPriceEALCheckInId == header.Id, q => q.OrderBy(x => x.Type).ThenBy(x => x.Hour), cancellationToken: ct);
        var byId = current.ToDictionary(x => x.Id);
        var sent = tiers.Where(x => x.Id > 0).ToList();
        if (sent.Any(x => !byId.ContainsKey(x.Id!.Value)))
            return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();   // mốc đã bị xoá, hoặc Id của bảng khác
        if (sent.Any(x => byId[x.Id!.Value].Type != x.Type))
            return Fail(TicketPriceEALRules.MsgTypeImmutable, nameof(model.Items));

        var sentIds = sent.Select(x => x.Id!.Value).ToHashSet();
        var removed = current.Where(x => !sentIds.Contains(x.Id)).ToList();
        // Câu nhật ký dựng TRƯỚC khi gán giá trị mới; mốc không đổi gì thì không có dòng và không bị ghi.
        var changed = sent.Select(x => (Item: byId[x.Id!.Value], Tier: x, Lines: TicketPriceEALChangeLog.ItemChanged(byId[x.Id!.Value], x)))
            .Where(x => x.Lines.Count > 0)
            .ToList();
        var fresh = tiers.Where(x => x.Id.GetValueOrDefault() == 0).ToList();
        var headerLines = TicketPriceEALChangeLog.HeaderChanged(header, name, isActive);
        write.Header = header;
        if (headerLines.Count == 0 && removed.Count == 0 && changed.Count == 0 && fresh.Count == 0)
            return null;   // không đổi gì ⇒ không ghi, không nhật ký, không EV-22

        if (removed.Count > 0 && !canRemoveTiers)
            return Fail(TicketPriceEALRules.MsgTierDeleteForbidden, nameof(model.Items));

        // Mốc đổi giờ sang giờ mà một mốc đổi giờ khác CÙNG LOẠI đang giữ (đổi chỗ / dồn chỗ) thì không cập nhật tại chỗ được: xoá rồi chèn lại cả nhóm đổi giờ.
        var moving = changed.Where(x => x.Item.Hour != x.Tier.Hour).ToList();
        var leaving = moving.Select(x => (x.Item.Type, x.Item.Hour)).ToHashSet();
        var recreate = moving.Any(x => leaving.Contains((x.Item.Type, x.Tier.Hour!.Value))) ? moving : [];

        foreach (var item in removed.Concat(recreate.Select(x => x.Item)))
        {
            var references = await _referenceCounter.CountItemAsync(item.Id, ct);   // DC-12 trước mỗi lần xoá thật (R-04-03-23)
            if (references.Sum(x => x.Count) > 0)
                return Fail(TicketPriceEALRules.InUseMessage(references));
        }

        write.Activating = isActive && !header.IsActive;
        if (write.Activating && !await DeactivateSiblingsAsync(header, write, ct))
            return Fail(TicketPriceEALRules.MsgActiveConflict, nameof(model.IsActive));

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
        foreach (var item in added.Concat(recreate.Select(x => NewItem(header.Id, x.Tier))).OrderBy(x => x.Type).ThenBy(x => x.Hour))
            await _itemRepository.AddAsync(item, ct);
        await _itemRepository.SaveChangesAsync(ct);

        await WriteLogAsync(header, headerLines);
        await WriteLogAsync(header, removed.SelectMany(TicketPriceEALChangeLog.ItemDeleted));
        await WriteLogAsync(header, changed.SelectMany(x => x.Lines));
        await WriteLogAsync(header, added.SelectMany(TicketPriceEALChangeLog.ItemCreated));
        await _repository.SaveChangesAsync(ct);
        await PublishPriceChangedAsync(header, ct);
        return null;
    }
}
