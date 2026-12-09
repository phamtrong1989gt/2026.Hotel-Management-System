using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần CẬP NHẬT MỘT PHÒNG của <see cref="HousekeepingService"/> (K65 M1 / M2 — F-05-03 R-05-03-7…14, -35…37): giao dịch TX-12 — khoá ĐỘC QUYỀN hàng Room (CF-31 + 5 giây, KHÔNG khoá TimeSystem),
/// chặn phòng ngừng sử dụng, so theo thứ tự KHÔNG ĐỔI → ERR-STATE → ghi; ghi nhật ký từng trường TRƯỚC khi lưu; EV-16 khi trạng thái đổi. Không <c>RequestId</c> (R-05-03-23).
/// </summary>
public partial class HousekeepingService
{
    /// <summary>
    /// Hàm làm gì: K65 M1 — cập nhật trạng thái + ghi chú của một phòng. Tham số: <paramref name="command"/> — lệnh; <paramref name="ct"/> — token huỷ.
    /// Trả về: OK / NO_CHANGE (Status true) hoặc lỗi ERR-STATE / ERR-BUSY / ROOM_INACTIVE / NOT_FOUND / lỗi ô. Tác dụng phụ: xem <see cref="UpdateCoreAsync"/>.
    /// </summary>
    /// <param name="command">Lệnh cập nhật.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    public async Task<APIResponse<HousekeepingUpdateResultDTO>> Update(HousekeepingUpdateCommand command, CancellationToken ct = default)
    {
        try
        {
            if (Validate(command.RoomId, command.HousekeepingStatus, command.ExpectedHousekeepingStatus) is { } invalid)
                return invalid;
            var note = HousekeepingRules.NormalizeNote(command.HousekeepingNote);
            if (note is not null && note.Length > HousekeepingRules.NoteMaxLength)
                return APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, HousekeepingRules.MsgNoteTooLong, nameof(HousekeepingUpdateCommand.HousekeepingNote));
            return await UpdateCoreAsync(command.RoomId!.Value, command.HousekeepingStatus!.Value, note, keepNote: false, command.ExpectedHousekeepingStatus!.Value, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingUpdateResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: K65 M2 — đổi nhanh (GIỮ NGUYÊN ghi chú — R-05-03-14). Tham số: <paramref name="command"/> — lệnh; <paramref name="ct"/> — token huỷ. Trả về / tác dụng phụ: như <see cref="Update"/>.
    /// </summary>
    /// <param name="command">Lệnh đổi nhanh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    public async Task<APIResponse<HousekeepingUpdateResultDTO>> QuickUpdate(HousekeepingQuickUpdateCommand command, CancellationToken ct = default)
    {
        try
        {
            if (Validate(command.RoomId, command.HousekeepingStatus, command.ExpectedHousekeepingStatus) is { } invalid)
                return invalid;
            return await UpdateCoreAsync(command.RoomId!.Value, command.HousekeepingStatus!.Value, note: null, keepNote: true, command.ExpectedHousekeepingStatus!.Value, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingUpdateResultDTO>(ex); }
    }

    /// <summary>Kiểm hình dạng lệnh (che đường gọi thẳng dịch vụ): phòng &gt; 0, hai trạng thái thuộc 0..4 (R-05-03-4). Lỗi không lưu gì.</summary>
    private static APIResponse<HousekeepingUpdateResultDTO>? Validate(int? roomId, EHousekeepingStatus? status, EHousekeepingStatus? expected)
    {
        if (roomId is not > 0)
            return APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, ResponseMessages.NotFound, "RoomId");
        if (status is null)
            return APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusRequired, "HousekeepingStatus");
        if (!HousekeepingRules.IsValidStatus(status))
            return APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusInvalid, "HousekeepingStatus");
        if (!HousekeepingRules.IsValidStatus(expected))
            return APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusInvalid, "ExpectedHousekeepingStatus");
        return null;
    }

    /// <summary>
    /// Hàm làm gì: lõi TX-12 của một phòng. Tham số: phòng; trạng thái chọn; ghi chú đã chuẩn hoá; có giữ ghi chú đang lưu không (đổi nhanh); giá trị mong đợi; token huỷ.
    /// Trả về: phản hồi theo kết cục. Tác dụng phụ: khi ghi — sửa ba cột (ghi chú đổi ⇒ chỉ ghi chú; trạng thái đổi ⇒ + mốc giờ máy chủ), nhật ký từng trường, EV-16 (khi trạng thái đổi), <c>SaveChanges</c> trong giao dịch.
    /// </summary>
    /// <remarks>
    /// [Rule] Thứ tự: phòng của khách sạn (khác ⇒ 403; không còn / ngoài tập hiển thị ⇒ «Dữ liệu không tồn tại») → khoá Room độc quyền (quá hạn ⇒ ERR-BUSY, không ghi) → đọc lại dưới khoá →
    /// ngừng sử dụng ⇒ ROOM_INACTIVE → <see cref="HousekeepingRules.Decide"/> (NO_CHANGE TRƯỚC ERR-STATE — R-05-03-9) → ghi. KHÔNG ghi <c>UpdatedDate</c> / <c>UpdatedUser</c> (R-05-03-3).
    /// </remarks>
    private async Task<APIResponse<HousekeepingUpdateResultDTO>> UpdateCoreAsync(int roomId, EHousekeepingStatus target, string? note, bool keepNote, EHousekeepingStatus expected, CancellationToken ct)
    {
        var before = await _rooms.GetByIdAsync(roomId, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
        if (before is null || !(await HotelZoneIdsAsync(ct)).Contains(before.ZoneId))
            return UpdateReject(HousekeepingRules.CodeNotFound, ResponseMessages.NotFound, new HousekeepingUpdateResultDTO { RoomId = roomId });
        var timeout = HousekeepingRules.LockTimeout((await CurrentHotelAsync(ct))?.GateRunTimeoutSeconds);

        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _rowLock.LockRoomAsync(roomId, timeout, ct))
                    return UpdateReject(HousekeepingRules.CodeNotFound, ResponseMessages.NotFound, new HousekeepingUpdateResultDTO { RoomId = roomId });
                var room = await _rooms.GetByIdAsync(roomId, asNoTracking: false, cancellationToken: ct);
                if (room is null)
                    return UpdateReject(HousekeepingRules.CodeNotFound, ResponseMessages.NotFound, new HousekeepingUpdateResultDTO { RoomId = roomId });
                if (!room.Status)
                    return UpdateReject(HousekeepingRules.CodeRoomInactive, HousekeepingRules.MsgRoomInactive, Snapshot(room));

                var newNote = keepNote ? room.HousekeepingNote : note;
                switch (HousekeepingRules.Decide(room.HousekeepingStatus, room.HousekeepingNote, target, newNote, expected))
                {
                    case HousekeepingDecision.NoChange:
                        var same = Snapshot(room);
                        same.ResultCode = HousekeepingRules.CodeNoChange;
                        return APIResponseWith<HousekeepingUpdateResultDTO>.StatusOk(same, HousekeepingRules.MsgNoChange);
                    case HousekeepingDecision.ErrState:
                        return UpdateReject(HousekeepingRules.CodeErrState, HousekeepingRules.MsgErrState, Snapshot(room));
                }

                var oldNote = HousekeepingRules.NormalizeNote(room.HousekeepingNote);
                if (!keepNote && !string.Equals(oldNote, newNote, StringComparison.Ordinal))
                {
                    room.HousekeepingNote = newNote;   // đổi riêng ghi chú KHÔNG đổi HousekeepingUpdatedAt, KHÔNG EV-16 (R-05-03-7, OQ-M05-024)
                    await _logService.AddLogAsync("Housekeeping", room.Id, HousekeepingRules.NoteLogLine(HousekeepingRules.ActionUpdate, room.Code, oldNote, newNote));
                }
                await HousekeepingStatusWriter.ApplyStatusAsync(room, target, AppClock.Now, HousekeepingRules.ActionUpdate, _logService, _events, null, ct);
                _rooms.Update(room);
                await _rooms.SaveChangesAsync(ct);
                return APIResponseWith<HousekeepingUpdateResultDTO>.StatusOk(Snapshot(room));
            }, cancellationToken: ct);
        }
        catch (HousekeepingLockTimeoutException)
        {
            _logger.LogWarning("Cập nhật buồng phòng: chờ khoá hàng phòng quá hạn ({ResultCode})", HousekeepingRules.CodeErrBusy);
            return UpdateReject(HousekeepingRules.CodeErrBusy, HousekeepingRules.MsgErrBusy, new HousekeepingUpdateResultDTO { RoomId = roomId });
        }
    }

    /// <summary>Ba cột buồng phòng hiện tại của phòng (để hàng / hộp hiện ngay).</summary>
    private static HousekeepingUpdateResultDTO Snapshot(Room room) => new()
    {
        RoomId = room.Id,
        HousekeepingStatus = room.HousekeepingStatus,
        HousekeepingNote = room.HousekeepingNote,
        HousekeepingUpdatedAt = room.HousekeepingUpdatedAt,
    };
}
