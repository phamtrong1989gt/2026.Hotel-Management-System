using System.Data;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Điểm nối hẹp <see cref="IFolioDepositPoster"/> (F-06-02 R-06-02-36…39, dev chốt 2026-12-03): đặt cọc lúc tạo đơn dùng CHUNG luật K15 (<see cref="WritePaymentAsync"/>), chạy TRONG giao dịch TX-01 của MOD-06.</summary>
public partial class FolioService : IFolioDepositPoster
{
    /// <summary>Trang của cọc cấp đơn (R-08-03-8): sổ quỹ chung, bill MAIN trang 1.</summary>
    private const int DepositPage = 1;

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-03-4 (CÙNG hàm <see cref="IsPaymentTypeOf"/> với K15), R-06-02-37 (chọn sẵn theo HSB <c>DEPOSIT</c> → một mục → trống). [Side-effect] Chỉ đọc.</remarks>
    public async Task<FolioDepositChoices> GetDepositChoicesAsync(CancellationToken ct = default)
    {
        var typeIds = (await _serviceTypes.GetAllAsync(x => x.Status && x.Nature == EServiceTypeNature.Payment, ct)).Where(x => IsPaymentTypeOf(x, KindDeposit)).Select(x => x.Id).ToList();
        var services = typeIds.Count == 0 ? [] : await _services.GetAllAsync(x => x.Status && typeIds.Contains(x.ServiceTypeId), ct);
        var options = services.OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new ReservationDepositServiceDTO { Id = x.Id, Name = x.Name, IsCash = x.IsCash, RequirePaymentRef = x.RequirePaymentRef }).ToList();
        var bound = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == HotelServiceBindingCodes.Deposit, cancellationToken: ct);
        int? chosen = bound is not null && options.Any(x => x.Id == bound.ServiceId) ? bound.ServiceId : options.Count == 1 ? options[0].Id : null;
        return new FolioDepositChoices { Services = options, DefaultServiceId = chosen };
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Hình dạng (TRƯỚC khoá): số tiền dương, nguyên đồng, ≤ trần giá (R-08-03-5); mã tham chiếu ≤ 50 ký tự. Rồi trong giao dịch của người gọi: nạp đơn + phòng-đơn (vừa ghi, đã khoá bởi INSERT) → <see cref="WritePaymentAsync"/>
    /// với Kind 1 (Deposit), sổ quỹ chung, trang 1, KHÔNG xác nhận trùng mã (trùng ⇒ chặn). [Side-effect] INSERT <c>Transaction</c> + <c>adm.Log</c> (<c>PostPayment</c>) trong giao dịch của người gọi.
    /// </remarks>
    public async Task<FolioDepositOutcome> PostDepositInTransactionAsync(FolioDepositRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        const string amountField = nameof(Command.PostFolioPaymentCommand.Amount);
        if (request.Amount <= 0)
            return DepositBlocked(FolioRules.CodeErrInput, FolioRules.MsgAmountZero, amountField);
        if (request.Amount > FolioRules.MaxPrice)
            return DepositBlocked(FolioRules.CodeErrInput, FolioRules.MsgPriceLimit, amountField);
        if (!FolioRules.IsWhole(request.Amount))
            return DepositBlocked(FolioRules.CodeErrInput, "Số tiền phải là số nguyên đồng", amountField);
        if (request.PaymentRef is { } reference && reference.Trim().Length > FolioRules.PaymentRefMaxLength)
            return DepositBlocked(FolioRules.CodeErrInput, FolioRules.MsgPaymentRefTooLong, nameof(Command.PostFolioPaymentCommand.PaymentRef));

        var timeout = await LockTimeoutAsync(ct);
        return await _transaction.ExecuteInTransactionAsync(async () =>
        {
            var ctx = await LoadContextAsync(request.ReservationId, ct);
            if (ctx is null)
                return DepositBlocked(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
            var args = new PaymentArgs(string.Empty, request.ReservationId, KindDeposit, request.ServiceId, FolioRoomId: null, DepositPage, request.Amount, request.PaymentRef, Note: null,
                ConfirmDuplicateRef: false, request.SystemDate.Date, OnBehalf: false, Reason: null);
            // Đơn MỘT phòng ⇒ cọc tính cho phòng đó (dev 2026-12-11); nhiều phòng ⇒ chưa gắn, chia sau bằng «Chia cho các phòng».
            var live = ctx.Rooms.Where(x => x.Status is not (EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow)).ToList();
            if (live.Count == 1)
                args = args with { PayFor = FolioRules.PayForRoom, PayForRoomId = live[0].Id };
            var written = await WritePaymentAsync(ctx, request.SystemDate.Date, args, timeout, ct);
            if (written.Halt is { } halt)
                return halt.Response is { } response
                    ? new FolioDepositOutcome { Code = response.Data?.ResultCode is { Length: > 0 } code ? code : null, Message = response.Message, Field = response.Field }
                    : new FolioDepositOutcome { Code = halt.ReasonCode, Message = halt.StateMessage, IsStateChange = true };
            return new FolioDepositOutcome { TransactionId = written.Row!.Id, BillBalance = written.BalanceAfter };
        }, IsolationLevel.ReadCommitted, ct);

        static FolioDepositOutcome DepositBlocked(string code, string message, string? field = null) => new() { Code = code, Message = message, Field = field };
    }
}
