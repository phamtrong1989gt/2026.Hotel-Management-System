using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="RoomBlockService"/> — «Khoá phòng hàng loạt» (R-02-05-36 / 40 / 44; A-91 mục 1) bằng hàng loạt CHUẨN của lõi (<c>BatchActionRequest</c> / <c>BatchActionResult</c>; đồng bộ; xác nhận MỘT lần; kết quả từng phòng; phòng lỗi không hoàn lại phòng khác). Thực thể của lô là <see cref="Room"/> (Id chọn là ID PHÒNG); khoá được ghi bằng <see cref="IRoomBlockRepository"/> trong <c>PerRow</c>.
/// MỖI phòng đúng MỘT giao dịch: executor lõi gọi <c>PerRow</c> rồi <c>SaveChangesAsync</c> lần hai mà KHÔNG bọc giao dịch, nên thân <c>PerRow</c> tự bọc <c>ITransactionExecutor</c> (khoá + nhật ký «CreateRoomBlock» + EV-21 cùng commit / cùng huỷ — không còn <c>RoomBlock</c> mồ côi khi nhật ký / sự kiện lỗi; executor lõi sau này có bọc thì <c>TransactionExecutor</c> chạy thẳng, không lồng).
/// Nhật ký lô = MỘT dòng tổng kết của executor + mỗi khoá MỘT dòng «CreateRoomBlock».
/// </summary>
public partial class RoomBlockService
{
    /// <summary>
    /// Hàm làm gì: khoá phòng HÀNG LOẠT (POST BatchCreate) — MỘT bộ giá trị (loại · lý do · ngày bắt đầu · ngày cuối dự kiến) cho cả lô. Tham số: <paramref name="req"/> — lô phòng + bộ giá trị; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả từng phòng; hoặc lỗi giá trị (loại / lý do / ngày — thông điệp ĐÚNG của F-02-06) TRƯỚC khi chạm phòng nào. Tác dụng phụ: mỗi phòng ghi <c>RoomBlock</c> + nhật ký «CreateRoomBlock» + EV-21 «đặt» + MỘT dòng <c>adm.Log</c> tổng kết.
    /// </summary>
    /// <param name="req">Lô phòng đã chọn + bộ giá trị khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    /// <remarks>
    /// [Rule] Giá trị kiểm bằng <see cref="RoomBlockRules.ValidateNew"/> (cùng luật K78) với ngày hệ thống của khách sạn. GATE-08 (<c>CheckBlockAsync</c>) chạy MỘT lần cho cả tập: Chặn / cổng hỏng ⇒ dòng lỗi GATE_BLOCKED / GATE_UNAVAILABLE kèm thông điệp, phòng khác vẫn xử lý;
    /// Cảnh báo ⇒ vẫn ghi (lần gọi hàng loạt là xác nhận MỘT lần — R-02-05-37), chỉ ghi log máy chủ. Phòng đã có khoá cùng loại đang hiệu lực ⇒ dòng lỗi ERR-STATE. Phòng khách sạn khác ⇒ NOT_FOUND từng dòng (executor có phạm vi).
    /// Lõi băm khoá idempotency CHỈ từ Id đã chọn ⇒ GHÉP hash bộ giá trị vào <c>IdempotencyKey</c> (lessons #12). KHÔNG <c>CommandRequest</c> (khung lô DC-13 hoãn).
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchCreateAsync(RoomBlockBatchCreateRequest req, CancellationToken ct = default)
    {
        try
        {
            var (systemDate, dateError) = await RequireSystemDateAsync<BatchActionResult>(ct);
            if (dateError is not null)
                return dateError;
            var invalid = RoomBlockRules.ValidateNew(req.Type, req.Reason, req.StartDate, req.PlannedEndDate, systemDate);
            if (invalid is { } bad)
                return APIResponseWith<BatchActionResult>.WithMessage(false, bad.Message, bad.Field);

            var type = req.Type!.Value;
            var reason = req.Reason;
            var start = req.StartDate!.Value.Date;
            var planned = req.PlannedEndDate?.Date;

            // Lõi băm khoá idempotency CHỈ từ Id đã chọn: cùng khoá + bộ giá trị KHÁC sẽ bị phát lại kết quả cũ mà không ghi ⇒ ghép hash bộ giá trị vào khoá (lessons #12; khoá trống ⇒ không idempotency).
            if (!string.IsNullOrEmpty(req.IdempotencyKey))
                req.IdempotencyKey = $"{req.IdempotencyKey}|v={RoomBlockRules.BatchValueHash(type, reason, start, planned)}";

            return await _batchExecutor.RunAsync<Room>(req,
                new BatchActionConfig<Room>
                {
                    ActionName = "BatchCreateRoomBlock",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    Validate = async (rooms, ctx, c) => await BatchFailuresAsync(rooms, type, start, planned, c),
                    PerRow = async (room, ctx, c) =>
                    {
                        var block = new RoomBlock
                        {
                            RoomId = room.Id,
                            Type = type,
                            Reason = reason,
                            StartDate = start,
                            PlannedEndDate = planned,
                            CreatedDate = ctx.Now,
                            CreatedUser = ctx.ActorId,
                        };
                        // MỘT giao dịch cho phòng này (R-02-05-40 / 44): lỗi ở nhật ký / sự kiện SAU lần lưu đầu ⇒ huỷ cả khoá của phòng này, dòng kết quả = Lỗi, phòng khác không bị đụng.
                        await _transaction.ExecuteInTransactionAsync(async () =>
                        {
                            await _repository.AddAsync(block, c);
                            await _repository.SaveChangesAsync(c);   // lấy Id cho nhật ký «CreateRoomBlock» (K78) — vẫn TRONG giao dịch của phòng này
                            await _logService.AddLogAsync(block.Id, CreateLogText(block, room.Code));
                            await PublishAsync(block, RoomBlockChangedEvent.Added, previousBlockId: null, c);
                        }, cancellationToken: c);
                    },
                    AuditAction = $"BatchCreate RoomBlock {type} từ {Day(start)} đến {Day(planned)}",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: bước kiểm gom của lô TRƯỚC các giao dịch từng phòng: (1) phòng đã có khoá cùng loại đang hiệu lực ⇒ dòng lỗi ERR-STATE (MỘT truy vấn gom); (2) GATE-08 chạy MỘT lần cho các phòng còn lại — Chặn / cổng hỏng ⇒ dòng lỗi GATE_BLOCKED / GATE_UNAVAILABLE; Cảnh báo ⇒ chỉ ghi log.
    /// Tham số: <paramref name="rooms"/> — các phòng của lô (đã nạp, có phạm vi); loại + khoảng ngày khoá; <paramref name="ct"/> — token huỷ. Trả về: «Id phòng → dòng lỗi». Tác dụng phụ: hai lần đọc CSDL + MỘT lần gọi cổng.
    /// </summary>
    /// <param name="rooms">Các phòng của lô.</param>
    /// <param name="type">Loại khoá.</param>
    /// <param name="startDate">Ngày bắt đầu khoá.</param>
    /// <param name="plannedEndDate">Ngày cuối dự kiến.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng lỗi theo Id phòng.</returns>
    private async Task<Dictionary<int, BatchActionFailure>> BatchFailuresAsync(List<Room> rooms, ERoomBlockType type, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct)
    {
        var failures = new Dictionary<int, BatchActionFailure>();
        var ids = rooms.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return failures;

        var open = await _repository.GetOpenByRoomAsync(ids, ct);   // MỘT truy vấn gom cho cả lô
        foreach (var roomId in open.Where(x => x.Type == type).Select(x => x.RoomId).Distinct())
            failures[roomId] = new BatchActionFailure { Id = roomId, Message = MSG_OPEN_EXISTS, Code = CodeErrState };

        var toCheck = ids.Where(id => !failures.ContainsKey(id)).ToList();
        var gate = await RunBlockGateAsync(toCheck, startDate, plannedEndDate, ct);   // MỘT lần cho cả tập
        foreach (var roomId in toCheck)
        {
            var item = gate.For(roomId);
            if (item.Verdict == ERoomGateVerdict.Blocked)
            {
                var message = BlockedMessage(item);
                failures[roomId] = new BatchActionFailure { Id = roomId, Message = message, Code = message == MSG_GATE_UNAVAILABLE ? CodeGateUnavailable : CodeGateBlocked };
            }
            else if (item.Verdict == ERoomGateVerdict.Warning)
            {
                _logger.LogInformation("GATE-08 cảnh báo khoá hàng loạt: phòng {RoomId} có {Count} đơn trùng — vẫn ghi (xác nhận MỘT lần, R-02-05-37)", roomId, item.Orders?.Count ?? 0);
            }
        }

        return failures;
    }
}
