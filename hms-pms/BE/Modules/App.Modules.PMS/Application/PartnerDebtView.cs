using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt VW-20 (<see cref="IPartnerDebtView"/>) trên <see cref="PartnerDebtReader"/> — cùng công thức với màn của F-08-11.</summary>
public sealed class PartnerDebtView : IPartnerDebtView
{
    private const string CodeListEmpty = "LIST_EMPTY";
    private const string CodeListTooLong = "LIST_TOO_LONG";
    private const string CodeDateRange = "DATE_RANGE_INVALID";

    private readonly PartnerDebtReader _debts;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerReceiptRepository _receipts;
    private readonly ITimeSystemView _timeSystem;

    /// <summary>Khởi tạo view.</summary>
    /// <param name="receivables">Điểm nối Receivable của Folio.</param>
    /// <param name="partners">Repository đối tác (kiểm cùng khách sạn).</param>
    /// <param name="receipts">Repository phiếu.</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    public PartnerDebtView(IFolioReceivableView receivables, IPartnerRepository partners, IPartnerReceiptRepository receipts, IPartnerReceiptAllocationRepository allocations, ITimeSystemView timeSystem)
    {
        _debts = new PartnerDebtReader(receivables, receipts, allocations);
        _partners = partners;
        _receipts = receipts;
        _timeSystem = timeSystem;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-44: AsOfDate trống / sau ngày hệ thống ⇒ ngày hệ thống. R-08-11-45: mã đơn rỗng / &gt; 100 ⇒ từ chối, trùng tính một lần. R-08-11-46: FromDate &gt; ToDate hoặc &gt; 366 ngày ⇒ từ chối.</remarks>
    public async Task<PartnerDebtViewResult> GetAsync(PartnerDebtViewQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var reservationIds = query.ReservationIds?.Distinct().ToHashSet();
        if (reservationIds is { Count: 0 })
            return Refuse(CodeListEmpty, PartnerReceiptRules.MsgListEmpty);
        if (reservationIds is { Count: > PartnerReceiptRules.MaxViewReservations })
            return Refuse(CodeListTooLong, PartnerReceiptRules.MsgListTooLong);
        if (query.FromDate is { } from && query.ToDate is { } to)
        {
            if (from.Date > to.Date)
                return Refuse(CodeDateRange, PartnerReceiptRules.MsgDateFromAfterTo);
            if ((to.Date - from.Date).Days + 1 > PartnerReceiptRules.MaxViewDays)
                return Refuse(CodeDateRange, PartnerReceiptRules.MsgDateRangeTooLong);
        }

        if (await _partners.GetByIdAsync(query.PartnerId, cancellationToken: ct) is null)   // khách sạn khác ⇒ 403 (A-84)
            return Refuse(PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound);
        var today = (await _timeSystem.GetAsync(ct))?.Date.Date ?? DateTime.MinValue;
        var asOf = query.AsOfDate is { } requested && requested.Date <= today ? requested.Date : today;
        var ledger = await _debts.LoadAsync(query.PartnerId, asOf, ct);

        var lines = ledger.Lines.Where(x => reservationIds is null || reservationIds.Contains(x.ReservationId)).ToList();
        var size = Math.Clamp(query.PageSize <= 0 ? PartnerReceiptRules.DefaultPageSize : query.PageSize, 1, PartnerReceiptRules.MaxPageSize);
        var index = Math.Max(query.PageIndex, 1);
        var partnerId = query.PartnerId;
        var receipts = await _receipts.GetAllAsync(x => x.PartnerId == partnerId, ct);
        var listed = receipts.Where(x => x.DateSystem.Date <= asOf && (query.FromDate is null || x.DateSystem.Date >= query.FromDate.Value.Date) && (query.ToDate is null || x.DateSystem.Date <= query.ToDate.Value.Date))
            .OrderBy(x => x.DateSystem).ThenBy(x => x.Id)
            .Select(x => new PartnerDebtViewReceipt(x.Id, x.Kind, x.Amount, x.DateSystem.Date)).ToList();
        return new PartnerDebtViewResult
        {
            IsAccepted = true, Ledger = ledger, Lines = lines.Skip((index - 1) * size).Take(size).ToList(), LineTotal = lines.Count, Receipts = listed,
        };
    }

    private static PartnerDebtViewResult Refuse(string code, string message) => new() { IsAccepted = false, ErrorCode = code, ErrorMessage = message };
}
