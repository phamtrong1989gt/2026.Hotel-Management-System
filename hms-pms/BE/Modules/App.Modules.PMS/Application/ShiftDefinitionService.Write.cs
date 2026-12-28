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

/// <summary>
/// Phần GHI của <see cref="ShiftDefinitionService"/>: Thêm · Sửa · Ngừng dùng · Dùng lại. Thứ tự chung (R-10-09-15 / 16 / 17): hình dạng <c>RequestId</c> → tra <c>RequestId</c> (<see cref="CommandRequestGuard.ReplayAsync{TResult}"/>) → nạp ca (403 / «Dữ liệu không tồn tại») →
/// <c>ExpectedUpdatedDate</c> → trạng thái → luật đầu vào → trùng Tên → <c>ConfirmUsed</c> → giao dịch ghi (dòng + nhật ký + <c>CommandRequest</c> <c>OK</c>). CHỈ <c>OK</c> và <c>ERR-STATE</c> được lưu theo <c>RequestId</c>; mọi từ chối khác KHÔNG lưu.
/// </summary>
public partial class ShiftDefinitionService
{
    /// <summary>
    /// Hàm làm gì: Thêm ca (POST CreateShiftDefinition). Tham số: <paramref name="model"/> — lệnh (Tên, hai giờ, Thứ tự tuỳ chọn, <c>RequestId</c>); <paramref name="ct"/> — token huỷ.
    /// Trả về: ca vừa ghi; kết quả CŨ khi cùng <c>RequestId</c> đã Thành công (ERR-DUP); hoặc lỗi. Tác dụng phụ: ghi <c>ShiftDefinition</c> (Đang dùng, <c>UpdatedDate</c> = <c>CreatedDate</c>) + MỘT dòng nhật ký + <c>CommandRequest</c> <c>OK</c> trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh thêm ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả thêm ca.</returns>
    /// <remarks>
    /// [Rule] Tên trùng (không phân biệt hoa thường, kể cả Ngừng dùng) ⇒ NAME_DUPLICATE dưới ô Tên, KHÔNG lưu <c>RequestId</c>; chỉ mục duy nhất vỡ đồng thời ⇒ cùng lỗi (hoặc phát lại kết quả nếu lần gửi song song cùng <c>RequestId</c> đã thắng). Thứ tự bỏ trống ⇒ lớn nhất + 1 (R-10-09-9).
    /// </remarks>
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> CreateShiftDefinition(CreateShiftDefinitionCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        var cleanName = ShiftDefinitionRules.NormalizeName(model.Name);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<ShiftDefinitionSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<ShiftDefinitionSaveResultDTO>(requestId, MSG_STATE_CHANGED, RebuildUsersAsync, ct);
            if (replay is not null)
                return replay;

            var invalid = ShiftDefinitionRules.Validate(model.Name, model.StartTime, model.EndTime, model.Order, orderRequired: false, out var name, out var start, out var end);
            if (invalid is { } bad)
                return InputError(bad);
            if (await IsNameTakenAsync(name, excludeId: null, ct))
                return NameDuplicate(name);

            var order = model.Order ?? ShiftDefinitionRules.NextOrder(await _repository.GetMaxOrderAsync(ct));
            var now = AppClock.Now;
            var data = new ShiftDefinition
            {
                Name = name,
                StartTime = start,
                EndTime = end,
                IsActive = true,
                Order = order,
                CreatedDate = now,
                CreatedUser = _currentUser.UserId,
                UpdatedDate = now,   // NOT NULL, bằng CreatedDate khi tạo (R-10-09-18)
            };

            // Id chỉ có SAU lần lưu đầu → dòng + nhật ký + CommandRequest = nhiều commit → bọc MỘT giao dịch (luật L1). HotelId do repository có phạm vi đóng dấu (A-83).
            var result = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(data.Id, BuildCreateLine(data));
                var saved = new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(data, usedCount: 0, ct), ResultCode = CommandRequestGuard.CodeOk };
                await _guard.StoreOkAsync(requestId, SerializeForStore(saved), ct);
                return saved;
            }, cancellationToken: ct);

            return APIResponseWith<ShiftDefinitionSaveResultDTO>.StatusOk(result);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, cleanName, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            return DeadlockReply("CreateShiftDefinition", requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftDefinitionSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: Sửa ca (PUT Edit). Tham số: <paramref name="model"/> — lệnh (Id, Tên, hai giờ, Thứ tự, <c>ExpectedUpdatedDate</c>, <c>ConfirmUsed</c>, <c>RequestId</c>); <paramref name="ct"/> — token huỷ.
    /// Trả về: ca sau khi sửa; kết quả CŨ khi cùng <c>RequestId</c> đã Thành công; hoặc lỗi (<c>ERR-STATE</c> khi lệch <c>ExpectedUpdatedDate</c>). Tác dụng phụ: cập nhật Tên / giờ / Thứ tự + <c>UpdatedDate</c> / <c>UpdatedUser</c> + MỘT dòng nhật ký mỗi trường ĐỔI + <c>CommandRequest</c> <c>OK</c> trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh sửa ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả sửa ca.</returns>
    /// <remarks>
    /// [Rule] Không trường nào đổi ⇒ trả ca hiện có, KHÔNG ghi (A-67). Đổi Tên / Giờ của ca có <c>UsedCount</c> &gt; 0 mà thiếu <c>ConfirmUsed</c> ⇒ USED_CONFIRM_REQUIRED (<c>Data.ResultCode</c> + <c>Data.Item.UsedCount</c> mới nhất; KHÔNG lưu); <c>UsedCount</c> đọc lại TRONG giao dịch ghi.
    /// <c>UpdatedDate</c> là concurrency token: hai lần lưu đồng thời cùng mốc ⇒ bên sau nhận <c>ERR-STATE</c> (lưu theo <c>RequestId</c>).
    /// </remarks>
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> Edit(EditShiftDefinitionCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        var cleanName = ShiftDefinitionRules.NormalizeName(model.Name);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<ShiftDefinitionSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<ShiftDefinitionSaveResultDTO>(requestId, MSG_STATE_CHANGED, RebuildUsersAsync, ct);
            if (replay is not null)
                return replay;

            var (existing, error) = await LoadForWriteAsync(model.Id, model.ExpectedUpdatedDate, requestId, ct);
            if (existing is null)
                return error!;

            var invalid = ShiftDefinitionRules.Validate(model.Name, model.StartTime, model.EndTime, model.Order, orderRequired: true, out var name, out var start, out var end);
            if (invalid is { } bad)
                return InputError(bad);
            if (await IsNameTakenAsync(name, existing.Id, ct))
                return NameDuplicate(name);

            var order = model.Order!.Value;
            var changeLines = BuildChangeLines(existing, name, start, end, order);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký / CommandRequest, trả ca hiện có (A-67 «một dòng mỗi trường ĐỔI»).
            if (changeLines.Count == 0)
                return APIResponseWith<ShiftDefinitionSaveResultDTO>.StatusOk(
                    new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(existing, await CountUsedAsync(existing.Id, ct), ct), ResultCode = CommandRequestGuard.CodeOk });

            var labelChanged = ShiftDefinitionRules.LabelChanged(existing, name, start, end);
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // UsedCount đọc lại TRONG giao dịch ghi: số ca làm việc đổi giữa lúc mở hộp và lúc lưu vẫn bị bắt (R-10-09-13; USED_CONFIRM_REQUIRED).
                var used = await CountUsedAsync(existing.Id, ct);
                if (labelChanged && used > 0 && !model.ConfirmUsed)
                {
                    var blocked = APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, MSG_USED_CONFIRM, nameof(EditShiftDefinitionCommand.ConfirmUsed));
                    blocked.Data = new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(existing, used, ct), ResultCode = ShiftDefinitionSaveResultDTO.CodeUsedConfirmRequired };
                    return blocked;
                }

                existing.Name = name;
                existing.StartTime = start;
                existing.EndTime = end;
                existing.Order = order;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc mới LUÔN lớn hơn mốc cũ — helper chung (A-145, thay hàm tự viết)
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);

                var saved = new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(existing, used, ct), ResultCode = CommandRequestGuard.CodeOk };
                await _guard.StoreOkAsync(requestId, SerializeForStore(saved), ct);
                return APIResponseWith<ShiftDefinitionSaveResultDTO>.StatusOk(saved);
            }, cancellationToken: ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Người khác đã ghi giữa lúc nạp và lúc lưu: UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng ⇒ cùng ERR-STATE như lệch ExpectedUpdatedDate (R-10-09-16).
            return await _guard.RejectStateAsync<ShiftDefinitionSaveResultDTO>(requestId, ReasonStale, MSG_STATE_CHANGED, ct, RebuildUsersAsync);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, cleanName, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            return DeadlockReply("Edit", requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftDefinitionSaveResultDTO>(ex); }
    }

    /// <summary>Hàm làm gì: Ngừng dùng ca (POST DeactivateShiftDefinition). Tham số: <paramref name="model"/> — lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>); <paramref name="ct"/> — token huỷ. Trả về: ca sau khi ghi, kết quả CŨ, hoặc lỗi. Tác dụng phụ: xem <see cref="SetActiveAsync"/>.</summary>
    /// <param name="model">Lệnh Ngừng dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Ngừng dùng.</returns>
    public Task<APIResponse<ShiftDefinitionSaveResultDTO>> DeactivateShiftDefinition(SetShiftDefinitionActiveCommand model, CancellationToken ct = default)
        => SetActiveAsync(model, activate: false, ct);

    /// <summary>Hàm làm gì: Dùng lại ca (POST ReactivateShiftDefinition). Tham số: <paramref name="model"/> — lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>); <paramref name="ct"/> — token huỷ. Trả về: ca sau khi ghi, kết quả CŨ, hoặc lỗi. Tác dụng phụ: xem <see cref="SetActiveAsync"/>.</summary>
    /// <param name="model">Lệnh Dùng lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Dùng lại.</returns>
    public Task<APIResponse<ShiftDefinitionSaveResultDTO>> ReactivateShiftDefinition(SetShiftDefinitionActiveCommand model, CancellationToken ct = default)
        => SetActiveAsync(model, activate: true, ct);

    /// <summary>
    /// Hàm làm gì: lõi chung của Ngừng dùng / Dùng lại — chỉ đổi <c>IsActive</c> cùng <c>UpdatedDate</c> / <c>UpdatedUser</c> (R-10-09-10). Tham số: <paramref name="model"/> — lệnh; <paramref name="activate"/> — hướng đổi (do endpoint quyết định); <paramref name="ct"/> — token huỷ.
    /// Trả về: ca sau khi ghi; ca ĐÃ ở trạng thái đích ⇒ <c>ERR-STATE</c> (LƯU theo <c>RequestId</c>); lệch <c>ExpectedUpdatedDate</c> ⇒ <c>ERR-STATE</c>. Tác dụng phụ: cập nhật 3 cột + MỘT dòng nhật ký «Trạng thái: cũ → mới» + <c>CommandRequest</c> <c>OK</c> trong MỘT giao dịch; KHÔNG đổi <c>Shift.ShiftDefinitionId</c> (R-10-09-11 / 14).
    /// </summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="activate">true = Dùng lại, false = Ngừng dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    private async Task<APIResponse<ShiftDefinitionSaveResultDTO>> SetActiveAsync(SetShiftDefinitionActiveCommand model, bool activate, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<ShiftDefinitionSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<ShiftDefinitionSaveResultDTO>(requestId, MSG_STATE_CHANGED, RebuildUsersAsync, ct);
            if (replay is not null)
                return replay;

            var (existing, error) = await LoadForWriteAsync(model.Id, model.ExpectedUpdatedDate, requestId, ct);
            if (existing is null)
                return error!;

            // [Guard] Ngừng dùng ca đã ngừng / Dùng lại ca đang dùng ⇒ ERR-STATE, LƯU theo RequestId (R-10-09-15; câu chữ do dịch vụ đặt — decisions #17).
            if (existing.IsActive == activate)
                return await _guard.RejectStateAsync<ShiftDefinitionSaveResultDTO>(
                    requestId, activate ? ReasonAlreadyActive : ReasonAlreadyInactive, activate ? MSG_ALREADY_ACTIVE : MSG_ALREADY_INACTIVE, ct, RebuildUsersAsync);

            var before = existing.IsActive;
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // [Guard] Ngừng dùng ca đang có ca làm việc CHƯA ĐÓNG mà chưa xác nhận ⇒ TỪ CHỐI kèm số ca (KHÔNG lưu theo RequestId — gửi lại cùng mã kèm ConfirmUsed; R-10-09-24, A-241).
                var openShifts = activate ? 0 : (await _shiftRepository.CountOpenByShiftDefinitionAsync([existing.Id], ct)).GetValueOrDefault(existing.Id);
                if (openShifts > 0 && !model.ConfirmUsed)
                {
                    var blocked = APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, OpenShiftsMessage(openShifts), nameof(SetShiftDefinitionActiveCommand.ConfirmUsed));
                    blocked.Data = new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(existing, await CountUsedAsync(existing.Id, ct), ct), OpenShiftCount = openShifts, ResultCode = ShiftDefinitionSaveResultDTO.CodeUsedConfirmRequired };
                    return blocked;
                }

                existing.IsActive = activate;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc mới LUÔN lớn hơn mốc cũ — helper chung (A-145, thay hàm tự viết)
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                await _logService.AddLogAsync(existing.Id, BuildActiveLine(before, activate));
                await _repository.SaveChangesAsync(ct);

                var saved = new ShiftDefinitionSaveResultDTO { Item = await ToDtoAsync(existing, await CountUsedAsync(existing.Id, ct), ct), ResultCode = CommandRequestGuard.CodeOk };
                await _guard.StoreOkAsync(requestId, SerializeForStore(saved), ct);
                return APIResponseWith<ShiftDefinitionSaveResultDTO>.StatusOk(saved);
            }, cancellationToken: ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await _guard.RejectStateAsync<ShiftDefinitionSaveResultDTO>(requestId, ReasonStale, MSG_STATE_CHANGED, ct, RebuildUsersAsync);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, name: null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            return DeadlockReply(activate ? "ReactivateShiftDefinition" : "DeactivateShiftDefinition", requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftDefinitionSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nạp ca của lệnh Sửa / Ngừng dùng / Dùng lại và kiểm khoá lạc quan (R-10-09-16). Tham số: <paramref name="id"/> — Id ca; <paramref name="expected"/> — <c>ExpectedUpdatedDate</c>; <paramref name="requestId"/> — mã đã chuẩn hoá; <paramref name="ct"/> — token huỷ.
    /// Trả về: (ca ĐANG theo dõi, null) khi hợp lệ; (null, lỗi) khi thiếu Id / mốc (KHÔNG lưu), không còn ⇒ «Dữ liệu không tồn tại» (KHÔNG lưu), lệch mốc ⇒ <c>ERR-STATE</c> (LƯU). Ca của khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Tác dụng phụ: một lần đọc CSDL; có thể ghi MỘT dòng <c>CommandRequest</c> (ERR-STATE).
    /// </summary>
    /// <param name="id">Id ca.</param>
    /// <param name="expected">Mốc UpdatedDate lúc mở màn.</param>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca hoặc phản hồi lỗi.</returns>
    private async Task<(ShiftDefinition? Entity, APIResponse<ShiftDefinitionSaveResultDTO>? Error)> LoadForWriteAsync(int? id, DateTime? expected, string requestId, CancellationToken ct)
    {
        if (id is not > 0)
            return (null, APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, MSG_ID_REQUIRED, "Id"));
        if (expected is null)
            return (null, APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, MSG_EXPECTED_REQUIRED, nameof(EditShiftDefinitionCommand.ExpectedUpdatedDate)));

        var existing = await _repository.GetByIdAsync(id.Value, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking; khách sạn khác ⇒ 403
        if (existing is null)
            return (null, APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, ResponseMessages.NotFound));

        // So theo tick (không phân biệt Kind: datetime2 đọc ra Unspecified, JSON giải mã ra Local — decisions #16) bằng helper chung CatalogEditStamp (A-145 thay phép so tay); UpdatedDate NOT NULL nên mốc = UpdatedDate.
        if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, expected.Value))
            return (null, await _guard.RejectStateAsync<ShiftDefinitionSaveResultDTO>(requestId, ReasonStale, MSG_STATE_CHANGED, ct, RebuildUsersAsync));
        return (existing, null);
    }

    /// <summary>
    /// Hàm làm gì: xử lý chỉ mục duy nhất vỡ SAU khi giao dịch đã huỷ: lần gửi song song cùng <c>RequestId</c> đã Thành công ⇒ trả kết quả CŨ; ngược lại (hai ca cùng Tên đồng thời) ⇒ NAME_DUPLICATE, hoặc <c>ERR-STATE</c> khi không có Tên (lệnh Ngừng dùng / Dùng lại).
    /// Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="name"/> — tên đã cắt hoặc null; <paramref name="ct"/> — token huỷ. Trả về: phản hồi phát lại hoặc lỗi. Tác dụng phụ: có thể ghi MỘT dòng <c>CommandRequest</c> (ERR-STATE).
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="name">Tên đã cắt hoặc null.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi phát lại hoặc lỗi.</returns>
    private async Task<APIResponse<ShiftDefinitionSaveResultDTO>> ConflictAsync(string requestId, string? name, CancellationToken ct)
    {
        var replay = await _guard.ReplayAsync<ShiftDefinitionSaveResultDTO>(requestId, MSG_STATE_CHANGED, RebuildUsersAsync, ct);
        if (replay is not null)
            return replay;
        return name is null
            ? await _guard.RejectStateAsync<ShiftDefinitionSaveResultDTO>(requestId, ReasonStale, MSG_STATE_CHANGED, ct, RebuildUsersAsync)
            : NameDuplicate(name);
    }

    /// <summary>
    /// Hàm làm gì: phản hồi khi lệnh ghi bị SQL Server chọn làm nạn nhân deadlock (1205) — giao dịch ĐÃ rollback cả dòng + nhật ký + <c>CommandRequest</c>, KHÔNG ghi gì ⇒ «thử lại» (<see cref="ResponseMessages.ConcurrentWrite"/>), không phải lỗi hệ thống;
    /// KHÔNG lưu theo <c>RequestId</c> nên gửi lại cùng mã vẫn chạy (A-145, khuôn BookingStatus / ComplaintCategory). Tham số: <paramref name="action"/> — tên lệnh (ghi nhật ký kỹ thuật); <paramref name="requestId"/> — mã ý định. Trả về: phản hồi lỗi. Tác dụng phụ: một dòng log Information.
    /// </summary>
    /// <param name="action">Tên lệnh.</param>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <returns>Phản hồi «ghi đồng thời — thử lại».</returns>
    private APIResponse<ShiftDefinitionSaveResultDTO> DeadlockReply(string action, string requestId)
    {
        _logger.LogInformation("Deadlock ở {Action} danh mục ca — giao dịch đã huỷ, báo người dùng thử lại (RequestId {RequestId}).", action, requestId);
        return APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
    }
}
