using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI của <see cref="RoomBlockService"/>: K78 khoá phòng · K79 gia hạn · K80 đóng khoá. Khoá CHỈ thêm và đóng (R-02-06-6). Chốt cuối là GIAO DỊCH thường + chỉ mục <c>UX_RoomBlock_RoomId_Type_Open</c> (vỡ ⇒ <c>ERR-STATE</c>) — KHÔNG ERR-DAY (A-91 mục 5).
/// Từ 2026-12-26 (đề bài «tồn phòng», dev «ok làm theo mặc định»; R-02-06-12 / 13 / 26): K78 và K79 (làm GIẢM phòng bán) lấy khoá tồn của khách sạn + khoá độc quyền hàng phòng ĐẦU giao dịch ghi rồi chạy GATE-08 TRONG giao dịch; chờ khoá quá hạn ⇒ <c>ERR-BUSY</c>
/// (không lưu theo <c>RequestId</c>). K80 đóng khoá làm TĂNG phòng bán nên KHÔNG khoá.
/// </summary>
public partial class RoomBlockService
{
    /// <summary>
    /// Hàm làm gì: K78 — khoá một phòng (POST CreateRoomBlock). Tham số: <paramref name="model"/> — lệnh (phòng, loại, lý do, ngày, <c>RequestId</c>); <paramref name="ct"/> — token huỷ.
    /// Trả về: khoá vừa ghi + cảnh báo GATE-08 (hộp M5); kết quả CŨ khi cùng <c>RequestId</c> đã Thành công (kể cả khi lần đầu ghi xong giữa chừng — hai lần gửi song song); hoặc lỗi. Tác dụng phụ: ghi <c>RoomBlock</c> + nhật ký «CreateRoomBlock» + EV-21 «đặt» + <c>CommandRequest</c> OK trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh khoá phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả khoá phòng.</returns>
    /// <remarks>
    /// [Rule] Thứ tự (R-02-06-11: tra <c>RequestId</c> TRƯỚC khi ghi): hình dạng lệnh → <c>RequestId</c> đã lưu (OK ⇒ <c>ERR-DUP</c> trả kết quả cũ, không ghi lần hai; ERR-STATE ⇒ đúng câu cũ) → phòng cùng khách sạn (khác ⇒ 403) → ngày hệ thống → luật loại / lý do / ngày (R-02-06-2…5; KHÔNG lưu)
    /// → khoá cùng loại đang hiệu lực ⇒ <c>ERR-STATE</c> «Phòng đã có khoá loại này đang hiệu lực» (LƯU) → giao dịch ghi: khoá tồn + khoá hàng phòng (ngày hệ thống dưới khoá khác ngày đã đọc ⇒ <c>ERR-BUSY</c>, không ghi, không lưu) → GATE-08 TRONG giao dịch, đúng MỘT lần (Chặn / cổng hỏng ⇒ KHÔNG ghi, KHÔNG lưu; Cảnh báo — kể cả ghi chú thiếu tồn — ⇒ vẫn ghi) → ghi. Chỉ mục duy nhất vỡ đồng thời ⇒ cùng <c>ERR-STATE</c>.
    /// </remarks>
    public async Task<APIResponse<RoomBlockSaveResultDTO>> CreateRoomBlock(CreateRoomBlockCommand model, CancellationToken ct = default)
    {
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<RoomBlockSaveResultDTO>(model.RequestId);
            if (shape is not null)
                return shape;
            if (model.RoomId is not > 0)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, "Phòng không được để trống", nameof(CreateRoomBlockCommand.RoomId));
            var requestId = model.RequestId;

            var replay = await _guard.ReplayAsync<RoomBlockSaveResultDTO>(requestId, MSG_OPEN_EXISTS, RebuildUsersAsync, ct);
            if (replay is not null)
                return replay;

            var (room, roomError) = await LoadRoomAsync<RoomBlockSaveResultDTO>(model.RoomId.Value, nameof(CreateRoomBlockCommand.RoomId), ct);
            if (roomError is not null)
                return roomError;
            var (systemDate, dateError) = await RequireSystemDateAsync<RoomBlockSaveResultDTO>(ct);
            if (dateError is not null)
                return dateError;

            var invalid = RoomBlockRules.ValidateNew(model.Type, model.Reason, model.StartDate, model.PlannedEndDate, systemDate);
            if (invalid is { } bad)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, bad.Message, bad.Field);

            var type = model.Type!.Value;
            var start = model.StartDate!.Value.Date;
            var planned = model.PlannedEndDate?.Date;

            var open = await _repository.GetOpenByRoomAsync([room!.Id], ct);
            if (open.Any(x => x.Type == type))
                return await RejectStateAsync(requestId, ReasonOpenExists, MSG_OPEN_EXISTS, ct);

            var block = new RoomBlock
            {
                RoomId = room.Id,
                Type = type,
                Reason = model.Reason,
                StartDate = start,
                PlannedEndDate = planned,
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };

            // Khoá + nhật ký + EV-21 + CommandRequest = nhiều commit → bọc MỘT giao dịch (luật L1); HotelId do repository có phạm vi đóng dấu (= khách sạn của phòng đã kiểm ở trên — R-02-06-1).
            // ĐỀ BÀI «tồn phòng» 2026-12-26 (R-02-06-12 / 13): khoá tồn của khách sạn + khoá độc quyền hàng phòng ĐẦU giao dịch, rồi cổng GATE-08 chạy TRONG giao dịch (đúng MỘT lần) — lệnh xếp phòng / tạo đơn chen vào phải chờ.
            // Chặn / cổng hỏng ⇒ thoát KHÔNG ghi, KHÔNG lưu theo RequestId (như trước); còn lại ghi, Warnings lấy từ chính lần chạy cổng này.
            string? gateMessage = null;
            var result = await _transaction.ExecuteInTransactionAsync<RoomBlockSaveResultDTO?>(async () =>
            {
                RequireSameSystemDate(await _stockLock.LockAsync([room.Id], ct), systemDate);   // Đóng ngày xong trong lúc chờ khoá ⇒ ngày đã đọc là ngày CŨ ⇒ ERR-BUSY, không ghi (bấm lại sẽ chạy với ngày mới)
                var verdict = (await RunBlockGateAsync([room.Id], start, planned, ct)).For(room.Id);
                if (verdict.Verdict == ERoomGateVerdict.Blocked)
                {
                    gateMessage = BlockedMessage(verdict);
                    return null;
                }

                await _repository.AddAsync(block, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(block.Id, CreateLogText(block, room.Code));
                var saved = new RoomBlockSaveResultDTO { Block = await ToDtoAsync(block, systemDate, ct), Warnings = ToWarnings(verdict), ResultCode = CommandRequestGuard.CodeOk };
                await _guard.StoreOkAsync(requestId, SerializeForStore(saved), ct);
                await PublishAsync(block, RoomBlockChangedEvent.Added, previousBlockId: null, ct);   // CUỐI giao dịch: ToDto / Store lỗi ⇒ rollback mà KHÔNG để lại sự kiện đã «phát» (R-02-06-24)
                return saved;
            }, cancellationToken: ct);

            return result is null
                ? APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, gateMessage!)
                : APIResponseWith<RoomBlockSaveResultDTO>.StatusOk(result);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(model.RequestId, ct);
        }
        catch (ReservationLockTimeoutException)
        {
            return BusyResponse();
        }
        catch (ReservationTransactionAbortedException)
        {
            return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);   // giao dịch đã bị CSDL huỷ khi lấy khoá — xử như bế tắc; KHÔNG lưu theo RequestId
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomBlockSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: K79 — gia hạn khoá <c>OutOfOrder</c> chưa đóng (POST ExtendRoomBlock). Tham số: <paramref name="model"/> — lệnh (Id khoá, lý do, ngày cuối mới, <c>RequestId</c>); <paramref name="ct"/> — token huỷ.
    /// Trả về: khoá MỚI + cảnh báo GATE-08; kết quả CŨ khi cùng <c>RequestId</c> đã Thành công (kể cả khi lần đầu ghi xong giữa chừng — hai lần gửi song song); hoặc lỗi. Tác dụng phụ: ĐÓNG khoá cũ (lưu trước) rồi ghi khoá mới + nhật ký + ĐÚNG MỘT EV-21 «gia hạn» + <c>CommandRequest</c> OK trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh gia hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả gia hạn.</returns>
    /// <remarks>
    /// [Rule] Khoá đã đóng ⇒ <c>ERR-STATE</c> «Khoá này đã được đóng»; khoá <c>OutOfService</c> ⇒ <c>ERR-STATE</c> (R-02-06-17) — cả hai LƯU theo <c>RequestId</c>. Ngày mới phải &gt; ngày cuối hiện tại và không trước ngày hệ thống (R-02-06-18; KHÔNG lưu).
    /// Từ 2026-12-26 (đề bài «tồn phòng»; R-02-06-12 / 13 / 26): ĐẦU giao dịch lấy khoá tồn của khách sạn + khoá độc quyền hàng <c>Room</c> (<see cref="IRoomStockLock"/>; ngày hệ thống dưới khoá khác ngày đã đọc ⇒ <c>ERR-BUSY</c>), rồi đọc lại khoá cũ, rồi GATE-08 TRONG giao dịch (đúng MỘT lần; Chặn / cổng hỏng ⇒ thoát KHÔNG ghi, khoá cũ còn mở, KHÔNG lưu <c>RequestId</c>).
    /// Khoá cũ được ĐỌC LẠI đầu giao dịch (đã đóng bởi người khác ⇒ <c>ERR-STATE</c> «Khoá này đã được đóng», lưu theo <c>RequestId</c>, không ghi gì). EV-21 phát CUỐI giao dịch. Khoá cũ đóng TRƯỚC khi khoá mới được ghi (R-02-06-20: chỉ mục duy nhất lọc <c>ActualEndDate</c> trống) nên có HAI lần lưu trong cùng giao dịch; khoá mới <c>StartDate</c> = ngày hệ thống (khoá cũ chưa bắt đầu ⇒ giữ <c>StartDate</c> cũ — R-02-06-19), người tạo = người gia hạn (R-02-06-21).
    /// </remarks>
    public async Task<APIResponse<RoomBlockSaveResultDTO>> ExtendRoomBlock(ExtendRoomBlockCommand model, CancellationToken ct = default)
    {
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<RoomBlockSaveResultDTO>(model.RequestId);
            if (shape is not null)
                return shape;
            if (model.Id is not > 0)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, "Khoá không được để trống", nameof(ExtendRoomBlockCommand.Id));
            var requestId = model.RequestId;

            var replay = await _guard.ReplayAsync<RoomBlockSaveResultDTO>(requestId, MSG_OPEN_EXISTS, RebuildUsersAsync, ct);
            if (replay is not null)
                return replay;

            var old = await _repository.GetByIdAsync(model.Id.Value, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (old is null)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(ExtendRoomBlockCommand.Id));
            var (systemDate, dateError) = await RequireSystemDateAsync<RoomBlockSaveResultDTO>(ct);
            if (dateError is not null)
                return dateError;

            if (old.ActualEndDate is not null)
                return await RejectStateAsync(requestId, ReasonAlreadyClosed, MSG_ALREADY_CLOSED, ct);
            if (old.Type != ERoomBlockType.OutOfOrder)
                return await RejectStateAsync(requestId, ReasonNotExtendable, MSG_NOT_EXTENDABLE, ct);

            var invalid = RoomBlockRules.ValidateExtend(model.Reason, model.NewPlannedEndDate, old.PlannedEndDate, systemDate);
            if (invalid is { } bad)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, bad.Message, bad.Field);

            var (room, roomError) = await LoadRoomAsync<RoomBlockSaveResultDTO>(old.RoomId, nameof(ExtendRoomBlockCommand.Id), ct);
            if (roomError is not null)
                return roomError;

            var newEnd = model.NewPlannedEndDate!.Value.Date;
            var newStart = RoomBlockRules.ExtendStartDate(old.StartDate, systemDate);

            var closeDate = RoomBlockRules.CloseDate(old.StartDate, systemDate);
            var now = AppClock.Now;
            var oldId = old.Id;
            var block = new RoomBlock
            {
                RoomId = old.RoomId,
                Type = old.Type,
                Reason = model.Reason,
                StartDate = newStart,
                PlannedEndDate = newEnd,
                CreatedDate = now,
                CreatedUser = _currentUser.UserId,
            };

            // ĐỀ BÀI «tồn phòng» 2026-12-26 (R-02-06-12 / 13): khoá tồn của khách sạn + khoá độc quyền hàng phòng ĐẦU giao dịch, rồi đọc lại khoá cũ, rồi cổng GATE-08 TRONG giao dịch (đúng MỘT lần); Chặn / cổng hỏng ⇒ thoát KHÔNG ghi, KHÔNG lưu theo RequestId.
            string? gateMessage = null;
            var result = await _transaction.ExecuteInTransactionAsync<RoomBlockSaveResultDTO?>(async () =>
            {
                RequireSameSystemDate(await _stockLock.LockAsync([old.RoomId], ct), systemDate);   // như K78: ngày đổi trong lúc chờ khoá ⇒ ERR-BUSY, khoá cũ còn mở, không lưu RequestId

                // Đối xứng với K80: người khác đóng khoá cũ GIỮA lúc nạp và lúc vào giao dịch ⇒ đọc lại ActualEndDate ĐẦU giao dịch, thấy đã đóng ⇒ thoát (không ghi đè, không ghi khoá mới, không EV-21).
                await _repository.ReloadEntityAsync(old, ct);
                if (old.ActualEndDate is not null)
                    return null;

                var verdict = (await RunBlockGateAsync([old.RoomId], newStart, newEnd, ct)).For(old.RoomId);
                if (verdict.Verdict == ERoomGateVerdict.Blocked)
                {
                    gateMessage = BlockedMessage(verdict);
                    return null;
                }

                old.ActualEndDate = closeDate;
                old.UpdatedDate = now;
                old.UpdatedUser = _currentUser.UserId;
                _repository.Update(old);
                await _logService.AddLogAsync(old.Id, ExtendOldLogText(old, room!.Code));
                await _repository.SaveChangesAsync(ct);   // ĐÓNG khoá cũ TRƯỚC khi khoá mới được ghi (R-02-06-20)

                await _repository.AddAsync(block, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(block.Id, ExtendNewLogText(block, oldId, room.Code));
                var saved = new RoomBlockSaveResultDTO { Block = await ToDtoAsync(block, systemDate, ct), Warnings = ToWarnings(verdict), ResultCode = CommandRequestGuard.CodeOk };
                await _guard.StoreOkAsync(requestId, SerializeForStore(saved), ct);
                await PublishAsync(block, RoomBlockChangedEvent.Extended, oldId, ct);   // CUỐI giao dịch; ĐÚNG MỘT EV-21 thay cho hai (R-02-06-24)
                return saved;
            }, cancellationToken: ct);

            if (result is null && gateMessage is not null)
                return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, gateMessage);   // cổng Chặn: không ghi, không lưu theo RequestId
            return result is null
                ? await RejectStateAsync(requestId, ReasonAlreadyClosed, MSG_ALREADY_CLOSED, ct)   // ERR-STATE: LƯU theo RequestId như các ERR-STATE khác
                : APIResponseWith<RoomBlockSaveResultDTO>.StatusOk(result);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Khoá cũ bị xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ EF ném lỗi đồng thời — nghĩa là «không còn» (không lưu theo RequestId).
            _logger.LogInformation("Khoá {BlockId} không còn khi gia hạn (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(ExtendRoomBlockCommand.Id));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(model.RequestId, ct);
        }
        catch (ReservationLockTimeoutException)
        {
            return BusyResponse();
        }
        catch (ReservationTransactionAbortedException)
        {
            return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);   // giao dịch đã bị CSDL huỷ khi lấy khoá — xử như bế tắc; KHÔNG lưu theo RequestId
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomBlockSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: K80 — đóng khoá, nút «Mở khoá» (POST CloseRoomBlock). Tham số: <paramref name="model"/> — lệnh (Id khoá); <paramref name="ct"/> — token huỷ.
    /// Trả về: khoá đã đóng; «Dữ liệu không tồn tại»; hoặc «Khoá này đã được đóng» (ERR-STATE, KHÔNG lưu — lệnh không mang <c>RequestId</c>). Tác dụng phụ: điền <c>ActualEndDate</c> · <c>UpdatedDate</c> · <c>UpdatedUser</c> + nhật ký «CloseRoomBlock» + EV-21 «đóng» trong MỘT giao dịch.
    /// </summary>
    /// <param name="model">Lệnh đóng khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá đã đóng.</returns>
    /// <remarks>[Rule] <c>ActualEndDate</c> = ngày LỚN HƠN trong hai ngày — ngày hệ thống và ngày của <c>StartDate</c> (R-02-06-15): khoá chưa bắt đầu ⇒ ngày <c>StartDate</c> (hiệu lực rỗng). <c>CreatedUser</c> / <c>CreatedDate</c> không đổi (R-02-06-16). Nạp bản ghi có phạm vi rồi sửa — KHÔNG <c>ExecuteUpdate</c>. Đọc lại <c>ActualEndDate</c> TRONG giao dịch (<c>ReloadEntityAsync</c>) nên hai lần «Mở khoá» đồng thời chỉ đóng MỘT lần (người sau ⇒ <c>ERR-STATE</c>).</remarks>
    public async Task<APIResponse<RoomBlockDTO>> CloseRoomBlock(CloseRoomBlockCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.Id is not > 0)
                return APIResponseWith<RoomBlockDTO>.WithMessage(false, "Khoá không được để trống", nameof(CloseRoomBlockCommand.Id));
            var block = await _repository.GetByIdAsync(model.Id.Value, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (block is null)
                return APIResponseWith<RoomBlockDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(CloseRoomBlockCommand.Id));
            if (block.ActualEndDate is not null)
                return APIResponseWith<RoomBlockDTO>.WithMessage(false, MSG_ALREADY_CLOSED);
            var (systemDate, dateError) = await RequireSystemDateAsync<RoomBlockDTO>(ct);
            if (dateError is not null)
                return dateError;
            var (room, roomError) = await LoadRoomAsync<RoomBlockDTO>(block.RoomId, nameof(CloseRoomBlockCommand.Id), ct);
            if (roomError is not null)
                return roomError;

            var dto = await _transaction.ExecuteInTransactionAsync<RoomBlockDTO?>(async () =>
            {
                // Hai người «Mở khoá» cùng lúc: đọc lại ActualEndDate TRONG giao dịch ghi — người sau thấy khoá đã đóng ⇒ ERR-STATE, không ghi đè, không phát EV-21 / nhật ký lần hai (R-02-06-16).
                await _repository.ReloadEntityAsync(block, ct);
                if (block.ActualEndDate is not null)
                    return null;

                block.ActualEndDate = RoomBlockRules.CloseDate(block.StartDate, systemDate);
                block.UpdatedDate = AppClock.Now;
                block.UpdatedUser = _currentUser.UserId;
                _repository.Update(block);
                await _logService.AddLogAsync(block.Id, CloseLogText(block, room!.Code));
                await _repository.SaveChangesAsync(ct);
                var closed = await ToDtoAsync(block, systemDate, ct);
                await PublishAsync(block, RoomBlockChangedEvent.Closed, previousBlockId: null, ct);   // CUỐI giao dịch (R-02-06-24)
                return closed;
            }, cancellationToken: ct);

            return dto is null
                ? APIResponseWith<RoomBlockDTO>.WithMessage(false, MSG_ALREADY_CLOSED)
                : APIResponseWith<RoomBlockDTO>.StatusOk(dto);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Khoá bị xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng — với bảng này nghĩa là «không còn».
            _logger.LogInformation("Khoá {BlockId} không còn khi đóng (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<RoomBlockDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(CloseRoomBlockCommand.Id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomBlockDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: xử lý chỉ mục duy nhất vỡ (hai khoá cùng loại đồng thời, hoặc lần gửi song song cùng <c>RequestId</c>) SAU khi giao dịch đã huỷ: lần gửi song song đã Thành công ⇒ trả kết quả CŨ; ngược lại <c>ERR-STATE</c> «Phòng đã có khoá loại này đang hiệu lực» và LƯU theo <c>RequestId</c> (R-02-06-9 / 11).
    /// Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="ct"/> — token huỷ. Trả về: phản hồi phát lại hoặc lỗi ERR-STATE. Tác dụng phụ: có thể ghi MỘT dòng <c>CommandRequest</c>.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi phát lại hoặc lỗi ERR-STATE.</returns>
    private async Task<APIResponse<RoomBlockSaveResultDTO>> ConflictAsync(string requestId, CancellationToken ct)
    {
        var replay = await _guard.ReplayAsync<RoomBlockSaveResultDTO>(requestId, MSG_OPEN_EXISTS, RebuildUsersAsync, ct);
        return replay ?? await RejectStateAsync(requestId, ReasonOpenExists, MSG_OPEN_EXISTS, ct);
    }
}
