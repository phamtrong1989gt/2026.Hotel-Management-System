using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ComplaintService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K55 CompensateComplaint (R-13-02-3…19, 32…34; DEV CHỐT 2): hình dạng TRƯỚC giao dịch (ngày mong đợi ⇒ ERR-INPUT, số tiền, lý do, phòng, trang) → giao dịch: RequireSameHotel → so Status / mốc / TransactionId (ERR-STATE)
    /// → Resolved ⇒ COMPLAINT_CLOSED → đền bù hiệu lực ⇒ COMPENSATION_EXISTS → phòng-đơn chưa khai nhóm ⇒ RESERVATION_STATE_UNKNOWN → <see cref="IFolioCompensationPoster"/> (TX-05 của Folio, TRONG giao dịch này; KHÔNG CF-29)
    /// → khoá Complaint (khoá cuối) → so lại (lệch ⇒ hoàn lại cả dòng sổ cái, ERR-STATE) → TransactionId = mã mới → nhật ký CompensateComplaint + «TransactionId» → CommandRequest OK.
    /// [Side-effect] INSERT Transaction (do Folio) + UPDATE Complaint + adm.Log + CommandRequest — MỘT đơn vị nguyên tử.
    /// </remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> Compensate(CompensateComplaintCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateState(model) ?? ValidateCompensate(model), (requestId, timeout) => RunCompensateAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<ComplaintSaveResultDTO>? ValidateCompensate(CompensateComplaintCommand m)
    {
        if (m.ExpectedDate is null || m.ExpectedDate.Value == default)
            return Reject(FolioRules.CodeErrInput, FolioRules.MsgErrInput);   // R-13-02-15: không lấy khoá, không lưu
        if (m.Amount is not { } amount || amount <= 0)
            return RejectField(nameof(m.Amount), "AMOUNT_INVALID", FolioRules.MsgCompensationAmount);
        if (!FolioRules.IsWhole(amount))
            return RejectField(nameof(m.Amount), "AMOUNT_NOT_WHOLE", FolioRules.MsgCompensationWhole);
        var reason = ComplaintRules.Clean(m.Reason);
        if (reason is null)
            return RejectField(nameof(m.Reason), "REASON_REQUIRED", FolioRules.MsgCompensationReason);
        if (reason.Length > ComplaintRules.ReasonMaxLength)
            return RejectField(nameof(m.Reason), "REASON_TOO_LONG", FolioRules.MsgCompensationReasonLong);
        if (m.UseReservationRoomId is not > 0)
            return RejectField(nameof(m.UseReservationRoomId), ComplaintRules.CodeRequired, ComplaintRules.MsgRoomMismatch);
        if (m.Page is null)
            return RejectField(nameof(m.Page), "PAGE_INVALID", FolioRules.MsgPageInvalid);
        return null;
    }

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunCompensateAsync(string requestId, CompensateComplaintCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var id = m.Id!.Value;
        await _complaints.RequireSameHotelAsync(id, ct);
        var probe = await _complaints.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct)
            ?? throw new ComplaintAbortException(ComplaintRules.CodeNotFound, ComplaintRules.MsgNotFound, isState: false);
        EnsureExpected(probe, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, probe.TransactionId, m.ExpectedTransactionId);
        if (!ComplaintRules.IsUnresolved(probe.Status))
            return Reject(ComplaintRules.CodeClosed, ComplaintRules.ClosedMessage("ghi đền bù"));   // R-13-02-3 (1)
        if (await IsEffectiveAsync(probe.TransactionId, ct))
            return Reject(ComplaintRules.CodeCompensationExists, ComplaintRules.MsgCompensationExists);   // R-13-02-3 (2)
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == probe.ReservationId, ct);
        if (rooms.Any(x => !ComplaintRules.IsKnownRoomStatus(x.Status)))
            return Reject(ComplaintRules.CodeStateUnknown, ComplaintRules.MsgStateUnknown);   // R-13-02-5
        // R-13-02-1 / 8 / 9: phòng liên quan và Folio chịu ghi PHẢI là phòng-đơn của CHÍNH đơn khiếu nại (danh sách đọc qua repository có phạm vi) — khác đơn / khách sạn khác ⇒ lỗi theo ô, chưa gọi Folio.
        if (rooms.All(x => x.Id != m.UseReservationRoomId))
            return RejectField(nameof(m.UseReservationRoomId), ComplaintRules.CodeRoomMismatch, ComplaintRules.MsgRoomMismatch);
        if (m.FolioReservationRoomId is { } folioRoom && rooms.All(x => x.Id != folioRoom))
            return RejectField(nameof(m.FolioReservationRoomId), ComplaintRules.CodeRoomMismatch, ComplaintRules.MsgRoomMismatch);

        // CMD-02 chế độ Normal của Folio TRONG giao dịch này (khoá chia sẻ TimeSystem → khoá độc quyền Reservation → GATE-09 phần Folio → INSERT).
        var outcome = await _poster.PostCompensationInTransactionAsync(
            new FolioCompensationRequest(probe.ReservationId, m.UseReservationRoomId!.Value, m.FolioReservationRoomId, m.Page!.Value, m.Amount!.Value, m.Reason!, m.ExpectedDate!.Value), ct);
        if (outcome.IsStateChange)
            throw new ComplaintAbortException(ComplaintRules.CodeReservationEnded, outcome.Message ?? ComplaintRules.MsgReservationEnded, isState: true);   // R-13-02-5 (decisions #19)
        if (!outcome.IsPosted)
            return Reject(outcome.Code ?? FolioRules.CodeErrInput, outcome.Message ?? ComplaintRules.MsgStateChanged, outcome.Field);   // vướng nguyên văn của Folio — chưa ghi gì

        // Khoá CUỐI: Complaint (R-13-02-18). Lệch ⇒ ném ⇒ giao dịch hoàn lại kể cả dòng sổ cái vừa ghi.
        var complaint = await LockForWriteAsync(id, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, timeout, ct);
        EnsureExpected(complaint, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, complaint.TransactionId, m.ExpectedTransactionId);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);

        var before = complaint.TransactionId;
        complaint.TransactionId = outcome.TransactionId;
        Touch(complaint);
        await WriteLogAsync(complaint.Id, $"CompensateComplaint: ghi đền bù {FolioRules.FormatMoney(m.Amount!.Value)} cho khiếu nại {complaint.Id}",
            [$"TransactionId: {ComplaintRules.LogValue(before)} → {outcome.TransactionId}", $"Lý do: {ChangeLogText.Quote(ComplaintRules.Clean(m.Reason))}"]);
        return await SaveOkAsync(requestId, complaint, ct, outcome.BillBalance);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Gắn đền bù đã ghi (R-13-02-22…25): chỉ liên kết, KHÔNG CMD-02 / GATE-09 / ngày hệ thống. Bốn điều kiện của giao dịch qua VW-05; một giao dịch một khiếu nại (UX_Complaint_TransactionId là chốt cuối).</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> LinkCompensation(LinkComplaintTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateState(model) ?? ValidateLink(model), (requestId, timeout) => RunLinkAsync(requestId, model, refund: false, timeout, ct), ct,
            (ComplaintRules.CodeAlreadyLinked, ComplaintRules.MsgCompensationAlreadyLinked));

    /// <inheritdoc />
    /// <remarks>[Rule] Gắn hoàn tiền (R-13-03-22…25): như gắn đền bù trên <c>RefundTransactionId</c>; năm điều kiện (Refund + Total dương + Adjustment + chưa huỷ + chưa gắn).</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> LinkRefund(LinkComplaintTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId, () => ValidateState(model) ?? ValidateLink(model), (requestId, timeout) => RunLinkAsync(requestId, model, refund: true, timeout, ct), ct,
            (ComplaintRules.CodeAlreadyLinked, ComplaintRules.MsgRefundAlreadyLinked));

    private static APIResponse<ComplaintSaveResultDTO>? ValidateLink(LinkComplaintTransactionCommand m)
    {
        if (m.TransactionId is not > 0)
            return RejectField(nameof(m.TransactionId), ComplaintRules.CodeRequired, ComplaintRules.MsgCompensationNotEligible);
        var reason = ComplaintRules.Clean(m.Reason);
        return reason is { Length: > ComplaintRules.ReasonMaxLength } ? RejectField(nameof(m.Reason), "REASON_TOO_LONG", ComplaintRules.MsgLinkReasonTooLong) : null;   // R-13-02-25: tuỳ chọn
    }

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunLinkAsync(string requestId, LinkComplaintTransactionCommand m, bool refund, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(m.Id!.Value, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, timeout, ct);
        var current = refund ? complaint.RefundTransactionId : complaint.TransactionId;
        EnsureExpected(complaint, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, current, m.ExpectedTransactionId);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            return Reject(ComplaintRules.CodeClosed, ComplaintRules.ClosedMessage(refund ? "gắn hoàn tiền" : "gắn đền bù"));
        if (await IsEffectiveAsync(current, ct))
            return refund ? Reject(ComplaintRules.CodeRefundExists, ComplaintRules.MsgRefundExists) : Reject(ComplaintRules.CodeCompensationExists, ComplaintRules.MsgCompensationExists);

        var transactionId = m.TransactionId!.Value;
        var rows = await _transactionView.GetByIdsAsync([transactionId], ct);   // VW-05 — chỉ khách sạn đang mở
        var row = rows.Count == 1 ? rows[0] : null;
        if (row is null || row.ReservationId != complaint.ReservationId || row.IsCancelled || !IsEligible(row, refund))
            return RejectField(nameof(m.TransactionId), ComplaintRules.CodeNotEligible, refund ? ComplaintRules.MsgRefundNotEligible : ComplaintRules.MsgCompensationNotEligible);
        var linkedElsewhere = refund
            ? await _complaints.AnyAsync(x => x.Id != complaint.Id && x.RefundTransactionId == transactionId, ct)
            : await _complaints.AnyAsync(x => x.Id != complaint.Id && x.TransactionId == transactionId, ct);
        if (linkedElsewhere)
            return RejectField(nameof(m.TransactionId), ComplaintRules.CodeAlreadyLinked, refund ? ComplaintRules.MsgRefundAlreadyLinked : ComplaintRules.MsgCompensationAlreadyLinked);

        if (refund)
            complaint.RefundTransactionId = transactionId;
        else
            complaint.TransactionId = transactionId;
        Touch(complaint);
        var column = refund ? "RefundTransactionId" : "TransactionId";
        var lines = new List<string> { $"{column}: {ComplaintRules.LogValue(current)} → {transactionId}" };
        if (ComplaintRules.Clean(m.Reason) is { } reason)
            lines.Add($"Lý do gắn: {ChangeLogText.Quote(reason)}");
        await WriteLogAsync(complaint.Id, $"{(refund ? "LinkRefund" : "LinkCompensation")}: gắn giao dịch {transactionId} vào khiếu nại {complaint.Id}", lines);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Gỡ gắn đền bù (R-13-02-26 / 27): lý do 1–500 bắt buộc; Resolved ⇒ COMPLAINT_CLOSED; trống ⇒ NOT_LINKED; TransactionId = NULL; giao dịch vẫn ở Folio.</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> UnlinkCompensation(UnlinkComplaintTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId,
            () => ValidateState(model) ?? ValidateText(model.Reason, nameof(model.Reason), ComplaintRules.ReasonMaxLength, ComplaintRules.MsgUnlinkReasonRequired, ComplaintRules.MsgUnlinkReasonTooLong),
            (requestId, timeout) => RunUnlinkAsync(requestId, model, refund: false, timeout, ct), ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Gỡ gắn hoàn tiền (R-13-03-26 / 27): như gỡ gắn đền bù trên <c>RefundTransactionId</c>.</remarks>
    public Task<APIResponse<ComplaintSaveResultDTO>> UnlinkRefund(UnlinkComplaintTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync(model.RequestId,
            () => ValidateState(model) ?? ValidateText(model.Reason, nameof(model.Reason), ComplaintRules.ReasonMaxLength, ComplaintRules.MsgUnlinkReasonRequired, ComplaintRules.MsgUnlinkReasonTooLong),
            (requestId, timeout) => RunUnlinkAsync(requestId, model, refund: true, timeout, ct), ct);

    private async Task<APIResponse<ComplaintSaveResultDTO>> RunUnlinkAsync(string requestId, UnlinkComplaintTransactionCommand m, bool refund, TimeSpan timeout, CancellationToken ct)
    {
        var complaint = await LockForWriteAsync(m.Id!.Value, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, timeout, ct);
        var current = refund ? complaint.RefundTransactionId : complaint.TransactionId;
        EnsureExpected(complaint, m.ExpectedStatus!.Value, m.ExpectedUpdatedDate!.Value, current, m.ExpectedTransactionId);
        if (!ComplaintRules.IsUnresolved(complaint.Status))
            return Reject(ComplaintRules.CodeClosed, ComplaintRules.ClosedMessage(refund ? "gỡ gắn hoàn tiền" : "gỡ gắn đền bù"));
        if (current is null)
            return Reject(ComplaintRules.CodeNotLinked, refund ? ComplaintRules.MsgRefundNotLinked : ComplaintRules.MsgCompensationNotLinked);

        if (refund)
            complaint.RefundTransactionId = null;
        else
            complaint.TransactionId = null;
        Touch(complaint);
        var column = refund ? "RefundTransactionId" : "TransactionId";
        await WriteLogAsync(complaint.Id, $"{(refund ? "UnlinkRefund" : "UnlinkCompensation")}: gỡ gắn giao dịch {current} khỏi khiếu nại {complaint.Id}",
            [$"{column}: {current} → trống", $"Lý do gỡ gắn: {ChangeLogText.Quote(ComplaintRules.Clean(m.Reason))}"]);
        return await SaveOkAsync(requestId, complaint, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-02-3…10, 13, 15: mốc + dịch vụ + ngày hệ thống + phòng-đơn + bill (VW-22) + mặc định; mã chặn mở hộp khi không ghi được. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ComplaintCompensationContextDTO>> GetCompensationContext(int id, CancellationToken ct = default)
    {
        try
        {
            var complaint = await _complaints.GetByIdAsync(id, cancellationToken: ct);
            if (complaint is null)
                return APIResponseWith<ComplaintCompensationContextDTO>.WithMessage(false, ComplaintRules.MsgNotFound);
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == complaint.ReservationId, cancellationToken: ct);
            var (raw, rooms) = await RoomsOfAsync(complaint.ReservationId, ct);
            var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCompensation, cancellationToken: ct);
            var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
            var configured = service is { Status: true, BillType: EBillType.Default };
            var today = await _timeSystem.GetAsync(ct);
            var bills = await _balanceView.GetBillsAsync(new FolioBillQuery([complaint.ReservationId], null, 1, FolioRules.MaxPageSize), ct);

            var dto = new ComplaintCompensationContextDTO
            {
                ComplaintId = complaint.Id, Status = complaint.Status, ExpectedUpdatedDate = ComplaintRules.Stamp(complaint), TransactionId = complaint.TransactionId,
                ServiceConfigured = configured, ServiceName = service?.Name, DefaultPrice = service is { Price: > 0 } ? service.Price : null, SystemDate = today?.Date,
                AutoMoveToMain = reservation?.AutoMoveToMain ?? false, Rooms = rooms,
                Bills = bills.IsAccepted ? bills.Items.Select(x => new ComplaintBillDTO { FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page, Balance = x.Balance }).ToList() : [],
            };

            // Mặc định (R-13-02-8…10): phòng liên quan theo khiếu nại nếu thuộc đơn, không thì phòng-đơn Giữ chỗ / Đang ở đầu tiên theo số phòng; Folio của phòng đó nếu Giữ chỗ / Đang ở và AutoMoveToMain tắt, ngược lại sổ quỹ chung;
            // trang = bill dương lớn nhất (bằng nhau thì trang nhỏ hơn), không có bill dương thì trang nhỏ nhất.
            var useRoom = raw.FirstOrDefault(x => x.Id == complaint.ReservationRoomId)
                          ?? raw.Where(x => FolioRules.IsOpenGroup(x.Status)).OrderBy(x => rooms.First(r => r.ReservationRoomId == x.Id).RoomCode ?? "￿", StringComparer.Ordinal).FirstOrDefault();
            dto.DefaultUseReservationRoomId = useRoom?.Id;
            dto.DefaultFolioReservationRoomId = useRoom is not null && FolioRules.IsOpenGroup(useRoom.Status) && !dto.AutoMoveToMain ? useRoom.Id : null;
            var folioBills = dto.Bills.Where(x => x.FolioReservationRoomId == dto.DefaultFolioReservationRoomId).ToList();
            dto.DefaultPage = folioBills.Where(x => x.Balance > 0).OrderByDescending(x => x.Balance).ThenBy(x => x.Page).Select(x => (int?)x.Page).FirstOrDefault()
                              ?? folioBills.OrderBy(x => x.Page).Select(x => (int?)x.Page).FirstOrDefault();

            var effective = await IsEffectiveAsync(complaint.TransactionId, ct);
            (dto.BlockCode, dto.BlockMessage) = true switch
            {
                _ when !ComplaintRules.IsUnresolved(complaint.Status) => (ComplaintRules.CodeClosed, ComplaintRules.ClosedMessage("ghi đền bù")),
                _ when effective => (ComplaintRules.CodeCompensationExists, ComplaintRules.MsgCompensationExists),
                _ when !configured => (ComplaintRules.CodeNotConfigured, ComplaintRules.MsgNotConfigured),
                _ when raw.Any(x => !ComplaintRules.IsKnownRoomStatus(x.Status)) => (ComplaintRules.CodeStateUnknown, ComplaintRules.MsgStateUnknown),
                _ when !raw.Any(x => FolioRules.IsOpenGroup(x.Status)) => (ComplaintRules.CodeReservationEnded, ComplaintRules.MsgReservationEnded),
                _ => ((string?)null, (string?)null),
            };
            return APIResponseWith<ComplaintCompensationContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintCompensationContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-02-22 / 23: giao dịch đền bù hiệu lực của đơn (VW-05) chưa là TransactionId của khiếu nại nào; DateSystem giảm dần. [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<ComplaintTransactionDTO>>> CompensationCandidates(int id, CancellationToken ct = default) => CandidatesAsync(id, EFolioLinkKind.Compensation, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-13-03-23 / 24: giao dịch hoàn tiền (điều chỉnh) hiệu lực của đơn chưa là RefundTransactionId của khiếu nại nào. [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<ComplaintTransactionDTO>>> RefundCandidates(int id, CancellationToken ct = default) => CandidatesAsync(id, EFolioLinkKind.Refund, ct);

    private async Task<APIResponse<List<ComplaintTransactionDTO>>> CandidatesAsync(int id, EFolioLinkKind kind, CancellationToken ct)
    {
        try
        {
            var complaint = await _complaints.GetByIdAsync(id, cancellationToken: ct);
            if (complaint is null)
                return APIResponseWith<List<ComplaintTransactionDTO>>.WithMessage(false, ComplaintRules.MsgNotFound);
            var candidates = await UnlinkedCandidatesAsync(complaint.ReservationId, kind, ct);
            var (_, rooms) = await RoomsOfAsync(complaint.ReservationId, ct);
            var codes = rooms.ToDictionary(x => x.ReservationRoomId, x => x.RoomCode);
            var names = await UserNamesAsync(candidates.Select(x => x.CreatedUser), ct);
            return APIResponseWith<List<ComplaintTransactionDTO>>.StatusOk(candidates.Select(x => ToTransactionDto(x, codes, names)).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ComplaintTransactionDTO>>(ex); }
    }

    /// <summary>Ứng viên VW-05 của đơn trừ giao dịch đã gắn khiếu nại nào đó (cột tương ứng).</summary>
    private async Task<List<FolioTransactionRef>> UnlinkedCandidatesAsync(int reservationId, EFolioLinkKind kind, CancellationToken ct)
    {
        var candidates = await _transactionView.ListLinkCandidatesAsync(reservationId, kind, ct);
        if (candidates.Count == 0)
            return [];
        var ids = candidates.Select(x => x.Id).ToList();
        var linked = kind == EFolioLinkKind.Refund
            ? await _complaints.SearchAsync<int?>(x => x.RefundTransactionId != null && ids.Contains(x.RefundTransactionId.Value), null, x => x.RefundTransactionId, ct)
            : await _complaints.SearchAsync<int?>(x => x.TransactionId != null && ids.Contains(x.TransactionId.Value), null, x => x.TransactionId, ct);
        var taken = linked.Where(x => x is not null).Select(x => x!.Value).ToHashSet();
        return candidates.Where(x => !taken.Contains(x.Id)).ToList();
    }

    /// <summary>So mốc so-sánh-rồi-ghi gồm cột giao dịch đích (R-13-02-19, R-13-03-25) — lệch ⇒ ERR-STATE.</summary>
    private static void EnsureExpected(Complaint complaint, EComplaintStatus expectedStatus, DateTime expectedStamp, int? currentTransaction, int? expectedTransaction)
    {
        if (complaint.Status != expectedStatus || ComplaintRules.Stamp(complaint) != expectedStamp || currentTransaction != expectedTransaction)
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);
    }

    /// <summary>Điều kiện (2)(3) của giao dịch để gắn (R-13-02-23: COMPENSATION + Total âm · R-13-03-23: Refund + Total dương + Adjustment).</summary>
    private static bool IsEligible(FolioTransactionRef row, bool refund)
        => refund
            ? row.PaymentKind == 2 && row.Total > 0 && row.PostMode == 1
            : row.BindingCode == FolioRules.BindingCompensation && row.Total < 0;
}
