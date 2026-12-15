using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ ĐỌC bill cho hoá đơn (CHỈ ĐỌC — không ILogService / ITransactionExecutor): nạp bill + giao dịch Revenue hiệu lực + kiểm sẵn GATE-10 (R-09-01-4…8, 56; R-09-03-9), dựng giao dịch nguồn cho <see cref="EInvoiceLineBuilder"/>.
/// [GAP] Folio chưa công bố khung nhìn VW-05 / VW-22 / VW-03 / VW-04 đủ cột ⇒ đọc thẳng repository có phạm vi khách sạn (backlog EInvoice). Kiểm của MOD-06 + MOD-08 (DC-16) qua <see cref="IFolioBalanceView.IsOrderCompletedAsync"/>.
/// </summary>
public sealed class EInvoiceBillReader
{
    private const byte NatureRevenue = 0;
    private const byte NaturePayment = 1;
    private const byte PostModeAdjustment = 1;
    private const byte ReferentTypeEdit = 2;
    private const string CommonFolio = "Sổ quỹ chung";
    private const int ReservationChunk = 500;

    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _transactionItems;
    private readonly IFolioPageInfoRepository _pageInfos;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IRoomRepository _rooms;
    private readonly IServiceRepository _services;
    private readonly IUnitRepository _units;
    private readonly IPartnerRepository _partners;
    private readonly IEInvoiceRepository _invoices;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceTaxRateMapRepository _taxMaps;
    private readonly IFolioBalanceView _balances;

    /// <summary>Hàm làm gì: dựng bộ đọc. Tham số: các repository chỉ đọc + VW-22 của Folio. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Giao dịch (VW-05).</param>
    /// <param name="transactionItems">Dòng sản phẩm.</param>
    /// <param name="pageInfos">Thông tin khách của bill (VW-22).</param>
    /// <param name="reservations">Đơn (VW-04).</param>
    /// <param name="reservationRooms">Phòng-đơn (VW-03).</param>
    /// <param name="rooms">Phòng (VW-07).</param>
    /// <param name="services">Dịch vụ (VW-07).</param>
    /// <param name="units">Đơn vị tính (VW-10).</param>
    /// <param name="partners">Đối tác (VW-09).</param>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="invoiceBills">Bill của hoá đơn.</param>
    /// <param name="taxMaps">Ánh xạ mức thuế.</param>
    /// <param name="balances">VW-22 / DC-16 của Folio.</param>
    public EInvoiceBillReader(
        ITransactionRepository transactions,
        ITransactionItemRepository transactionItems,
        IFolioPageInfoRepository pageInfos,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IRoomRepository rooms,
        IServiceRepository services,
        IUnitRepository units,
        IPartnerRepository partners,
        IEInvoiceRepository invoices,
        IEInvoiceReservationRepository invoiceBills,
        IEInvoiceTaxRateMapRepository taxMaps,
        IFolioBalanceView balances)
    {
        _transactions = transactions;
        _transactionItems = transactionItems;
        _pageInfos = pageInfos;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _services = services;
        _units = units;
        _partners = partners;
        _invoices = invoices;
        _invoiceBills = invoiceBills;
        _taxMaps = taxMaps;
        _balances = balances;
    }

    /// <summary>
    /// Hàm làm gì: nạp dữ kiện + kiểm sẵn GATE-10 cho các bill (R-09-01-4, 5). Tham số: <paramref name="keys"/> — bill; <paramref name="ignoreInvoiceIds"/> — hoá đơn không tính khi xét «đã nằm trong hoá đơn» / «trong nháp khác» (hoá đơn đang sửa, gốc của nháp thay thế);
    /// <paramref name="ct"/>. Trả về: dữ kiện theo thứ tự (đơn, Folio sổ quỹ chung trước, trang). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="keys">Bill.</param>
    /// <param name="ignoreInvoiceIds">Hoá đơn bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ kiện bill.</returns>
    public async Task<List<EInvoiceBillFacts>> LoadAsync(IReadOnlyCollection<EInvoiceBillKey> keys, IReadOnlyCollection<int> ignoreInvoiceIds, CancellationToken ct)
    {
        var wanted = keys.Distinct().ToList();
        if (wanted.Count == 0)
            return [];
        var reservationIds = wanted.Select(x => x.ReservationId).Distinct().ToList();
        var reservations = new Dictionary<int, Reservation>();
        var rooms = new List<ReservationRoom>();
        var revenue = new List<Transaction>();
        foreach (var chunk in reservationIds.Chunk(ReservationChunk))
        {
            var ids = chunk.ToList();
            foreach (var r in await _reservations.GetAllAsync(x => ids.Contains(x.Id), ct))
                reservations[r.Id] = r;
            rooms.AddRange(await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId), ct));
            revenue.AddRange(await _transactions.GetAllAsync(x => ids.Contains(x.ReservationId) && x.Nature == NatureRevenue && x.Page != EInvoiceRules.CancelledPage, ct));
        }

        var roomCodes = await RoomCodesAsync(rooms.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        var folioRooms = rooms.ToDictionary(x => x.Id, x => x.RoomId is { } rid ? roomCodes.GetValueOrDefault(rid, $"#{x.Id}") : $"#{x.Id}");
        var partnerIds = reservations.Values.Select(x => x.PartnerId).Distinct().ToList();
        var partnerNames = partnerIds.Count == 0 ? new Dictionary<int, string>()
            : (await _partners.GetAllAsync(x => partnerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var pageInfos = (await _pageInfos.GetAllAsync(x => reservationIds.Contains(x.ReservationId), ct))
            .Where(x => !string.IsNullOrWhiteSpace(x.ReceiverName)).GroupBy(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page))
            .ToDictionary(x => x.Key, x => x.First().ReceiverName!.Trim());
        var completion = await CompletionAsync(reservationIds.Where(reservations.ContainsKey).ToList(), rooms, ct);
        var (locks, drafts) = await InvoiceUsageAsync(reservationIds, ignoreInvoiceIds, ct);
        var revenueByBill = revenue.GroupBy(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)).ToDictionary(x => x.Key, x => x.ToList());
        var pagesByReservation = revenueByBill.Keys.GroupBy(x => x.ReservationId).ToDictionary(x => x.Key, x => x.Count());

        var result = new List<EInvoiceBillFacts>();
        foreach (var key in wanted.OrderBy(x => x.ReservationId).ThenBy(x => x.FolioReservationRoomId.HasValue).ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page))
        {
            var facts = new EInvoiceBillFacts
            {
                Key = key,
                FolioName = key.FolioReservationRoomId is { } fid ? folioRooms.GetValueOrDefault(fid, $"#{fid}") : CommonFolio,
                Revenue = revenueByBill.GetValueOrDefault(key) ?? [],
                HasGuestInfo = pageInfos.ContainsKey(key),
                GuestName = pageInfos.GetValueOrDefault(key),
                RevenuePageCount = pagesByReservation.GetValueOrDefault(key.ReservationId),
            };
            facts.HasAdjustmentTransaction = facts.Revenue.Any(x => x.PostMode == PostModeAdjustment);
            if (!reservations.TryGetValue(key.ReservationId, out var reservation))
            {
                facts.Issues.Add(Block(EInvoiceRules.CodeOtherHotel, EInvoiceRules.MsgNotFound, key));   // đơn không thấy trong phạm vi khách sạn (R-09-01-2)
                result.Add(facts);
                continue;
            }
            facts.BookingReference = reservation.BookingReference;
            facts.PartnerId = reservation.PartnerId;
            facts.PartnerGroupId = reservation.PartnerGroupId;
            facts.PartnerName = partnerNames.GetValueOrDefault(reservation.PartnerId);
            if (completion.TryGetValue(key.ReservationId, out var done))
            {
                facts.IsCompleted = done.Completed;
                facts.CompletedDate = done.Date;
                if (done.Error is not null)
                    facts.Issues.Add(Block(EInvoiceRules.CodeGateUnavailable, done.Error, key));
                else if (!done.Completed)
                    facts.Issues.Add(Block(EInvoiceRules.CodeOrderNotCompleted, $"Đơn {reservation.BookingReference} chưa kết thúc: cần trả hết phòng và mọi bill thanh toán xong", key));
            }
            if (key.Page == EInvoiceRules.CancelledPage)
                facts.Issues.Add(Block(EInvoiceRules.CodeBillCancelled, $"{facts.Name} là trang giao dịch đã huỷ", key));
            else if (facts.Revenue.Count == 0)
                facts.Issues.Add(Block(EInvoiceRules.CodeNoRevenue, $"{facts.Name} không có giao dịch doanh thu", key));
            if (locks.TryGetValue(key, out var lockedBy))
            {
                facts.LockedByInvoiceId = lockedBy.Id;
                facts.LockedByInvoiceNumber = lockedBy.Number;
                facts.Issues.Add(Block(EInvoiceRules.CodeAlreadyInvoiced, EInvoiceRules.MsgAlreadyInvoiced(facts.Name, lockedBy.Number ?? "chưa có số"), key));
            }
            if (drafts.TryGetValue(key, out var draftIds))
            {
                facts.InDraftIds = draftIds;
                facts.Issues.Add(Warn(EInvoiceRules.CodeInOtherDraft, EInvoiceRules.MsgInOtherDraft(facts.Name, draftIds), key));
            }
            result.Add(facts);
        }
        return result;
    }

    /// <summary>
    /// Hàm làm gì: tìm bill ứng viên theo bộ lọc (M2 / M3 / bill điều chỉnh — R-09-01-6, 56; R-09-03-9) rồi nạp dữ kiện. Tham số: <paramref name="command"/>; <paramref name="ignoreInvoiceIds"/>; <paramref name="ct"/>.
    /// Trả về: (dữ kiện, lỗi lọc). Tác dụng phụ: chỉ đọc. Ngày hoàn tất lọc theo <c>StatusDateSystem</c> lớn nhất của phòng-đơn.
    /// </summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="reservationScope">Giới hạn đơn (bill điều chỉnh: đơn của hoá đơn gốc) hoặc null.</param>
    /// <param name="ignoreInvoiceIds">Hoá đơn bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ kiện hoặc lỗi.</returns>
    public async Task<(List<EInvoiceBillFacts> Bills, string? Error)> CandidatesAsync(EInvoiceBillSearchCommand command, IReadOnlyCollection<int>? reservationScope, IReadOnlyCollection<int> ignoreInvoiceIds, CancellationToken ct)
    {
        List<int> reservationIds;
        var references = SplitList(command.BookingReferences);
        if (reservationScope is not null)
        {
            reservationIds = reservationScope.ToList();
        }
        else if (references.Count > 0)
        {
            if (references.Count > EInvoiceRules.MaxBookingReferences)
                return ([], EInvoiceRules.MsgBookingReferencesLimit);
            if (references.Count == 1 && references[0].Length >= EInvoiceRules.MinReferenceFragment)
            {
                var fragment = references[0];
                reservationIds = (await _reservations.SearchAsync(x => x.BookingReference.Contains(fragment), select: x => x.Id, cancellationToken: ct)).ToList();
                if (reservationIds.Count > EInvoiceRules.MaxReferenceMatches)
                    return ([], EInvoiceRules.MsgBookingReferenceTooBroad);
            }
            else
            {
                reservationIds = (await _reservations.SearchAsync(x => references.Contains(x.BookingReference), select: x => x.Id, cancellationToken: ct)).ToList();
            }
        }
        else
        {
            // Review vòng 1 mục 10: KHÔNG có mã đặt phòng ⇒ BẮT BUỘC khoảng ngày hoàn tất có trần (MaxBillRangeDays) — lọc ở CSDL trước khi nạp.
            if (command.CompletedFrom is not { } f || command.CompletedTo is not { } t)
                return ([], EInvoiceRules.MsgBillRangeRequired);
            if (f.Date > t.Date)
                return ([], EInvoiceRules.MsgCompletedRange);
            if ((t.Date - f.Date).TotalDays + 1 > EInvoiceRules.MaxBillRangeDays)
                return ([], EInvoiceRules.MsgBillRangeTooLarge);
            var from = DateOnly.FromDateTime(f);
            var to = DateOnly.FromDateTime(t);
            reservationIds = (await _reservationRooms.SearchAsync(
                    x => x.StatusDateSystem != null && x.StatusDateSystem >= from && x.StatusDateSystem <= to,
                    select: x => x.ReservationId, cancellationToken: ct))
                .Distinct().ToList();
        }
        if (reservationIds.Count == 0)
            return ([], null);

        var keyword = command.Keyword?.Trim();
        if (command.PartnerId is not null || !string.IsNullOrEmpty(keyword))
        {
            var partnerIds = string.IsNullOrEmpty(keyword) ? null
                : (await _partners.SearchAsync(x => x.Name.Contains(keyword), select: x => x.Id, cancellationToken: ct)).ToList();
            var filtered = new List<int>();
            foreach (var chunk in reservationIds.Chunk(ReservationChunk))
            {
                var ids = chunk.ToList();
                var guestIds = string.IsNullOrEmpty(keyword) ? []
                    : (await _pageInfos.GetAllAsync(x => ids.Contains(x.ReservationId) && x.ReceiverName != null && x.ReceiverName.Contains(keyword), ct)).Select(x => x.ReservationId).Distinct().ToList();
                filtered.AddRange(await _reservations.SearchAsync(
                    x => ids.Contains(x.Id) && (command.PartnerId == null || x.PartnerId == command.PartnerId) && (partnerIds == null || partnerIds.Contains(x.PartnerId) || guestIds.Contains(x.Id)),
                    select: x => x.Id, cancellationToken: ct));
            }
            reservationIds = filtered;
        }

        var keys = new List<EInvoiceBillKey>();
        foreach (var chunk in reservationIds.Distinct().Chunk(ReservationChunk))
        {
            var ids = chunk.ToList();
            keys.AddRange((await _transactions.SearchAsync(
                    x => ids.Contains(x.ReservationId) && x.Nature == NatureRevenue && x.Page != EInvoiceRules.CancelledPage,
                    select: x => new { x.ReservationId, x.FolioReservationRoomId, x.Page }, cancellationToken: ct))
                .Select(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)));
        }
        var bills = await LoadAsync(keys.Distinct().ToList(), ignoreInvoiceIds, ct);
        if (reservationScope is null)
        {
            // Quyết định #36: CHỈ đơn đã kết thúc (DC-16), kể cả khi tìm theo mã đặt phòng; khoảng ngày chỉ áp khi không tìm theo mã.
            var from = references.Count == 0 && command.CompletedFrom is { } a ? DateOnly.FromDateTime(a) : (DateOnly?)null;
            var to = references.Count == 0 && command.CompletedTo is { } b ? DateOnly.FromDateTime(b) : (DateOnly?)null;
            bills = bills.Where(x => x.IsCompleted && (from == null || x.CompletedDate >= from) && (to == null || x.CompletedDate <= to)).ToList();
        }
        if (!string.IsNullOrEmpty(keyword))
            bills = bills.Where(x => Contains(x.PartnerName, keyword) || Contains(x.GuestName, keyword)).ToList();
        if (command.Room?.Trim() is { Length: > 0 } room)
            bills = bills.Where(x => Contains(x.FolioName, room)).ToList();
        if (command.OnlyUninvoiced == true)
            bills = bills.Where(x => x.LockedByInvoiceId is null && x.IsCompleted && x.Revenue.Count > 0).ToList();
        if (command.ShowIneligible == false)
            bills = bills.Where(x => x.IsEligible).ToList();
        return (bills, null);
    }

    /// <summary>Hàm làm gì: bảng ánh xạ mức thuế của khách sạn (R-09-01-16; so đến 3 chữ số thập phân). Tham số: <paramref name="ct"/>. Trả về: mức (làm tròn 3) → loại. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng ánh xạ.</returns>
    public async Task<Dictionary<decimal, ETaxRateType>> TaxMapAsync(CancellationToken ct)
        => (await _taxMaps.GetAllAsync(x => true, ct)).GroupBy(x => Math.Round(x.TaxRate, 3)).ToDictionary(x => x.Key, x => x.First().TaxRateType);

    /// <summary>Hàm làm gì: tra loại thuế của một mức. Tham số: bảng, mức. Trả về: loại hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="map">Bảng ánh xạ.</param>
    /// <param name="rate">Mức thuế.</param>
    /// <returns>Loại hoặc null.</returns>
    public static ETaxRateType? MapRate(IReadOnlyDictionary<decimal, ETaxRateType> map, decimal rate)
        => map.TryGetValue(Math.Round(rate, 3), out var type) ? type : null;

    /// <summary>
    /// Hàm làm gì: dựng giao dịch nguồn (mô tả, mã hàng, đơn vị, sản phẩm) cho <see cref="EInvoiceLineBuilder"/> (R-09-01-11, 31). Tham số: <paramref name="bills"/>; <paramref name="map"/>; <paramref name="ct"/>.
    /// Trả về: dòng nguồn (TaxRateType null khi chưa ánh xạ). Tác dụng phụ: chỉ đọc (dịch vụ / đơn vị kể cả Ngừng sử dụng).
    /// </summary>
    /// <param name="bills">Bill.</param>
    /// <param name="map">Bảng ánh xạ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng nguồn.</returns>
    public async Task<List<EInvoiceSourceRow>> SourceRowsAsync(IEnumerable<EInvoiceBillFacts> bills, IReadOnlyDictionary<decimal, ETaxRateType> map, CancellationToken ct)
    {
        var list = bills.ToList();
        var txs = list.SelectMany(x => x.Revenue).ToList();
        if (txs.Count == 0)
            return [];
        var serviceIds = txs.Select(x => x.ServiceId).Distinct().ToList();
        var services = (await _services.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var unitIds = services.Values.Where(x => x.UnitId is not null).Select(x => x.UnitId!.Value).Distinct().ToList();
        var units = unitIds.Count == 0 ? new Dictionary<int, string>() : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var roomCodes = await RoomCodesAsync(txs.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        var productTxIds = txs.Where(x => x.BillType == 1).Select(x => x.Id).ToList();
        var products = productTxIds.Count == 0 ? new Dictionary<int, List<string>>()
            : (await _transactionItems.GetAllAsync(x => productTxIds.Contains(x.TransactionId), ct))
                .GroupBy(x => x.TransactionId).ToDictionary(x => x.Key, x => x.OrderBy(i => i.Id).Select(i => $"{i.ProductName} x {i.Quantity.ToString("0.###", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}").ToList());
        return txs.Select(x =>
        {
            var service = services.GetValueOrDefault(x.ServiceId);
            var unitName = service?.UnitId is { } uid ? units.GetValueOrDefault(uid) : null;
            return new EInvoiceSourceRow(
                x.Id, new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page), x.RoomId, x.RoomId is { } rid ? roomCodes.GetValueOrDefault(rid) : null,
                x.ServiceId, x.ServiceName, service?.Code, unitName, x.BillType, products.GetValueOrDefault(x.Id) ?? [], x.Quantity, x.TaxRate, x.Total, x.IsDiscountTrans, x.DateSystem, MapRate(map, x.TaxRate), x.BindingCode, x.PostMode == PostModeAdjustment || x.ReferentType == ReferentTypeEdit);
        }).ToList();
    }

    /// <summary>
    /// Hàm làm gì: điền sẵn hình thức thanh toán (R-09-01-30): giao dịch Payment hiệu lực có PaymentKind Payment / Deposit của các bill — mọi IsCash true ⇒ Tiền mặt, mọi false ⇒ Chuyển khoản, khác ⇒ trống.
    /// Tham số: <paramref name="keys"/>; <paramref name="ct"/>. Trả về: hình thức hoặc null. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="keys">Bill.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hình thức hoặc null.</returns>
    public async Task<EPaymentMethodType?> PaymentMethodAsync(IReadOnlyCollection<EInvoiceBillKey> keys, CancellationToken ct)
    {
        var reservationIds = keys.Select(x => x.ReservationId).Distinct().ToList();
        if (reservationIds.Count == 0)
            return null;
        var wanted = keys.ToHashSet();
        var payments = (await _transactions.GetAllAsync(x => reservationIds.Contains(x.ReservationId) && x.Nature == NaturePayment && x.Page != EInvoiceRules.CancelledPage
                && (x.PaymentKind == (byte)EServiceTypePaymentKind.Payment || x.PaymentKind == (byte)EServiceTypePaymentKind.Deposit), ct))
            .Where(x => wanted.Contains(new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page))).ToList();
        if (payments.Count == 0)
            return null;
        if (payments.All(x => x.IsCash))
            return EPaymentMethodType.TienMat;
        if (payments.All(x => !x.IsCash))
            return EPaymentMethodType.ChuyenKhoan;
        return null;
    }

    /// <summary>Hàm làm gì: thông tin khách của bill (FolioPageInfo — VW-22) theo khoá. Tham số: <paramref name="keys"/>; <paramref name="ct"/>. Trả về: dòng theo bill. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="keys">Bill.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thông tin khách theo bill.</returns>
    public async Task<Dictionary<EInvoiceBillKey, FolioPageInfo>> PageInfosAsync(IReadOnlyCollection<EInvoiceBillKey> keys, CancellationToken ct)
    {
        var reservationIds = keys.Select(x => x.ReservationId).Distinct().ToList();
        var wanted = keys.ToHashSet();
        return (await _pageInfos.GetAllAsync(x => reservationIds.Contains(x.ReservationId), ct))
            .Select(x => (Key: new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page), Row: x))
            .Where(x => wanted.Contains(x.Key)).GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.First().Row);
    }

    /// <summary>Hàm làm gì: chuyển vướng của bill sang DTO bill. Tham số: <paramref name="facts"/>. Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="facts">Dữ kiện.</param>
    /// <returns>DTO bill.</returns>
    public static EInvoiceBillDTO ToDto(EInvoiceBillFacts facts) => new()
    {
        ReservationId = facts.Key.ReservationId,
        FolioReservationRoomId = facts.Key.FolioReservationRoomId,
        Page = facts.Key.Page,
        BookingReference = facts.BookingReference,
        PartnerId = facts.PartnerId,
        PartnerName = facts.PartnerName,
        CompletedDate = facts.CompletedDate,
        FolioName = facts.FolioName,
        RevenueCount = facts.Revenue.Count,
        RevenueTotal = facts.Revenue.Sum(x => x.Total),
        HasGuestInfo = facts.HasGuestInfo,
        RevenuePageCount = facts.RevenuePageCount,
        IsEligible = facts.IsEligible,
        Issues = facts.Issues,
        GuestName = facts.GuestName,
        ServiceLines = facts.Revenue.OrderBy(x => x.DateSystem).ThenBy(x => x.Id).Select(x => new EInvoiceBillLineDTO
        {
            Date = x.DateSystem.Date, ServiceName = x.ServiceName, Quantity = x.Quantity,
            UnitPrice = x.Quantity == 0 ? x.Total : Math.Round(x.Total / x.Quantity, 2, MidpointRounding.AwayFromZero), Amount = x.Total,
        }).ToList(),
        EligibilityText = facts.IsEligible ? "Đủ điều kiện" : string.Join("; ", facts.Issues.Where(x => x.Level == EInvoiceIssueLevel.Block).Select(x => x.Message)),
        InDraftIds = facts.InDraftIds,
        InDraftText = facts.InDraftIds.Count == 0 ? null : $"Có trong nháp số {string.Join(", ", facts.InDraftIds)}",
        HasAdjustmentTransaction = facts.HasAdjustmentTransaction,
    };

    /// <summary>Hàm làm gì: tách danh sách chữ cách dấu phẩy / chấm phẩy / xuống dòng. Tham số: <paramref name="raw"/>. Trả về: phần tử đã cắt, không trùng. Tác dụng phụ: không.</summary>
    /// <param name="raw">Chuỗi.</param>
    /// <returns>Danh sách.</returns>
    public static List<string> SplitList(string? raw)
        => string.IsNullOrWhiteSpace(raw) ? [] : raw.Split([',', ';', '\n', '\r', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Trạng thái hoàn tất (đã trả phòng / đã thanh toán) và ngày hoàn tất của từng đặt phòng.</summary>
    private async Task<Dictionary<int, (bool Completed, DateOnly? Date, string? Error)>> CompletionAsync(List<int> reservationIds, List<ReservationRoom> rooms, CancellationToken ct)
    {
        var result = new Dictionary<int, (bool, DateOnly?, string?)>();
        foreach (var id in reservationIds)
        {
            try
            {
                var completed = await _balances.IsOrderCompletedAsync(id, ct);
                var date = rooms.Where(x => x.ReservationId == id && x.StatusDateSystem is not null).Select(x => x.StatusDateSystem).Max();
                result[id] = (completed, completed ? date : null, null);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result[id] = (false, null, "Chưa kiểm tra được đơn đã kết thúc hay chưa, vui lòng thử lại");   // R-09-01-5: kiểm của module khác không trả lời được ⇒ vướng Chặn
            }
        }
        return result;
    }

    /// <summary>Hoá đơn đang giữ hoá đơn lẻ (đã ký / phát hành) và các bản nháp đang chứa từng hoá đơn lẻ.</summary>
    private async Task<(Dictionary<EInvoiceBillKey, (int Id, string? Number)> Locks, Dictionary<EInvoiceBillKey, List<int>> Drafts)> InvoiceUsageAsync(List<int> reservationIds, IReadOnlyCollection<int> ignoreInvoiceIds, CancellationToken ct)
    {
        var rows = await _invoiceBills.GetAllAsync(x => reservationIds.Contains(x.ReservationId), ct);
        var invoiceIds = rows.Select(x => x.EInvoiceId).Distinct().ToList();
        var invoices = invoiceIds.Count == 0 ? new Dictionary<int, (EInvoiceStatus Status, string? Number)>()
            : (await _invoices.SearchAsync(x => invoiceIds.Contains(x.Id), select: x => new { x.Id, x.Status, x.InvoiceNumber }, cancellationToken: ct)).ToDictionary(x => x.Id, x => (Status: x.Status, Number: x.InvoiceNumber));
        var locks = new Dictionary<EInvoiceBillKey, (int, string?)>();
        var drafts = new Dictionary<EInvoiceBillKey, List<int>>();
        foreach (var row in rows.Where(x => !ignoreInvoiceIds.Contains(x.EInvoiceId)))
        {
            var key = new EInvoiceBillKey(row.ReservationId, row.FolioReservationRoomId, row.Page);
            if (row.IsLocked)
                locks[key] = (row.EInvoiceId, invoices.GetValueOrDefault(row.EInvoiceId).Number);
            else if (invoices.TryGetValue(row.EInvoiceId, out var inv) && inv.Status == EInvoiceStatus.Draft)
                (drafts.TryGetValue(key, out var list) ? list : drafts[key] = []).Add(row.EInvoiceId);
        }
        return (locks, drafts);
    }

    /// <summary>Chuỗi chứa đoạn tìm, không phân biệt hoa thường.</summary>
    private static bool Contains(string? value, string fragment) => value?.Contains(fragment, StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Mã phòng theo Id phòng, để hiển thị trên dòng hoá đơn lẻ.</summary>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }

    /// <summary>Tạo vấn đề mức CHẶN cho một hoá đơn lẻ.</summary>
    private static EInvoiceIssueDTO Block(string code, string message, EInvoiceBillKey key) => Issue(code, message, EInvoiceIssueLevel.Block, key);

    /// <summary>Tạo vấn đề mức CẢNH BÁO cho một hoá đơn lẻ.</summary>
    private static EInvoiceIssueDTO Warn(string code, string message, EInvoiceBillKey key) => Issue(code, message, EInvoiceIssueLevel.Warn, key);

    /// <summary>Tạo một vấn đề kiểm tra gắn với hoá đơn lẻ.</summary>
    private static EInvoiceIssueDTO Issue(string code, string message, EInvoiceIssueLevel level, EInvoiceBillKey key) => new()
    {
        Code = code, Message = message, Level = level, ReservationId = key.ReservationId, FolioReservationRoomId = key.FolioReservationRoomId, Page = key.Page,
    };
}
