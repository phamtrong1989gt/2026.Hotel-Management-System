using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Ẩn danh hoá (F-03-05, K71) và gộp khách (F-03-07, K72 / CMD-07) — MOD-03 đợt 2 (A-121). Phần lô ẩn danh hoá: <c>CustomerErasureService.Batch.cs</c>.
/// <para>Bất biến: (1) CHỈ khách sạn của vai trò (lệnh mang HotelId khác ⇒ 403; khách khách sạn khác ⇒ 403 qua repository có phạm vi);
/// (2) mọi lần ghi trong MỘT giao dịch <c>Serializable</c> có ĐỌC LẠI hồ sơ và CHẠY LẠI GATE-11 (khung không có khoá hàng độc quyền — decisions #37);
/// (3) nhật ký / log kỹ thuật / <c>ResultJson</c> KHÔNG có giá trị cột cá nhân (R-03-05-18/19, R-03-07-23/31); (4) không hoàn tác, không «bỏ ẩn danh».</para>
/// </summary>
public partial class CustomerErasureService : ICustomerErasureService
{
    private readonly ILogger<CustomerErasureService> _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly ICommandRequestRepository _commandRequests;
    private readonly IBatchOperationRepository _batches;
    private readonly IBatchOperationItemRepository _batchItems;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ICustomerGate _gate;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IEventPublisher _events;
    private readonly ICustomerRowLock _locks;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật (không giá trị cá nhân).</param>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="commandRequests">Repository chống gửi trùng (có phạm vi).</param>
    /// <param name="batches">Repository lô.</param>
    /// <param name="batchItems">Repository dòng lô.</param>
    /// <param name="hotels">Repository khách sạn (CF-10, CF-11).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="gate">GATE-11.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="events">Cổng phát sự kiện (EV-24, EV-26, EV-30).</param>
    /// <param name="locks">Khoá hàng Customer / BatchOperation (A-129 mục 2 / 6).</param>
    public CustomerErasureService(
        ILogger<CustomerErasureService> logger,
        ICustomerRepository repository,
        ICustomerChannelConsentRepository consents,
        ICommandRequestRepository commandRequests,
        IBatchOperationRepository batches,
        IBatchOperationItemRepository batchItems,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ICustomerGate gate,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IEventPublisher events,
        ICustomerRowLock locks)
    {
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _commandRequests = commandRequests;
        _batches = batches;
        _batchItems = batchItems;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _gate = gate;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _events = events;
        _locks = locks;
    }

    // ──────────────────────────────────────────
    // ── F-03-05 · ẨN DANH HOÁ MỘT KHÁCH (K71)
    // ──────────────────────────────────────────

    /// <inheritdoc />
    public async Task<APIResponse<CustomerGateResultDTO>> CheckAnonymize(AnonymizeCustomerCommand command, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            if (command.CustomerId is not { } id)
                return APIResponseWith<CustomerGateResultDTO>.WithMessage(false, CustomerRules.RequiredMessage, nameof(AnonymizeCustomerCommand.CustomerId));
            var customer = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ 403
            if (customer == null)
                return APIResponseWith<CustomerGateResultDTO>.WithMessage(false, ResponseMessages.NotFound);
            if (CustomerRules.IsReadOnly(customer))
                return APIResponseWith<CustomerGateResultDTO>.WithMessage(false, CustomerRules.ReadOnlyMessage);

            return APIResponseWith<CustomerGateResultDTO>.StatusOk(await _gate.RunAsync(ECustomerGateOperation.Anonymize, [id], isBatch: false, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerGateResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: HotelId (403) → RequestId (hình dạng; đã OK ⇒ ERR-DUP, đã ERR-STATE ⇒ câu cũ) → lý do (R-03-05-3) → khách (NOT_FOUND / 403 / CUSTOMER_LOCKED — R-03-05-2) → GATE-11 (chặn ⇒ GATE_BLOCKED, không lưu)
    /// → giao dịch Serializable TX-09 (R-03-05-10): đọc lại + GATE-11 lại; đã đổi / vướng mới ⇒ ERR-STATE (lưu theo RequestId).
    /// [Side-effect] che 7 cột + IsAnonymized (R-03-05-12/13), xoá thật đồng ý (R-03-05-15), UpdatedDate / UpdatedUser (R-03-05-16), 2 dòng nhật ký (R-03-05-18), EV-24 (R-03-05-21), CommandRequest OK — cùng commit hoặc cùng rollback (R-03-05-11).
    /// </remarks>
    public async Task<APIResponse<CustomerAnonymizeResultDTO>> Anonymize(AnonymizeCustomerCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            if (CommandRequestGuard.ValidateRequestId<CustomerAnonymizeResultDTO>(requestId) is { } badId)
                return badId;
            var reason = CustomerErasureRules.NormalizeReason(command.Reason);
            if (CustomerErasureRules.ValidateReason(reason, CustomerErasureRules.MsgAnonymizeReasonRequired) is { } badReason)
                return Refuse<CustomerAnonymizeResultDTO>(badReason.Message, nameof(AnonymizeCustomerCommand.Reason), badReason.Code);
            if (command.CustomerId is not { } id)
                return Refuse<CustomerAnonymizeResultDTO>(CustomerRules.RequiredMessage, nameof(AnonymizeCustomerCommand.CustomerId), CustomerErasureRules.CodeKeepRequired);

            var guard = Guard();
            if (await guard.ReplayAsync<CustomerAnonymizeResultDTO>(requestId, CustomerRules.StateChangedMessage, null, ct) is { } replay)
                return replay;

            var customer = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ 403
            if (customer == null)
                return Refuse<CustomerAnonymizeResultDTO>(ResponseMessages.NotFound, null, null);
            if (CustomerRules.IsReadOnly(customer))
                return Refuse<CustomerAnonymizeResultDTO>(CustomerRules.ReadOnlyMessage, null, CustomerErasureRules.CodeCustomerLocked);

            var gate = await _gate.RunAsync(ECustomerGateOperation.Anonymize, [id], isBatch: false, ct);
            if (gate.HasBlocking)
                return Blocked(CustomerErasureRules.MsgAnonymizeBlocked, new CustomerAnonymizeResultDTO { CustomerId = id, Issues = gate.Issues, TruncatedSources = gate.TruncatedSources });

            var lockTimeout = await LockTimeoutAsync(ct);   // cấu hình Hotel đọc NGOÀI giao dịch (A-129 mục 2)
            var done = await _transaction.ExecuteInTransactionAsync<CustomerAnonymizeResultDTO?>(async () =>
            {
                // [Rule] TX-09: khoá ĐỘC QUYỀN hàng khách có thời hạn (bận ⇒ ERR-BUSY, không lưu), rồi mới đọc lại + chạy lại GATE-11 (R-03-05-10).
                if (!await _locks.LockCustomersAsync([id], lockTimeout, ct))
                    return null;
                var fresh = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
                // [Guard] Hồ sơ vừa bị xoá / ẩn danh / gộp bởi lệnh khác → ERR-STATE.
                if (fresh == null || CustomerRules.IsReadOnly(fresh))
                    return null;
                // [Guard] Chạy lại GATE-11 dưới giao dịch: vướng chặn mới → ERR-STATE (R-03-05-10).
                var again = await _gate.RunAsync(ECustomerGateOperation.Anonymize, [id], isBatch: false, ct);
                if (again.HasBlocking)
                    return null;

                await ApplyAnonymizeAsync(fresh, reason, batchId: null, ct);
                var result = new CustomerAnonymizeResultDTO { CustomerId = id, Issues = again.Issues, TruncatedSources = again.TruncatedSources };
                await guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return result;
            }, cancellationToken: ct);

            return done is null
                ? await guard.RejectStateAsync<CustomerAnonymizeResultDTO>(requestId, CommandRequestGuard.CodeErrState, CustomerRules.StateChangedMessage, ct)
                : APIResponseWith<CustomerAnonymizeResultDTO>.StatusOk(done);
        }
        catch (CustomerLockTimeoutException)
        {
            _logger.LogInformation("Khách {CustomerId} đang bị khoá bởi thao tác khác (ERR-BUSY).", command.CustomerId);
            return Busy<CustomerAnonymizeResultDTO>();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Khách {CustomerId} đã đổi khi ẩn danh hoá.", command.CustomerId);
            return await Guard().RejectStateAsync<CustomerAnonymizeResultDTO>(requestId, CommandRequestGuard.CodeErrState, CustomerRules.StateChangedMessage, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Lần gửi song song cùng RequestId đã lưu trước ⇒ trả kết quả đã lưu (CommandRequestGuard mục 6a).
            return await Guard().ReplayAsync<CustomerAnonymizeResultDTO>(requestId, CustomerRules.StateChangedMessage, null, ct)
                ?? CommandRequestGuard.ErrState<CustomerAnonymizeResultDTO>(CustomerRules.StateChangedMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerAnonymizeResultDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── F-03-07 · GỘP KHÁCH (K72 / CMD-07)
    // ──────────────────────────────────────────

    /// <inheritdoc />
    public async Task<APIResponse<CustomerGateResultDTO>> CheckMerge(MergeCustomerCommand command, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            var (pair, refused) = await LoadPairAsync(command, tracking: false, ct);
            if (refused is { } bad)
                return APIResponseWith<CustomerGateResultDTO>.WithMessage(false, bad.Message, bad.Field);

            return APIResponseWith<CustomerGateResultDTO>.StatusOk(await _gate.RunAsync(ECustomerGateOperation.Merge, [pair!.Value.Keep.Id, pair.Value.Merged.Id], isBatch: false, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerGateResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: HotelId (403) → RequestId tra TRƯỚC khoá (R-03-07-27) → lý do (R-03-07-6) → cặp (KEEP_REQUIRED / INVALID_PAIR / 403 — R-03-07-2/4) → GATE-11 cả hai (R-03-07-8)
    /// → giao dịch Serializable TX-20 (R-03-07-12): đọc lại hai hồ sơ theo Id TĂNG DẦN, so trạng thái mong đợi (UpdatedDate, IsAnonymized, MergedIntoId), chạy lại GATE-11; lệch ⇒ ERR-STATE (lưu).
    /// [Side-effect] hồ sơ bị gộp: MergedIntoId + che 7 cột + IsAnonymized (R-03-07-14), xoá đồng ý (R-03-07-21); hồ sơ giữ: đồng ý chặt nhất (R-03-07-19/20), UpdatedDate (R-03-07-30);
    /// nhật ký R-03-07-22/31; EV-30 (R-03-07-25) — MỘT giao dịch (R-03-07-13). KHÔNG IdDocRevision / EV-24 / EV-29 (R-03-07-16); KHÔNG chép cột cá nhân sang hồ sơ giữ (R-03-07-17).
    /// </remarks>
    public async Task<APIResponse<CustomerMergeResultDTO>> Merge(MergeCustomerCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            if (CommandRequestGuard.ValidateRequestId<CustomerMergeResultDTO>(requestId) is { } badId)
                return badId;

            var guard = Guard();
            if (await guard.ReplayAsync<CustomerMergeResultDTO>(requestId, CustomerRules.StateChangedMessage, null, ct) is { } replay)
                return replay;

            var reason = CustomerErasureRules.NormalizeReason(command.Reason);
            if (CustomerErasureRules.ValidateReason(reason, CustomerErasureRules.MsgMergeReasonRequired) is { } badReason)
                return Refuse<CustomerMergeResultDTO>(badReason.Message, nameof(MergeCustomerCommand.Reason), badReason.Code);

            var (pair, refused) = await LoadPairAsync(command, tracking: false, ct);
            if (refused is { } bad)
                return Refuse<CustomerMergeResultDTO>(bad.Message, bad.Field, bad.Code);
            var keepId = pair!.Value.Keep.Id;
            var mergedId = pair.Value.Merged.Id;

            var gate = await _gate.RunAsync(ECustomerGateOperation.Merge, [keepId, mergedId], isBatch: false, ct);
            if (gate.HasBlocking)
                return Blocked(CustomerErasureRules.MsgMergeBlocked, new CustomerMergeResultDTO { KeepCustomerId = keepId, MergedCustomerId = mergedId, Issues = gate.Issues, TruncatedSources = gate.TruncatedSources });

            var lockTimeout = await LockTimeoutAsync(ct);
            var done = await _transaction.ExecuteInTransactionAsync<CustomerMergeResultDTO?>(async () =>
            {
                // [Rule] TX-20: khoá ĐỘC QUYỀN hai hàng khách theo Id TĂNG DẦN (bận ⇒ ERR-BUSY), rồi đọc lại + so trạng thái mong đợi + chạy lại GATE-11 (R-03-07-12).
                if (!await _locks.LockCustomersAsync([keepId, mergedId], lockTimeout, ct))
                    return null;
                var ordered = new List<Customer>();
                foreach (var cid in new[] { keepId, mergedId }.Order())
                {
                    if (await _repository.GetByIdAsync(cid, asNoTracking: false, cancellationToken: ct) is not { } row)
                        return null;
                    ordered.Add(row);
                }
                var keep = ordered.First(x => x.Id == keepId);
                var merged = ordered.First(x => x.Id == mergedId);
                // [Guard] Trạng thái mong đợi lúc mở hộp (so Ticks qua CatalogEditStamp — không phân biệt Kind).
                if (CustomerRules.IsReadOnly(keep) || CustomerRules.IsReadOnly(merged)
                    || !StampMatches(keep, command.ExpectedKeepUpdatedDate)
                    || !StampMatches(merged, command.ExpectedMergedUpdatedDate))
                    return null;
                var again = await _gate.RunAsync(ECustomerGateOperation.Merge, [keepId, mergedId], isBatch: false, ct);
                if (again.HasBlocking)
                    return null;

                await ApplyMergeAsync(keep, merged, reason, ct);
                var result = new CustomerMergeResultDTO { KeepCustomerId = keepId, MergedCustomerId = mergedId, Issues = again.Issues, TruncatedSources = again.TruncatedSources };
                await guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return result;
            }, cancellationToken: ct);

            return done is null
                ? await guard.RejectStateAsync<CustomerMergeResultDTO>(requestId, CommandRequestGuard.CodeErrState, CustomerRules.StateChangedMessage, ct)
                : APIResponseWith<CustomerMergeResultDTO>.StatusOk(done);
        }
        catch (CustomerLockTimeoutException)
        {
            _logger.LogInformation("Hồ sơ {KeepId} / {MergedId} đang bị khoá bởi thao tác khác (ERR-BUSY).", command.KeepCustomerId, command.MergedCustomerId);
            return Busy<CustomerMergeResultDTO>();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Hồ sơ {KeepId} / {MergedId} đã đổi khi gộp.", command.KeepCustomerId, command.MergedCustomerId);
            return await Guard().RejectStateAsync<CustomerMergeResultDTO>(requestId, CommandRequestGuard.CodeErrState, CustomerRules.StateChangedMessage, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await Guard().ReplayAsync<CustomerMergeResultDTO>(requestId, CustomerRules.StateChangedMessage, null, ct)
                ?? CommandRequestGuard.ErrState<CustomerMergeResultDTO>(CustomerRules.StateChangedMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerMergeResultDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>
    /// Hàm làm gì: GHI ẩn danh hoá trên hồ sơ ĐANG THEO DÕI (trong giao dịch của người gọi) — che 7 cột, xoá đồng ý, 2 dòng nhật ký TRƯỚC khi lưu, rồi phát EV-24.
    /// Tham số: <paramref name="customer"/> — hồ sơ đã đọc lại; <paramref name="reason"/> — lý do đã cắt; <paramref name="batchId"/> — lô (null khi từng khách); <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: UPDATE Customer, DELETE CustomerChannelConsent, 2 dòng adm.Log, EV-24 (bên nhận chạy đồng bộ — decisions #38).
    /// </summary>
    private async Task ApplyAnonymizeAsync(Customer customer, string reason, int? batchId, CancellationToken ct, List<object>? touched = null)
    {
        CustomerErasureRules.Mask(customer);
        customer.UpdatedDate = CatalogEditStamp.Next(customer.UpdatedDate, customer.CreatedDate);
        customer.UpdatedUser = _currentUser.UserId;
        _repository.Update(customer);

        var customerId = customer.Id;
        foreach (var consent in await _consents.SearchAsync(false, x => x.CustomerId == customerId, cancellationToken: ct))
        {
            touched?.Add(consent);
            _consents.Delete(consent);
        }

        await _logService.AddLogAsync(customer.Id, CustomerErasureRules.AnonymizeLogLine(reason));
        await _logService.AddLogAsync(customer.Id, CustomerErasureRules.AnonymizedFlagLine);
        await _repository.SaveChangesAsync(ct);

        await _events.PublishAsync(new CustomerAnonymizedEvent(customer.Id, customer.HotelId, customer.UpdatedDate!.Value, _currentUser.UserId, batchId), ct);
    }

    /// <summary>
    /// Hàm làm gì: GHI gộp trên hai hồ sơ ĐANG THEO DÕI — hồ sơ bị gộp: MergedIntoId + che + xoá đồng ý; hồ sơ giữ: đồng ý chặt nhất; nhật ký trước khi lưu; EV-30.
    /// Tham số: <paramref name="keep"/> / <paramref name="merged"/> — hai hồ sơ; <paramref name="reason"/> — lý do; <paramref name="ct"/> — token huỷ. Trả về: không. Tác dụng phụ: ghi CSDL + nhật ký + sự kiện.
    /// </summary>
    private async Task ApplyMergeAsync(Customer keep, Customer merged, string reason, CancellationToken ct)
    {
        // MỘT mốc chung cho hai hồ sơ, lớn hơn mốc của CẢ HAI (CatalogEditStamp — mốc không lùi khi đồng hồ lùi).
        var now = CatalogEditStamp.Next(new[] { CatalogEditStamp.Of(keep.UpdatedDate, keep.CreatedDate), CatalogEditStamp.Of(merged.UpdatedDate, merged.CreatedDate) }.Max(), keep.CreatedDate);
        var me = _currentUser.UserId;
        var keepId = keep.Id;
        var mergedId = merged.Id;

        var rows = await _consents.SearchAsync(false, x => x.CustomerId == keepId || x.CustomerId == mergedId, cancellationToken: ct);
        var keepLines = new List<string>();
        var mergedLines = new List<string> { CustomerErasureRules.MergeLogLine(keepId, reason), CustomerErasureRules.MergedIntoLine(keepId), CustomerErasureRules.AnonymizedFlagLine };
        foreach (var channel in new[] { ENotificationChannel.Email, ENotificationChannel.Sms })
        {
            var keepRow = rows.FirstOrDefault(x => x.CustomerId == keepId && x.Channel == channel);
            var mergedRow = rows.FirstOrDefault(x => x.CustomerId == mergedId && x.Channel == channel);
            var strictest = CustomerErasureRules.StrictestConsent(keepRow?.IsAllowed, mergedRow?.IsAllowed);
            if (keepRow == null)
            {
                // [Rule] Kênh hồ sơ giữ chưa có dòng ⇒ thêm dòng IsAllowed false, nguồn trống (R-03-07-19).
                await _consents.AddAsync(new CustomerChannelConsent { CustomerId = keepId, Channel = channel, IsAllowed = false, CreatedDate = now, CreatedUser = me }, ct);
            }
            else if (keepRow.IsAllowed != strictest)
            {
                // [Rule] true → false ⇒ ConsentSource về trống (R-03-07-20); giữ nguyên giá trị ⇒ giữ nguồn.
                keepLines.AddRange(CustomerChangeLog.ConsentLines(channel, keepRow.IsAllowed, strictest, keepRow.ConsentSource, null));
                keepRow.IsAllowed = strictest;
                keepRow.ConsentSource = null;
                keepRow.UpdatedDate = now;
                keepRow.UpdatedUser = me;
                _consents.Update(keepRow);
            }
            if (mergedRow != null)
            {
                mergedLines.Add(CustomerErasureRules.ConsentDeletedLine(channel, mergedRow.IsAllowed));
                _consents.Delete(mergedRow);   // R-03-07-21: xoá, KHÔNG tạo lại
            }
        }

        merged.MergedIntoId = keepId;
        CustomerErasureRules.Mask(merged);
        merged.UpdatedDate = now;
        merged.UpdatedUser = me;
        keep.UpdatedDate = now;
        keep.UpdatedUser = me;
        _repository.Update(merged);
        _repository.Update(keep);

        foreach (var line in mergedLines)
            await _logService.AddLogAsync(merged.Id, line);
        await _logService.AddLogAsync(keep.Id, CustomerErasureRules.MergeKeeperLogLine(mergedId));
        foreach (var line in keepLines)
            await _logService.AddLogAsync(keep.Id, line);
        await _repository.SaveChangesAsync(ct);

        await _events.PublishAsync(new CustomerMergedEvent(keepId, mergedId, keep.HotelId, now, me), ct);
    }

    /// <summary>
    /// Hàm làm gì: nạp và kiểm cặp hồ sơ gộp (R-03-07-2/4/5). Tham số: lệnh; theo dõi hay không; token huỷ.
    /// Trả về: cặp (giữ, bị gộp) hoặc lỗi (câu, ô, mã). Tác dụng phụ: chỉ đọc; khách sạn khác ⇒ 403 (repository có phạm vi).
    /// </summary>
    private async Task<((Customer Keep, Customer Merged)? Pair, (string Message, string? Field, string Code)? Refused)> LoadPairAsync(MergeCustomerCommand command, bool tracking, CancellationToken ct)
    {
        if (command.KeepCustomerId is not { } keepId || command.MergedCustomerId is not { } mergedId)
            return (null, (CustomerErasureRules.MsgKeepRequired, nameof(MergeCustomerCommand.KeepCustomerId), CustomerErasureRules.CodeKeepRequired));
        if (keepId == mergedId)
            return (null, (CustomerErasureRules.MsgInvalidPair, nameof(MergeCustomerCommand.MergedCustomerId), CustomerErasureRules.CodeInvalidPair));

        var keep = await _repository.GetByIdAsync(keepId, asNoTracking: !tracking, cancellationToken: ct);       // khách sạn khác ⇒ 403
        var merged = await _repository.GetByIdAsync(mergedId, asNoTracking: !tracking, cancellationToken: ct);   // khách sạn khác ⇒ 403
        if (keep == null || merged == null)
            return (null, (ResponseMessages.NotFound, null, "NOT_FOUND"));
        if (keep.HotelId != merged.HotelId)
            return (null, (CustomerErasureRules.MsgHotelMismatch, null, "HOTEL_MISMATCH"));
        if (CustomerRules.IsReadOnly(keep) || CustomerRules.IsReadOnly(merged))
            return (null, (CustomerErasureRules.MsgInvalidPair, null, CustomerErasureRules.CodeInvalidPair));
        return ((keep, merged), null);
    }

    /// <summary>Hàm làm gì: đối chiếu HotelId của lệnh GHI với khách sạn của vai trò (khác ⇒ ghi vi phạm rồi ném 403 — A-88).</summary>
    private async Task<int> EnsureWriteHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Lệnh mang khách sạn #{hotelId} khác khách sạn của vai trò — chỉ ghi ở khách sạn của vai trò (A-88).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
        return current;
    }

    private CommandRequestGuard Guard() => new(_commandRequests, _transaction, _logger);

    /// <summary>Hàm làm gì: thời hạn chờ khoá hàng khách = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>, trống = 60) + 5 giây (như Complaint) — đọc NGOÀI giao dịch ghi (A-129 mục 2).</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotel = await _hotels.GetByIdAsync(await _hotelContext.RequireHotelIdAsync(ct), cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + CustomerErasureRules.LockGraceSeconds);
    }

    /// <summary>Hàm làm gì: phản hồi ERR-BUSY — KHÔNG lưu theo RequestId (gửi lại được, F-03-05 «ERR-BUSY»).</summary>
    private static APIResponse<T> Busy<T>() where T : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<T>.WithMessage(false, CustomerErasureRules.MsgBusy);
        response.Data = new T { ResultCode = CustomerErasureRules.CodeBusy };
        return response;
    }

    /// <summary>
    /// Hàm làm gì: mốc giao diện gửi cho lệnh gộp có khớp hồ sơ đang lưu không. Hợp đồng MergeCustomerCommand giữ «trống = hồ sơ chưa từng sửa» (FE gửi <c>updatedDate</c> của dòng);
    /// có giá trị ⇒ so bằng <see cref="CatalogEditStamp.Matches"/> (nhận cả mốc <c>CreatedDate</c> của hồ sơ chưa sửa — A-142). Tác dụng phụ: không.
    /// </summary>
    /// <param name="customer">Hồ sơ đã đọc lại dưới khoá.</param>
    /// <param name="expected">Mốc giao diện gửi.</param>
    /// <returns>true khi khớp.</returns>
    private static bool StampMatches(Customer customer, DateTime? expected)
        => expected is { } value ? CatalogEditStamp.Matches(customer.UpdatedDate, customer.CreatedDate, value) : customer.UpdatedDate is null;

    private static APIResponse<T> Refuse<T>(string message, string? field, string? code) where T : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<T>.WithMessage(false, message, field);
        if (code is not null)
            response.Data = new T { ResultCode = code };
        return response;
    }

    private static APIResponse<T> Blocked<T>(string message, T data) where T : class, ICommandRequestResult, new()
    {
        data.ResultCode = CustomerErasureRules.CodeGateBlocked;
        var response = APIResponseWith<T>.WithMessage(false, message);
        response.Data = data;
        return response;
    }
}
