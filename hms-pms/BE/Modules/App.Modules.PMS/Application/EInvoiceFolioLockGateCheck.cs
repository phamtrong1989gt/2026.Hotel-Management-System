using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-07 / GATE-09 — bên đăng ký PHẦN HOÁ ĐƠN của MOD-09 (F-09-06 R-09-06-44, 45; DEV CHỐT 2a của #35, A-147): Folio hỏi khi huỷ / chuyển giao dịch và khi ghi giao dịch tiền.
/// Bill «trong hoá đơn còn hiệu lực» = có dòng <c>EInvoiceReservation</c> <c>IsLocked</c> true của hoá đơn KHÔNG ở Nháp / Đã huỷ / Đã thay thế (Đã ký, Đã phát hành, Đã điều chỉnh vẫn chặn — R-09-06-29, 44).
/// Đọc DƯỚI khoá Reservation mà Folio đang giữ (ký hoá đơn khoá X cùng hàng — TX-15). CHỈ ĐỌC, repository có phạm vi khách sạn (H1). Cùng cách lọc với GATE-12 (<see cref="EInvoiceReservationUndoGateCheck"/>).
/// </summary>
public sealed class EInvoiceFolioLockGateCheck : IFolioInvoiceLockGate
{
    /// <summary>Mã vướng huỷ giao dịch nằm trong hoá đơn (R-09-06-44).</summary>
    public const string CodeTransactionInInvoice = "GIAO_DICH_TRONG_HOA_DON";

    /// <summary>Mã vướng bill nằm trong hoá đơn (R-09-06-44 chuyển, R-09-06-45 ghi).</summary>
    public const string CodeBillInInvoice = "BILL_TRONG_HOA_DON";

    private static readonly EInvoiceStatus[] NotBlocking = [EInvoiceStatus.Draft, EInvoiceStatus.Cancelled, EInvoiceStatus.Replaced];

    private readonly IReservationRoomRepository? _reservationRooms;
    private readonly IRoomRepository? _rooms;
    private readonly IRoomTypeRepository? _roomTypes;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceRepository _invoices;

    /// <summary>Hàm làm gì: dựng bên kiểm. Tham số: bảng bill trong hoá đơn; hoá đơn (cả hai có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="invoiceBills">Dòng <c>EInvoiceReservation</c>.</param>
    /// <param name="invoices">Hoá đơn (đọc trạng thái + số).</param>
    public EInvoiceFolioLockGateCheck(IEInvoiceReservationRepository invoiceBills, IEInvoiceRepository invoices,
        IReservationRoomRepository? reservationRooms = null, IRoomRepository? rooms = null, IRoomTypeRepository? roomTypes = null)
    {
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _roomTypes = roomTypes;
        _invoiceBills = invoiceBills;
        _invoices = invoices;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-44: huỷ ⇒ mỗi giao dịch vướng một dòng <c>GIAO_DICH_TRONG_HOA_DON</c>; chuyển ⇒ bill nguồn / đích vướng <c>BILL_TRONG_HOA_DON</c> (mỗi bill một dòng). [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<FolioInvoiceLockIssue>> CheckTransactionsAsync(FolioInvoiceLockOperation operation, IReadOnlyCollection<FolioInvoiceLockTransaction> transactions, FolioInvoiceBill? target, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        var bills = transactions.Select(x => x.Bill).ToList();
        if (operation != FolioInvoiceLockOperation.Cancel && target is not null)
            bills.Add(target);
        var live = await LiveInvoicesAsync(bills, ct);
        if (live.Count == 0)
            return [];

        var names = await NamesAsync(bills, ct);
        var issues = new List<FolioInvoiceLockIssue>();
        if (operation == FolioInvoiceLockOperation.Cancel)
        {
            foreach (var tx in transactions.OrderBy(x => x.TransactionId))
            {
                if (live.TryGetValue(tx.Bill, out var number))
                    issues.Add(new FolioInvoiceLockIssue(CodeTransactionInInvoice,
                        $"Giao dịch {tx.TransactionId} nằm trong bill {names.Folio(tx.Bill.FolioReservationRoomId)}, trang {tx.Bill.Page} của hoá đơn {number} còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn trước",
                        tx.TransactionId));
            }

            return issues;
        }

        foreach (var bill in bills.Distinct())
        {
            if (live.TryGetValue(bill, out var number))
                issues.Add(new FolioInvoiceLockIssue(CodeBillInInvoice,
                    $"Bill {names.Folio(bill.FolioReservationRoomId)}, trang {bill.Page} nằm trong hoá đơn {number} còn hiệu lực, không chuyển vào hoặc ra khỏi bill này được",
                    transactions.Where(x => x.Bill == bill).Select(x => (int?)x.TransactionId).FirstOrDefault()));
        }

        return issues;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-45: mọi loại giao dịch, cả chế độ Normal và Adjustment (số dư bill đã chốt khi ký). [Side-effect] Chỉ đọc.</remarks>
    public async Task<FolioInvoiceLockIssue?> CheckPostAsync(FolioInvoiceBill target, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        var live = await LiveInvoicesAsync([target], ct);
        var names = live.Count == 0 ? PmsRoomLabels.Empty : await NamesAsync([target], ct);
        return live.TryGetValue(target, out var number)
            ? new FolioInvoiceLockIssue(CodeBillInInvoice, $"Bill {names.Folio(target.FolioReservationRoomId)}, trang {target.Page} đã nằm trong hoá đơn {number} còn hiệu lực, hãy ghi vào bill khác")
            : null;
    }

    /// <summary>
    /// Hàm làm gì: bill nào (trong <paramref name="bills"/>) nằm trong hoá đơn còn hiệu lực, kèm số hoá đơn («chưa có số» khi trống). Hai lần đọc dạng tập (bill khoá theo đơn, hoá đơn theo Id).
    /// Tham số: các bill; token huỷ. Trả về: bill → số hoá đơn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<PmsRoomLabels> NamesAsync(IReadOnlyCollection<FolioInvoiceBill> bills, CancellationToken ct)
    {
        var ids = bills.Where(x => x.FolioReservationRoomId != null).Select(x => x.FolioReservationRoomId!.Value).Distinct().ToList();
        if (ids.Count == 0 || _reservationRooms is null || _rooms is null)
            return PmsRoomLabels.Empty;
        return await PmsRoomLabels.LoadAsync(await _reservationRooms.GetAllAsync(x => ids.Contains(x.Id), ct), _rooms, _roomTypes, ct);
    }

    private async Task<Dictionary<FolioInvoiceBill, string>> LiveInvoicesAsync(IReadOnlyCollection<FolioInvoiceBill> bills, CancellationToken ct)
    {
        var reservationIds = bills.Select(x => x.ReservationId).Distinct().ToList();
        if (reservationIds.Count == 0)
            return [];
        var wanted = bills.ToHashSet();
        var locked = (await _invoiceBills.SearchAsync(x => reservationIds.Contains(x.ReservationId) && x.IsLocked,
                select: x => new { x.EInvoiceId, x.ReservationId, x.FolioReservationRoomId, x.Page }, cancellationToken: ct))
            .Select(x => (Bill: new FolioInvoiceBill(x.ReservationId, x.FolioReservationRoomId, x.Page), x.EInvoiceId))
            .Where(x => wanted.Contains(x.Bill)).ToList();
        if (locked.Count == 0)
            return [];
        var invoiceIds = locked.Select(x => x.EInvoiceId).Distinct().ToList();
        var numbers = (await _invoices.SearchAsync(x => invoiceIds.Contains(x.Id) && !NotBlocking.Contains(x.Status), select: x => new { x.Id, x.InvoiceNumber }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.InvoiceNumber) ? "chưa có số" : x.InvoiceNumber!);
        var result = new Dictionary<FolioInvoiceBill, string>();
        foreach (var (bill, invoiceId) in locked.OrderBy(x => x.EInvoiceId))
        {
            if (numbers.TryGetValue(invoiceId, out var number))
                result.TryAdd(bill, number);
        }

        return result;
    }
}
