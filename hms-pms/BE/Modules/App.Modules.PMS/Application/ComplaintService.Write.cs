using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ComplaintService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K51 CreateComplaint (R-13-01-1…16, 20, 23, 26, 27): kiểm đầu vào TRƯỚC giao dịch → đơn cùng khách sạn → có loại đang Sử dụng → loại đang Sử dụng (đọc lại DƯỚI khoá chia sẻ giữ tới commit, A-145) → phòng-đơn thuộc đơn → trạng thái phòng-đơn đã khai nhóm → cảnh báo trùng mềm (KHÔNG lưu RequestId)
    /// → INSERT (Status 0, RoomId từ phòng-đơn, DateSystem qua VW-01 hoặc trống — không khoá TimeSystem) → nhật ký CreateComplaint (không chép mô tả) → CommandRequest OK. KHÔNG phát EV-15 (hoãn, A-55).
    /// [Side-effect] Một giao dịch.
    /// </remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Create(CreateComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateContent(model.ReservationId, model.ComplaintCategoryId, model.Severity, model.Description), (requestId, timeout) => RunCreateAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<ComplaintSaveResultDTO>? ValidateContent(int? reservationId, int? categoryId, EComplaintSeverity? severity, string? description)
    {
        if (reservationId is not > 0)
            return RejectField(nameof(CreateComplaintCommand.ReservationId), ComplaintRules.CodeRequired, ComplaintRules.MsgReservationRequired);
        if (categoryId is not > 0)
            return RejectField(nameof(CreateComplaintCommand.ComplaintCategoryId), ComplaintRules.CodeRequired, ComplaintRules.MsgCategoryRequired);
        if (severity is not { } level || !Enum.IsDefined(level))
            return RejectField(nameof(CreateComplaintCommand.Severity), ComplaintRules.CodeSeverityInvalid, ComplaintRules.MsgSeverityInvalid);
        var text = ComplaintRules.Clean(description);
        if (text is null)
            return RejectField(nameof(CreateComplaintCommand.Description), ComplaintRules.CodeRequired, ComplaintRules.MsgDescriptionRequired);
        if (text.Length > ComplaintRules.TextMaxLength)
            return RejectField(nameof(CreateComplaintCommand.Description), "DESCRIPTION_TOO_LONG", ComplaintRules.MsgDescriptionTooLong);
        return null;
    }

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunCreateAsync(string requestId, CreateComplaintCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var reservationId = model.ReservationId!.Value;
        var reservation = await RequireReservationAsync(reservationId, ct);
        if (!await _categories.AnyAsync(x => x.Status, ct))
            return Reject(ComplaintRules.CodeNoActiveCategory, ComplaintRules.MsgNoActiveCategory);   // R-13-01-8
        var categoryId = model.ComplaintCategoryId!.Value;
        if (!await IsCategoryUsableLockedAsync(categoryId, timeout, ct))
            return RejectField(nameof(model.ComplaintCategoryId), ComplaintRules.CodeCategoryInactive, ComplaintRules.MsgCategoryInactive);   // R-13-01-7 (A-145: đọc lại DƯỚI khoá giữ tới commit)

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        if (rooms.Any(x => !ComplaintRules.IsKnownRoomStatus(x.Status)))
            return Reject(ComplaintRules.CodeStateUnknown, ComplaintRules.MsgStateUnknown);   // R-13-01-4: từ chối an toàn
        int? roomId = null;
        if (model.ReservationRoomId is { } rrId)
        {
            var room = rooms.FirstOrDefault(x => x.Id == rrId);
            if (room is null)
                return RejectField(nameof(model.ReservationRoomId), ComplaintRules.CodeRoomMismatch, ComplaintRules.MsgRoomMismatch);   // R-13-01-10
            roomId = room.RoomId;   // R-13-01-13: «Phòng lúc ghi»
        }

        if (model.ConfirmDuplicate != true)
        {
            // R-13-01-15: cảnh báo mềm, KHÔNG lưu theo RequestId; không khoá theo đơn (DEV CHỐT 4 / OQ-M13-021).
            var duplicates = await _complaints.GetAllAsync(x => x.ReservationId == reservation.Id && x.ComplaintCategoryId == categoryId
                                                                 && (x.Status == EComplaintStatus.Open || x.Status == EComplaintStatus.InProgress), ct);
            if (duplicates.Count > 0)
            {
                var first = duplicates.Min(x => x.Id);
                var warning = Reject(ComplaintRules.CodeDuplicate, ComplaintRules.DuplicateMessage(first));
                warning.Data.DuplicateComplaintId = first;
                return warning;
            }
        }

        var today = await _timeSystem.GetAsync(ct);   // VW-01, KHÔNG khoá (R-13-01-14)
        var complaint = new Complaint
        {
            ReservationId = reservation.Id, ReservationRoomId = model.ReservationRoomId, RoomId = roomId, ComplaintCategoryId = categoryId, Severity = model.Severity!.Value,
            Description = ComplaintRules.Clean(model.Description)!, Status = EComplaintStatus.Open, DateSystem = today is null ? null : DateOnly.FromDateTime(today.Date),
            CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        };
        await _complaints.AddAsync(complaint, ct);   // HotelId do repository có phạm vi đóng dấu (A-83) = khách sạn của đơn
        await _complaints.SaveChangesAsync(ct);
        await WriteLogAsync(complaint.Id, $"CreateComplaint: ghi khiếu nại {complaint.Id} cho đơn {reservation.BookingReference}",
        [
            $"Đơn: → {reservation.BookingReference}",
            $"Loại khiếu nại: → {(await _categories.FirstOrDefaultAsync(x => x.Id == categoryId, cancellationToken: ct))?.Name}",
            $"Mức độ: → {complaint.Severity.ToDisplayName()}",
            $"Phòng: → {await LogRoomAsync(complaint.ReservationRoomId, ct)}",
        ]);

        var result = new ComplaintSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, ComplaintId = complaint.Id, Status = complaint.Status, UpdatedDate = ComplaintRules.Stamp(complaint),
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<ComplaintSaveResultDTO>.StatusOk(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Sửa (R-13-01-7…13, 17…19, 26, 27): khoá → so Status / mốc (ERR-STATE) → Resolved ⇒ ERR-STATE → loại ĐỔI phải đang Sử dụng (đọc lại DƯỚI khoá chia sẻ giữ tới commit, A-145) → đổi đơn chỉ khi hai cột giao dịch trống (COMPLAINT_LINKED); đơn mới cùng khách sạn
    /// → phòng-đơn: giá trị CŨ không thuộc đơn mới ⇒ đặt trống (R-13-01-18), giá trị khác không thuộc đơn ⇒ RESERVATION_ROOM_MISMATCH → RoomId điền lại khi ReservationRoomId đổi → nhật ký từng trường («Description: đã đổi»). KHÔNG phát EV-15.
    /// </remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Edit(EditComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId,
            () => ValidateState(model) ?? ValidateContent(model.ReservationId, model.ComplaintCategoryId, model.Severity, model.Description),
            (requestId, timeout) => RunEditAsync(requestId, model, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunEditAsync(string requestId, EditComplaintCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(model.Id!.Value, model.ExpectedStatus!.Value, model.ExpectedUpdatedDate!.Value, timeout, ct);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);   // R-13-01-17

        var categoryId = model.ComplaintCategoryId!.Value;
        if (categoryId != complaint.ComplaintCategoryId && !await IsCategoryUsableLockedAsync(categoryId, timeout, ct))
            return RejectField(nameof(model.ComplaintCategoryId), ComplaintRules.CodeCategoryInactive, ComplaintRules.MsgCategoryInactive);   // R-13-01-7 (A-145: đọc lại DƯỚI khoá giữ tới commit)

        var reservationId = model.ReservationId!.Value;
        var reservationChanged = reservationId != complaint.ReservationId;
        if (reservationChanged && (complaint.TransactionId is not null || complaint.RefundTransactionId is not null))
            return RejectField(nameof(model.ReservationId), ComplaintRules.CodeLinked, ComplaintRules.MsgLinked);   // R-13-01-18
        var reservation = await RequireReservationAsync(reservationId, ct);

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var reservationRoomId = model.ReservationRoomId;
        if (reservationRoomId is { } rrId && rooms.All(x => x.Id != rrId))
        {
            if (reservationChanged && rrId == complaint.ReservationRoomId)
                reservationRoomId = null;   // R-13-01-18: phòng-đơn cũ không thuộc đơn mới ⇒ đặt trống cùng RoomId
            else
                return RejectField(nameof(model.ReservationRoomId), ComplaintRules.CodeRoomMismatch, ComplaintRules.MsgRoomMismatch);   // R-13-01-10
        }

        var lines = new List<string>();
        if (categoryId != complaint.ComplaintCategoryId)
        {
            var categoryNames = (await _categories.GetAllAsync(x => x.Id == categoryId || x.Id == complaint.ComplaintCategoryId, ct)).ToDictionary(x => x.Id, x => x.Name);
            lines.Add($"Loại khiếu nại: {categoryNames.GetValueOrDefault(complaint.ComplaintCategoryId)} → {categoryNames.GetValueOrDefault(categoryId)}");
        }
        var severity = model.Severity!.Value;
        if (severity != complaint.Severity)
            lines.Add($"Mức độ: {complaint.Severity.ToDisplayName()} → {severity.ToDisplayName()}");
        if (reservationChanged)
            lines.Add($"Đơn: {(await _reservations.FirstOrDefaultAsync(x => x.Id == complaint.ReservationId, cancellationToken: ct))?.BookingReference} → {reservation.BookingReference}");
        if (reservationRoomId != complaint.ReservationRoomId)
        {
            lines.Add($"Phòng: {await LogRoomAsync(complaint.ReservationRoomId, ct)} → {await LogRoomAsync(reservationRoomId, ct)}");
            complaint.RoomId = reservationRoomId is { } chosen ? rooms.First(x => x.Id == chosen).RoomId : null;   // R-13-01-13: CHỈ điền lại khi phòng-đơn đổi
        }
        var description = ComplaintRules.Clean(model.Description)!;
        if (!string.Equals(description, complaint.Description, StringComparison.Ordinal))
            lines.Add("Mô tả: đã đổi");   // R-13-01-27: KHÔNG chép giá trị cũ / mới

        complaint.ComplaintCategoryId = categoryId;
        complaint.Severity = severity;
        complaint.ReservationId = reservation.Id;
        complaint.ReservationRoomId = reservationRoomId;
        complaint.Description = description;
        Touch(complaint);
        await WriteLogAsync(complaint.Id, $"EditComplaint: sửa khiếu nại {complaint.Id}", lines);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Phân công — thao tác con của K52 (R-13-03-6 / 7 / 16): Open / InProgress (Resolved ⇒ ERR-STATE); trống chỉ khi Open (ASSIGNEE_REQUIRED); người dùng không có / đã khoá ⇒ ASSIGNEE_INVALID. Status KHÔNG đổi;
    /// nhật ký MỘT dòng «AssignedUserId: cũ → mới»; không gửi thông báo.
    /// </remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Assign(AssignComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateState(model), (requestId, timeout) => RunAssignAsync(requestId, model, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunAssignAsync(string requestId, AssignComplaintCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(model.Id!.Value, model.ExpectedStatus!.Value, model.ExpectedUpdatedDate!.Value, timeout, ct);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);
        var assignee = model.AssignedUserId;
        if (assignee is null && complaint.Status == EComplaintStatus.InProgress)
            return RejectField(nameof(model.AssignedUserId), ComplaintRules.CodeAssigneeRequired, ComplaintRules.MsgAssigneeRequired);   // R-13-03-6
        if (assignee is { } userId && (userId <= 0 || !await _users.AnyAsync(x => x.Id == userId && !x.IsLock, ct)))
            return RejectField(nameof(model.AssignedUserId), ComplaintRules.CodeAssigneeInvalid, ComplaintRules.MsgAssigneeInvalid);

        var before = complaint.AssignedUserId;
        complaint.AssignedUserId = assignee;
        Touch(complaint);
        var assigneeNames = await UserNamesAsync(new[] { before ?? 0, assignee ?? 0 }, ct);
        string PersonOf(int? id) => id is { } value ? assigneeNames.GetValueOrDefault(value) ?? "trống" : "trống";
        await WriteLogAsync(complaint.Id, $"Người phụ trách: {PersonOf(before)} → {PersonOf(assignee)}", []);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K52 StartComplaint (R-13-03-8): Status còn Open (khác ⇒ ERR-STATE) và có người phụ trách (không ⇒ NOT_ASSIGNED, không lưu) → InProgress → nhật ký StartComplaint + «Status: 0 → 2».</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Start(ComplaintStateCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateState(model), (requestId, timeout) => RunStartAsync(requestId, model, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunStartAsync(string requestId, ComplaintStateCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(model.Id!.Value, model.ExpectedStatus!.Value, model.ExpectedUpdatedDate!.Value, timeout, ct);
        if (complaint.Status != EComplaintStatus.Open)
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);
        if (complaint.AssignedUserId is null)
            return Reject(ComplaintRules.CodeNotAssigned, ComplaintRules.MsgNotAssigned);

        complaint.Status = EComplaintStatus.InProgress;
        Touch(complaint);
        await WriteLogAsync(complaint.Id, $"StartComplaint: bắt đầu xử lý khiếu nại {complaint.Id}", [$"Trạng thái: {EComplaintStatus.Open.ToDisplayName()} → {EComplaintStatus.InProgress.ToDisplayName()}"]);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K53 ResolveComplaint (R-13-03-9…13, 20): cách xử lý 1–2000 TRƯỚC giao dịch → Open / InProgress (khác ⇒ ERR-STATE) → đọc LẠI dấu ẩn danh (họ tên người đặt VW-04 hoặc Description = «ĐÃ ẨN DANH») ⇒ ghi đè Description + ResolvedNote
    /// → Resolved + ResolvedDate (UTC+7) → nhật ký ResolveComplaint + «Status» + «ResolvedNote: đã đổi» (+ «Description: đã đổi» khi che). Không chặn vì thiếu đền bù (D43).
    /// </remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Resolve(ResolveComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId,
            () => ValidateState(model) ?? ValidateText(model.ResolvedNote, nameof(model.ResolvedNote), ComplaintRules.TextMaxLength, ComplaintRules.MsgResolvedNoteRequired, ComplaintRules.MsgResolvedNoteTooLong),
            (requestId, timeout) => RunResolveAsync(requestId, model, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunResolveAsync(string requestId, ResolveComplaintCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(model.Id!.Value, model.ExpectedStatus!.Value, model.ExpectedUpdatedDate!.Value, timeout, ct);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);

        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == complaint.ReservationId, cancellationToken: ct);
        var masked = reservation?.OrdererFullName == ComplaintRules.Anonymized || complaint.Description == ComplaintRules.Anonymized;   // R-13-03-12: đọc LẠI lúc ghi
        var before = complaint.Status;
        complaint.Status = EComplaintStatus.Resolved;
        complaint.ResolvedNote = masked ? ComplaintRules.Anonymized : ComplaintRules.Clean(model.ResolvedNote)!;
        complaint.ResolvedDate = AppClock.Now;
        var lines = new List<string> { $"Trạng thái: {before.ToDisplayName()} → {EComplaintStatus.Resolved.ToDisplayName()}", "Cách xử lý: đã đổi" };
        if (masked && complaint.Description != ComplaintRules.Anonymized)
        {
            complaint.Description = ComplaintRules.Anonymized;
            lines.Add("Mô tả: đã đổi");
        }
        Touch(complaint);
        await WriteLogAsync(complaint.Id, $"ResolveComplaint: đóng khiếu nại {complaint.Id}", lines);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K54 ReopenComplaint (R-13-03-14, 20, 21): lý do 1–500 TRƯỚC giao dịch → Resolved (khác ⇒ ERR-STATE) → Open, xoá ResolvedNote / ResolvedDate, giữ người phụ trách và hai cột giao dịch → nhật ký ReopenComplaint + lý do + hai dòng «đã xoá».</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Reopen(ReopenComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId,
            () => ValidateState(model) ?? ValidateText(model.Reason, nameof(model.Reason), ComplaintRules.ReasonMaxLength, ComplaintRules.MsgReopenReasonRequired, ComplaintRules.MsgReopenReasonTooLong),
            (requestId, timeout) => RunReopenAsync(requestId, model, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunReopenAsync(string requestId, ReopenComplaintCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(model.Id!.Value, model.ExpectedStatus!.Value, model.ExpectedUpdatedDate!.Value, timeout, ct);
        if (complaint.Status != EComplaintStatus.Resolved)
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);

        complaint.Status = EComplaintStatus.Open;
        complaint.ResolvedNote = null;
        complaint.ResolvedDate = null;
        Touch(complaint);
        await WriteLogAsync(complaint.Id, $"ReopenComplaint: mở lại khiếu nại {complaint.Id}",
        [
            $"Trạng thái: {EComplaintStatus.Resolved.ToDisplayName()} → {EComplaintStatus.Open.ToDisplayName()}",
            $"Lý do mở lại: {ChangeLogText.Quote(ComplaintRules.Clean(model.Reason))}",
            "Cách xử lý: đã xoá",
            "Ngày xử lý xong: đã xoá",
        ]);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <summary>Kiểm hình dạng chung của lệnh đổi khiếu nại (mã, trạng thái đã thấy định nghĩa, mốc) — lỗi không lưu.</summary>
    private static APIResponse<ComplaintSaveResultDTO>? ValidateState(ComplaintStateCommand model)
    {
        if (model.Id is not > 0)
            return Reject(ComplaintRules.CodeNotFound, ComplaintRules.MsgNotFound);
        if (model.ExpectedStatus is not { } status || !Enum.IsDefined(status) || model.ExpectedUpdatedDate is null)
            return Reject(ComplaintRules.CodeRequired, ComplaintRules.MsgStateChanged);
        return null;
    }

    /// <summary>Kiểm ô chữ bắt buộc 1..<paramref name="max"/> ký tự sau khi cắt — lỗi dưới ô, không lưu.</summary>
    private static APIResponse<ComplaintSaveResultDTO>? ValidateText(string? text, string field, int max, string requiredMessage, string tooLongMessage)
    {
        var value = ComplaintRules.Clean(text);
        if (value is null)
            return RejectField(field, ComplaintRules.CodeRequired, requiredMessage);
        return value.Length > max ? RejectField(field, "TOO_LONG", tooLongMessage) : null;
    }

    /// <summary>Đơn của khách sạn đang mở (khác / không còn ⇒ «Không tìm thấy đơn trong khách sạn này» — R-13-01-1); ném để giao dịch dừng.</summary>
    private async Task<Reservation> RequireReservationAsync(int reservationId, CancellationToken ct)
    {
        try
        {
            await _reservations.RequireSameHotelAsync(reservationId, ct);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            throw new ComplaintAbortException(ComplaintRules.CodeHotelMismatch, ComplaintRules.MsgReservationNotFound, isState: false, nameof(CreateComplaintCommand.ReservationId));
        }
        return await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct)
            ?? throw new ComplaintAbortException(ComplaintRules.CodeHotelMismatch, ComplaintRules.MsgReservationNotFound, isState: false, nameof(CreateComplaintCommand.ReservationId));
    }
}
