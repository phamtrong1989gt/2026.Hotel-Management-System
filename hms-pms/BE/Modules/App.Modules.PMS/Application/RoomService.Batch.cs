using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="RoomService"/> — hàng loạt CHUẨN của lõi (<c>BatchActionRequest</c> / <c>BatchActionResult</c>; đồng bộ; xác nhận MỘT lần; kết quả từng phòng; mỗi phòng một giao dịch riêng; phòng lỗi không hoàn lại phòng khác — A-90 mục 2). CHỈ BA thao tác:
/// Đổi loại phòng · Gán ghi chú nâng cao · Ngừng sử dụng. KHÔNG xoá hàng loạt / bật lại hàng loạt (R-02-05-43) và KHÔNG khoá phòng hàng loạt (R-02-05-40 → module #12). Đổi loại và Ngừng sử dụng chạy GATE-08 MỘT lần cho cả tập (bước kiểm gom, R-02-05-36) rồi chạy LẠI cho TỪNG phòng trong giao dịch của phòng đó sau khi lấy khoá tồn + khoá hàng phòng (R-02-05-37, đề bài «tồn phòng» 2026-12-26);
/// mỗi phòng xử lý xong phát EV-31 (<c>BatchId</c> trống). Nhật ký lô = MỘT dòng tổng kết của executor.
/// </summary>
public partial class RoomService
{
    /// <summary>Mã lỗi dòng đã gắn ghi chú (kết quả «Bỏ qua» kèm lý do — R-02-05-38).</summary>
    private const string CodeAlreadyAttached = "ALREADY_ATTACHED";

    /// <summary>Câu «Bỏ qua» của gán ghi chú hàng loạt (câu của BR-M02-105; gắn lẻ ở F-02-08 dùng câu «Phòng đã có ghi chú này»).</summary>
    private const string MSG_ALREADY_ATTACHED = "Đã gắn ghi chú này";

    /// <summary>Mã lỗi dòng khi nhãn đã bị xoá / Ngừng sử dụng giữa lô (bản đọc lại trong giao dịch từng phòng — R-02-08-1; câu như gắn lẻ F-02-08).</summary>
    private const string CodeNoteInactive = "NOTE_INACTIVE";

    /// <summary>
    /// Hàm làm gì: hàng loạt «Đổi loại phòng» — MỘT loại phòng mới cho cả lô (R-02-05-39). Tham số: <paramref name="req"/> — lô + loại phòng mới; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng; hoặc lỗi giá trị (thiếu / không còn / Ngừng sử dụng) TRƯỚC khi chạm dòng nào. Tác dụng phụ: ghi <c>Room.RoomTypeId</c> + EV-31 <c>DOI_LOAI_PHONG</c> từng phòng + MỘT dòng <c>adm.Log</c> tổng kết.
    /// </summary>
    /// <param name="req">Lô phòng đã chọn + <c>RoomTypeId</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    /// <remarks>
    /// [Rule] Loại phòng mới qua <c>RequireSameHotelAsync</c> (khách sạn khác ⇒ 403) và phải đang Sử dụng. GATE-08 chạy MỘT lần cho các phòng THỰC SỰ đổi loại: Chặn (hoặc cổng không trả được) ⇒ dòng lỗi GATE_BLOCKED / GATE_UNAVAILABLE kèm thông điệp, phòng khác vẫn xử lý;
    /// Cảnh báo ⇒ vẫn chạy (lần gọi hàng loạt là xác nhận MỘT lần — R-02-05-37). Phòng đã đúng loại ⇒ coi là xong (idempotent), KHÔNG phát sự kiện. Lõi băm khoá idempotency chỉ từ Id đã chọn ⇒ GHÉP giá trị vào <c>IdempotencyKey</c> (lessons #12).
    /// Từ 2026-12-26 (đề bài «tồn phòng»): cổng cả tập (<c>Validate</c>) chặn MỌI phòng của loại bị thiếu tồn; rồi trong giao dịch của TỪNG phòng: khoá tồn + khoá hàng phòng → chạy LẠI cổng cho phòng đó → mới ghi. Chờ khoá quá hạn ⇒ dòng lỗi ERR-BUSY, phòng khác vẫn chạy.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchChangeRoomTypeAsync(RoomBatchChangeTypeRequest req, CancellationToken ct = default)
    {
        try
        {
            if (req.RoomTypeId is not > 0)
                return APIResponseWith<BatchActionResult>.WithMessage(false, "Loại phòng không được để trống", nameof(RoomBatchChangeTypeRequest.RoomTypeId));
            var roomTypeId = req.RoomTypeId.Value;
            try { await _roomTypeRepository.RequireSameHotelAsync(roomTypeId, ct); }
            catch (HotelReferenceNotFoundException) { return APIResponseWith<BatchActionResult>.WithMessage(false, "Loại phòng không tồn tại", nameof(RoomBatchChangeTypeRequest.RoomTypeId)); }
            var type = (await TypeRowsAsync([roomTypeId], ct)).GetValueOrDefault(roomTypeId);
            if (type is null)
                return APIResponseWith<BatchActionResult>.WithMessage(false, "Loại phòng không tồn tại", nameof(RoomBatchChangeTypeRequest.RoomTypeId));
            if (!type.Status)
                return APIResponseWith<BatchActionResult>.WithMessage(false, $"Loại phòng {type.Code} đã ngừng sử dụng", nameof(RoomBatchChangeTypeRequest.RoomTypeId));

            // Lõi băm khoá idempotency CHỈ từ Id đã chọn: cùng khoá + giá trị KHÁC sẽ bị phát lại kết quả cũ mà không ghi ⇒ ghép giá trị vào khoá (lessons #12; khoá trống ⇒ không idempotency).
            if (!string.IsNullOrEmpty(req.IdempotencyKey))
                req.IdempotencyKey = $"{req.IdempotencyKey}|t={roomTypeId}";

            return await _batchExecutor.RunAsync<Room>(req,
                new BatchActionConfig<Room>
                {
                    ActionName = "BatchChangeRoomType",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    Validate = async (entities, ctx, c) =>
                        await GateFailuresAsync(entities.Where(e => e.RoomTypeId != roomTypeId).Select(e => e.Id).ToList(), ERoomChangeKind.ChangeRoomType, c),
                    IsAlreadyInTargetState = entity => entity.RoomTypeId == roomTypeId,
                    // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng phòng (đọc lại Status loại phòng đích + ghi + sự kiện cùng giao dịch; khuôn lô của lõi, review Room 2026-12-02,
                    // R-02-05-12, decisions #28). Serializable chỉ cho TỪNG phòng, CHƯA cho cả lô (dev chốt); bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE.
                    PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                    {
                        // R-02-05-37 (đề bài «tồn phòng» 2026-12-26): khoá tồn + khoá độc quyền hàng phòng TRƯỚC, rồi chạy LẠI cổng cho đúng phòng này (gồm kiểm tồn theo loại) — Chặn ⇒ dòng lỗi GATE_BLOCKED, phòng khác vẫn chạy.
                        await _stockLock.LockAsync([entity.Id], c);
                        await EnsureGateAllowsAsync(entity.Id, ERoomChangeKind.ChangeRoomType, c);
                        var current = (await TypeRowsAsync([roomTypeId], c)).GetValueOrDefault(roomTypeId);
                        if (current is null || !current.Status)
                            throw new BatchRowException($"Loại phòng {type.Code} đã ngừng sử dụng", "PARENT_INACTIVE");
                        var oldRoomTypeId = entity.RoomTypeId;
                        entity.RoomTypeId = roomTypeId;
                        entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                        entity.UpdatedUser = ctx.ActorId;
                        _repository.Update(entity);
                        await _repository.SaveChangesAsync(c);
                        await PublishAsync(entity, RoomChangedEvent.RoomTypeChanged, oldRoomTypeId, oldCode: null, c);
                    }, System.Data.IsolationLevel.Serializable, c),
                    MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review Room 2026-12-02)
                    AuditAction = $"BatchChangeRoomType Room → {type.Code}",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: hàng loạt «Gán ghi chú nâng cao» — MỘT ghi chú đang Sử dụng cho cả lô (R-02-05-38). Tham số: <paramref name="req"/> — lô + ghi chú; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng; hoặc lỗi giá trị (thiếu / không còn / Ngừng sử dụng) TRƯỚC khi chạm dòng nào. Tác dụng phụ: thêm dòng <c>RoomAdvancedNote</c> + MỘT dòng <c>adm.Log</c> tổng kết.
    /// </summary>
    /// <param name="req">Lô phòng đã chọn + <c>AdvancedNoteId</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    /// <remarks>
    /// [Rule] Ghi chú là danh mục THEO KHÁCH SẠN (A-97): kiểm CÙNG khách sạn TRƯỚC khi chạy lô — ghi chú khách sạn khác ⇒ 403, từ chối CẢ thao tác, không ghi (R-02-05-38); không còn / Ngừng sử dụng ⇒ lỗi dưới ô (R-02-08-1). Phòng ĐÃ có ghi chú ⇒ dòng «Bỏ qua» ALREADY_ATTACHED «Đã gắn ghi chú này» (MỘT truy vấn gom cho cả lô); phòng khác được thêm MỘT dòng nối.
    /// KHÔNG qua GATE-08, KHÔNG xoá ghi chú đã gắn, KHÔNG phát EV-31. Phòng khách sạn khác ⇒ NOT_FOUND từng dòng (executor có phạm vi). Khoá idempotency ghép giá trị (lessons #12).
    /// [Concurrency] Mỗi phòng MỘT giao dịch SERIALIZABLE (khuôn A-141 (2); review lại đợt 2 Lô 5, decisions #32): đọc lại phòng (còn ⇒ không thì NOT_FOUND) + nhãn (còn, cùng khách sạn, đang Sử dụng ⇒ không thì NOTE_INACTIVE «Chỉ gắn được ghi chú đang sử dụng»)
    /// + cặp trùng (ALREADY_ATTACHED) ngay trước khi ghi; dòng lỗi không ghi gì, phòng khác vẫn chạy. Bế tắc 1205 ⇒ dòng CONCURRENT_WRITE qua <c>MapFailure</c>. Serializable từng phòng, CHƯA cho cả lô (như Đổi loại).
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchAssignNoteAsync(RoomBatchAssignNoteRequest req, CancellationToken ct = default)
    {
        try
        {
            if (req.AdvancedNoteId is not > 0)
                return APIResponseWith<BatchActionResult>.WithMessage(false, "Ghi chú không được để trống", nameof(RoomBatchAssignNoteRequest.AdvancedNoteId));
            var noteId = req.AdvancedNoteId.Value;
            // [Guard] Khoá ngoại tới entity theo khách sạn (A-84, R-02-05-38): ghi chú khách sạn khác ⇒ ném 403 trước khi chạm phòng nào; không tồn tại ⇒ false.
            var note = await _advancedNoteRepository.ExistsInSameHotelAsync(noteId, ct)
                ? await _advancedNoteRepository.GetByIdAsync(noteId, cancellationToken: ct)
                : null;
            if (note is null)
                return APIResponseWith<BatchActionResult>.WithMessage(false, "Ghi chú không tồn tại", nameof(RoomBatchAssignNoteRequest.AdvancedNoteId));
            if (!note.Status)
                return APIResponseWith<BatchActionResult>.WithMessage(false, "Chỉ gắn được ghi chú đang sử dụng", nameof(RoomBatchAssignNoteRequest.AdvancedNoteId));

            if (!string.IsNullOrEmpty(req.IdempotencyKey))
                req.IdempotencyKey = $"{req.IdempotencyKey}|n={noteId}";

            return await _batchExecutor.RunAsync<Room>(req,
                new BatchActionConfig<Room>
                {
                    ActionName = "BatchAssignNote",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    Validate = async (entities, ctx, c) =>
                    {
                        var attached = await _roomNoteRepository.GetRoomIdsWithNoteAsync(entities.Select(e => e.Id).ToList(), noteId, c);   // MỘT truy vấn gom cho cả lô
                        return entities.Where(e => attached.Contains(e.Id))
                            .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = MSG_ALREADY_ATTACHED, Code = CodeAlreadyAttached });
                    },
                    // Lô không Atomic ⇒ PerRow NGOÀI giao dịch của lõi ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng phòng (khuôn lô Đổi loại — A-141 (2); review lại đợt 2 Lô 5, Room decisions #32):
                    // ĐỌC LẠI phòng (còn) + nhãn (còn, CÙNG khách sạn — repository có phạm vi, đang Sử dụng; đọc bằng phép chiếu để không dính bản đã theo dõi) + cặp trùng, rồi ghi + lưu cùng giao dịch ⇒
                    // Xoá / Ngừng nhãn hay Xoá phòng chen vào phải chờ, hoặc dòng này thấy đã mất / đã Ngừng ⇒ dòng lỗi, KHÔNG có dòng nối mồ côi. Bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE.
                    PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                    {
                        if (!await _repository.AnyAsync(x => x.Id == entity.Id, c))
                            throw new BatchRowException(ResponseMessages.NotFound, "NOT_FOUND");
                        var current = (await _advancedNoteRepository.SearchAsync(x => x.Id == noteId, select: x => new { x.Id, x.Status }, cancellationToken: c)).FirstOrDefault();
                        if (current is null || !current.Status)
                            throw new BatchRowException("Chỉ gắn được ghi chú đang sử dụng", CodeNoteInactive);
                        if (await _roomNoteRepository.AnyAsync(x => x.RoomId == entity.Id && x.AdvancedNoteId == noteId, c))
                            throw new BatchRowException(MSG_ALREADY_ATTACHED, CodeAlreadyAttached);
                        await _roomNoteRepository.AddAsync(new RoomAdvancedNote { RoomId = entity.Id, AdvancedNoteId = noteId }, c);
                        await _roomNoteRepository.SaveChangesAsync(c);
                    }, System.Data.IsolationLevel.Serializable, c),
                    MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE (review Room 2026-12-02)
                    AuditAction = $"BatchAssignNote Room → {note.Code}",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: hàng loạt «Ngừng sử dụng» (R-02-05-39) — không tham số. Tham số: <paramref name="req"/> — lô phòng đã chọn; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng. Tác dụng phụ: ghi <c>Room.Status</c> = false + EV-31 <c>NGUNG_SU_DUNG</c> từng phòng + MỘT dòng <c>adm.Log</c> tổng kết.
    /// </summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    /// <remarks>
    /// [Rule] Phòng đã Ngừng sử dụng ⇒ coi là xong (idempotent), không sự kiện. GATE-08 (<c>Deactivate</c>) chạy MỘT lần cho các phòng đang Sử dụng: Chặn / cổng hỏng ⇒ dòng lỗi GATE_BLOCKED / GATE_UNAVAILABLE; Cảnh báo ⇒ vẫn chạy.
    /// Bước cảnh báo «còn tham chiếu» (<c>CountReferencesBatch</c> + MỘT hộp chung — R-02-05-15, recipe B24) là của giao diện — máy chủ KHÔNG ép cờ xác nhận [AI-PROPOSED, như Floor / Service].
    /// Từ 2026-12-26 (đề bài «tồn phòng»): như Đổi loại — <c>Validate</c> chặn mọi phòng của loại thiếu tồn; mỗi phòng một giao dịch: khoá tồn + khoá hàng phòng → chạy LẠI cổng cho phòng đó → ghi + lưu + sự kiện cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            return await _batchExecutor.RunAsync<Room>(req,
                new BatchActionConfig<Room>
                {
                    ActionName = "BatchDeactivate",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    Validate = async (entities, ctx, c) =>
                        await GateFailuresAsync(entities.Where(e => e.Status).Select(e => e.Id).ToList(), ERoomChangeKind.Deactivate, c),
                    IsAlreadyInTargetState = entity => !entity.Status,
                    // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng phòng (khuôn lô Đổi loại; đề bài «tồn phòng» 2026-12-26, R-02-05-37): khoá tồn + khoá độc quyền hàng phòng TRƯỚC,
                    // chạy LẠI cổng cho đúng phòng này (gồm kiểm tồn theo loại — Chặn ⇒ dòng lỗi GATE_BLOCKED), rồi mới ghi + lưu + sự kiện cùng giao dịch. Bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE; chờ khoá quá hạn ⇒ dòng ERR-BUSY.
                    PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                    {
                        await _stockLock.LockAsync([entity.Id], c);
                        await EnsureGateAllowsAsync(entity.Id, ERoomChangeKind.Deactivate, c);
                        entity.Status = false;
                        entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                        entity.UpdatedUser = ctx.ActorId;
                        _repository.Update(entity);
                        await _repository.SaveChangesAsync(c);
                        await PublishAsync(entity, RoomChangedEvent.Deactivated, oldRoomTypeId: null, oldCode: null, c);
                    }, System.Data.IsolationLevel.Serializable, c),
                    MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review Room 2026-12-02)
                    AuditAction = "BatchDeactivate Room",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: chạy GATE-08 MỘT lần cho các phòng sắp đổi và đổi các mục Chặn thành dòng lỗi của lô (R-02-05-36): mã GATE_BLOCKED, hoặc GATE_UNAVAILABLE khi cổng không trả được (R-02-05-10). Cảnh báo mềm KHÔNG chặn (lần gọi hàng loạt là xác nhận MỘT lần).
    /// </summary>
    /// <param name="roomIds">Các phòng THỰC SỰ sẽ đổi (đã bỏ phòng đã ở đúng trạng thái đích).</param>
    /// <param name="kind">Loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>«Id phòng → dòng lỗi» cho các phòng bị Chặn.</returns>
    private async Task<Dictionary<int, BatchActionFailure>> GateFailuresAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct)
    {
        var failures = new Dictionary<int, BatchActionFailure>();
        if (roomIds.Count == 0)
            return failures;
        var result = await RunGateAsync(roomIds, kind, ct);
        foreach (var id in roomIds)
        {
            var item = result.For(id);
            if (item.Verdict != ERoomGateVerdict.Blocked)
                continue;
            var message = string.IsNullOrWhiteSpace(item.Message) ? MSG_GATE_BLOCKED : item.Message;
            failures[id] = new BatchActionFailure { Id = id, Message = message, Code = message == MSG_GATE_UNAVAILABLE ? "GATE_UNAVAILABLE" : CodeGateBlocked };
        }

        return failures;
    }
}
