using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-19 Báo cáo theo đơn (M6) + hộp chi tiết (M7) của <see cref="GuestReportService"/>: chọn đơn (VW-03 / VW-05) → lọc Trạng thái đơn + Đối tác (VW-04, lô ≤ 100) → sắp (R-15-19-14) → tiền CẢ ĐỜI đơn theo lô
/// (VW-05 cùng ReadMark), phòng (VW-03 / VW-07), đối tác (VW-09 a), công nợ đối tác còn lại (VW-20), kiểm Balance (VW-22) — lệch ⇒ chạy lại MỘT lần với mốc mới (R-15-19-22, OQ-M15-051).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Chiếu cột giao dịch của hộp chi tiết (KHÔNG Ghi chú — R-15-19-34).</summary>
    private static readonly Expression<Func<Transaction, Transaction>> DetailSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, RoomId = x.RoomId, ServiceName = x.ServiceName, Nature = x.Nature, BindingCode = x.BindingCode, IsDiscountTrans = x.IsDiscountTrans,
        PaymentKind = x.PaymentKind, Quantity = x.Quantity, Total = x.Total, Page = x.Page, ReferentType = x.ReferentType, CreatedUser = x.CreatedUser,
    };

    /// <inheritdoc />
    public Task<APIResponse<GuestReportOrderPageDTO>> GetOrders(GuestReportOrderQuery query, CancellationToken ct = default)
        => RunAsync($"GetOrders {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} b{query.BasisMode} s{query.OrderStatus} p[{Ids(query.PartnerIds)}]", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<GuestReportOrderPageDTO>.StatusOk(await BuildOrdersAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<GuestReportOrderRowDTO>>> GetOrderRows(GuestReportOrderRowsQuery query, CancellationToken ct = default)
        => RunAsync($"GetOrderRows n{query.ReservationIds?.Count}", async token =>
        {
            var ids = (query.ReservationIds ?? []).Distinct().ToList();
            if (ids.Count is 0 or > GuestReportRules.Batch || query.ReadMark is null)
                throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(query.ReservationIds));
            var mark = await ResolveReadMarkAsync(query.ReadMark, token);
            if (await _reservations.CountAsync(x => ids.Contains(x.Id), token) != ids.Count)   // mã đơn của khách sạn khác ⇒ cả yêu cầu (R-15-19-4 b, 29)
                throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.ReservationIds));
            var systemDate = await RequireSystemDateAsync(token);
            var rows = await CheckedOrderRowsAsync(_ => Task.FromResult(ids), mark, systemDate, token);
            return APIResponseWith<List<GuestReportOrderRowDTO>>.StatusOk(rows.Rows);
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<GuestReportOrderDetailDTO>> GetOrderDetail(GuestReportOrderDetailQuery query, CancellationToken ct = default)
        => RunAsync($"GetOrderDetail {query.ReservationId}", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var order = (await _reservations.SearchAsync(predicate: x => x.Id == query.ReservationId, orderBy: null, select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference }, cancellationToken: token))
                .FirstOrDefault()   // chiếu cột — KHÔNG nạp liên hệ người đặt (bài học review #47)
                ?? throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.ReservationId));   // khách sạn khác ⇒ không thấy (R-15-19-30)
            var mark = await ResolveReadMarkAsync(query.ReadMark, token);
            var id = order.Id;
            Expression<Func<Transaction, bool>> predicate = x => x.ReservationId == id && x.Id <= mark;   // MỌI giao dịch của đơn, KHÔNG lọc trang (R-15-19-26)
            var page = await _transactions.SearchPagedAsync(query.PageIndex, query.PageSize, predicate, q => q.OrderBy(x => x.DateSystem).ThenBy(x => x.Id), DetailSelect, cancellationToken: token);
            if (await _transactions.CountAsync(predicate, token) > ScanLimitTransactions)
                throw TooHeavy();
            var all = await _transactions.SearchAsync(predicate: predicate, orderBy: null, select: TxSelect, cancellationToken: token);
            var groups = all.GroupBy(x => GuestReportMath.OrderGroup(x.Nature, x.BindingCode, x.IsDiscountTrans, x.PaymentKind))
                .Select(g => new GuestReportOrderGroupDTO { Group = g.Key, Total = g.Sum(x => x.Total), Count = g.Count() }).OrderBy(x => x.Group, StringComparer.Ordinal).ToList();
            var items = page.Data ?? [];
            var rooms = await RoomCodesAsync(items.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), token);
            var rows = items.Select(x => new GuestReportOrderDetailRowDTO
            {
                Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, RoomCode = x.RoomId is { } r ? rooms.GetValueOrDefault(r) : null, ServiceName = x.ServiceName,
                Group = GuestReportMath.OrderGroup(x.Nature, x.BindingCode, x.IsDiscountTrans, x.PaymentKind), Quantity = x.Quantity, Total = x.Total, Page = x.Page,
                TransactionKind = GuestReportRules.TransactionKind(x.Page, x.ReferentType), CreatedUser = x.CreatedUser,
            }).ToList();
            if (rows.Count > 0)
                await _userMapping.MapUserObjectsAsync<GuestReportOrderDetailRowDTO, MinApplicationUserDTO>(rows);
            return APIResponseWith<GuestReportOrderDetailDTO>.StatusOk(new GuestReportOrderDetailDTO
            {
                ReservationId = order.Id, BookingReference = order.BookingReference, Rows = rows, TotalRows = (int)(page.Total ?? rows.Count), PageIndex = query.PageIndex, PageSize = query.PageSize, ReadMark = mark, Groups = groups,
            });
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính F-15-19 cho một bộ lọc (Xem, Xuất, In dùng chung): danh sách mã đơn đã sắp + tiền của MỌI đơn (hàng Tổng) + trang. Tham số: bộ lọc, trang (≤ 0 ⇒ mọi dòng). Trả về: kết quả.
    /// Tác dụng phụ: chỉ đọc; đối tác lạ ⇒ NOT_FOUND; số phòng không khớp ⇒ ROOM_NOT_FOUND; lệch Balance sau lần chạy lại ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <param name="rowCap">Trần số đơn khi lấy mọi dòng (Xuất 50.000 / In 2.000) — kiểm NGAY sau khi thu mã đơn, trước khi tính tiền.</param>
    /// <param name="overflow">Lỗi khi vượt trần.</param>
    /// <returns>Kết quả.</returns>
    private async Task<GuestReportOrderPageDTO> BuildOrdersAsync(GuestReportOrderQuery query, int pageIndex, int pageSize, CancellationToken ct, int rowCap = 0, Func<GuestReportException>? overflow = null)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        GuestReportRules.ValidateOption(query.BasisMode, 2, nameof(query.BasisMode));
        GuestReportRules.ValidateOption(query.OrderStatus, 2, nameof(query.OrderStatus));
        var partners = (query.PartnerIds ?? []).Distinct().ToList();
        if (partners.Count > 0 && await _partners.CountAsync(x => partners.Contains(x.Id), ct) != partners.Count)
            throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.PartnerIds));
        int? roomId = null;
        var roomCode = GuestReportRules.NormalizeKeyword(query.RoomCode, nameof(query.RoomCode));
        if (roomCode is not null)
        {
            var folded = GuestReportMath.Fold(roomCode);
            roomId = (await _rooms.SearchAsync(predicate: null, orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: ct)).FirstOrDefault(x => GuestReportMath.Fold(x.Code) == folded)?.Id
                ?? throw new GuestReportException(GuestReportRules.CodeRoomNotFound, GuestReportRules.MsgRoomNotFound, nameof(query.RoomCode));
        }

        var dataAt = Now();
        var (rows, ids, mark) = await CheckedOrderRowsAsync(async token =>
        {
            var found = await OrderIdsAsync(query, from, to, partners, roomId, token);
            if (rowCap > 0 && found.Count > rowCap)
                throw overflow!();
            return found;
        }, null, systemDate, ct, pageIndex, pageSize);
        var total = GuestReportMath.OrderTotal(rows);
        var filter = $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Tính theo {query.BasisMode}; Trạng thái đơn {query.OrderStatus}; Đối tác {Ids(partners)}{(roomCode is null ? string.Empty : $"; Số phòng {roomCode}")}";
        var partnerNames = partners.Count == 0 ? [] : (await _partners.SearchAsync(predicate: x => partners.Contains(x.Id), orderBy: null,
            select: x => new Partner { Id = x.Id, Name = x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var shown = $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Tính theo: {query.BasisMode switch { 1 => "Ngày nhận", 2 => "Ngày ghi giao dịch", _ => "Ngày trả" }}; " +
                    $"Trạng thái đơn: {query.OrderStatus switch { 1 => "In-house", 2 => "Checked out", _ => "Tất cả" }}; Đối tác: {ReportFilterText.Names(partners, partnerNames)}{(roomCode is null ? string.Empty : $"; Số phòng: {roomCode}")}";
        var header = await HeaderAsync(EGuestReportKind.Orders, filter, systemDate, dataAt, mark, ct, shown);
        header.Notes.Add($"Số tiền luỹ kế đến {header.DataAt:dd/MM/yyyy HH:mm}. {GuestReportRules.MsgOrderMoneyNote}");
        return new GuestReportOrderPageDTO
        {
            Header = header, Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = from <= systemDate && systemDate <= to,
            OrderIds = ids,
        };
    }

    /// <summary>
    /// Hàm làm gì: chạy «thu mã đơn → tính dòng → kiểm Balance» và CHẠY LẠI MỘT LẦN với mốc mới khi lệch (R-15-19-22, OQ-M15-051) — CHỈ ở lần Xem (mốc client trống); lật trang lệch hoặc lần hai vẫn lệch ⇒ ghi nhật ký máy chủ ≤ 20 mã đơn + số Balance / số tính, REPORT_FAILED.
    /// Tham số: hàm thu mã đơn (đã sắp), mốc client (null ⇒ mốc mới), D. Trả về: (dòng theo thứ tự mã, mã đơn, mốc đã dùng). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="collect">Hàm thu mã đơn đã sắp.</param>
    /// <param name="readMark">Mốc client gửi (lật trang) hoặc null.</param>
    /// <param name="systemDate">D (VW-20 tính tại D).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <param name="pageIndex">Trang đang xem (chỉ dòng của trang được tra tên khách đại diện — review #48 major 2).</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 ⇒ mọi dòng — Xuất / In / lật trang: tra tên cho mọi dòng).</param>
    /// <returns>Dòng, mã đơn, mốc.</returns>
    private async Task<(List<GuestReportOrderRowDTO> Rows, List<int> Ids, int Mark)> CheckedOrderRowsAsync(Func<CancellationToken, Task<List<int>>> collect, int? readMark, DateTime systemDate, CancellationToken ct,
        int pageIndex = 1, int pageSize = 0)
    {
        var mark = readMark ?? await ReadMarkAsync(ct);
        for (var attempt = 1; ; attempt++)
        {
            var ids = await collect(ct);
            var nameIds = pageSize > 0 ? Slice(ids, pageIndex, pageSize).ToHashSet() : null;
            var (rows, gaps) = await OrderRowsAsync(ids, mark, systemDate, nameIds, ct);
            if (gaps.Count == 0)
                return (rows, ids, mark);
            if (attempt == 2 || readMark is not null)   // lật trang: KHÔNG đổi mốc ngầm — báo lỗi, người dùng bấm Xem lại (điều phối chốt sau review #48)
            {
                _logger.LogWarning("Báo cáo khách F-15-19 lệch Balance sau lần chạy lại — đơn (≤ 20): {Gaps}", string.Join("; ", gaps.Take(GuestReportRules.MaxMismatches).Select(g => $"{g.Id}: Balance {g.Balance} ≠ {g.Computed}")));
                throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "Remaining-Receivable=Balance");
            }

            mark = await ReadMarkAsync(ct);   // chạy lại CẢ lần Xem MỘT lần với mốc mới — không ghi nhật ký máy chủ nếu hết lệch
        }
    }

    /// <summary>
    /// Hàm làm gì: thu mã đơn khớp bộ lọc theo cách tính (R-15-19-10…14): Ngày trả / Ngày nhận ⇒ phòng-đơn Booked / Checkin / Checkout có ngày trả / ngày nhận trong kỳ (+ phòng); Ngày ghi giao dịch ⇒ đơn có giao dịch
    /// DateSystem trong kỳ (+ có phòng-đơn ở phòng đó); rồi lọc Trạng thái đơn + Đối tác ở lô VW-04; sắp: mốc ↓ rồi mã đặt phòng ↑ (Ngày trả / nhận), mã đơn ↑ (Ngày ghi giao dịch). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="partners">Đối tác.</param>
    /// <param name="roomId">Phòng (ô Số phòng) hoặc null.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã đơn đã sắp.</returns>
    private async Task<List<int>> OrderIdsAsync(GuestReportOrderQuery query, DateTime from, DateTime to, List<int> partners, int? roomId, CancellationToken ct)
    {
        var toExclusive = to.AddDays(1);
        Expression<Func<ReservationRoom, bool>> inSet = x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
            && (roomId == null || x.RoomId == roomId);
        Dictionary<int, DateTime> anchor = [];
        List<int> candidates;
        if (query.BasisMode == 2)
        {
            Expression<Func<Transaction, bool>> inRange = x => x.DateSystem >= from && x.DateSystem < toExclusive;
            if (await _transactions.CountAsync(inRange, ct) > ScanLimitTransactions)
                throw TooHeavy();
            candidates = (await _transactions.SearchAsync(predicate: inRange, orderBy: null, select: x => x.ReservationId, cancellationToken: ct)).Distinct().ToList();
            if (roomId is not null)
            {
                var atRoom = (await _reservationRooms.SearchAsync(predicate: inSet, orderBy: null, select: x => x.ReservationId, cancellationToken: ct)).ToHashSet();
                candidates = candidates.Where(atRoom.Contains).ToList();
            }
        }
        else
        {
            var byDate = query.BasisMode == 0
                ? SearchBuilder.Combine(inSet, x => x.CheckOutTime >= from && x.CheckOutTime < toExclusive)
                : SearchBuilder.Combine(inSet, x => x.CheckInTime >= from && x.CheckInTime < toExclusive);
            var stays = await ReadStaysAsync(byDate, ct);
            anchor = query.BasisMode == 0
                ? stays.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Max(x => x.CheckOutTime.Date))
                : stays.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Min(x => x.CheckInTime.Date));
            candidates = anchor.Keys.ToList();
        }

        var orders = await ReservationsAsync(candidates, false, ct);
        var status = query.OrderStatus switch { 1 => EReservationRoomStatus.Checkin, 2 => EReservationRoomStatus.Checkout, _ => (EReservationRoomStatus?)null };
        var kept = orders.Values.Where(x => (status is null || x.Status == status) && (partners.Count == 0 || partners.Contains(x.PartnerId)));
        return (query.BasisMode == 2
                ? kept.OrderBy(x => x.Id)
                : kept.OrderByDescending(x => anchor[x.Id]).ThenBy(x => x.BookingReference, StringComparer.Ordinal).ThenBy(x => x.Id))
            .Select(x => x.Id).ToList();
    }

    /// <summary>
    /// Hàm làm gì: dòng của các đơn cho trước, GIỮ thứ tự, theo lô ≤ 100 (R-15-19-31 b): đơn (VW-04), phòng-đơn (VW-03), mã phòng (VW-07), đối tác (VW-09 a), giao dịch CẢ ĐỜI (VW-05, Id ≤ mốc), khách đại diện,
    /// công nợ đối tác còn lại tại D (VW-20), Balance (VW-22) để kiểm. Tác dụng phụ: chỉ đọc; tổng giao dịch vượt trần ⇒ RANGE_TOO_HEAVY.
    /// </summary>
    /// <param name="ids">Mã đơn (đã sắp).</param>
    /// <param name="mark">Mốc đọc.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="nameIds">Đơn cần tra tên khách đại diện (null = mọi đơn) — hàng Tổng không cần tên (review #48 major 2).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(dòng, đơn lệch Balance).</returns>
    private async Task<(List<GuestReportOrderRowDTO> Rows, List<(int Id, decimal Balance, decimal Computed)> Gaps)> OrderRowsAsync(List<int> ids, int mark, DateTime systemDate, ISet<int>? nameIds, CancellationToken ct)
    {
        var rows = new List<GuestReportOrderRowDTO>(ids.Count);
        var gaps = new List<(int, decimal, decimal)>();
        var ledgers = new Dictionary<int, PartnerDebtLedger>();
        var scanned = 0;
        foreach (var batch in Batches(ids))
        {
            ct.ThrowIfCancellationRequested();
            var orders = await ReservationsAsync(batch, ct);
            var stays = await ReadStaysOfAsync(batch, null, ct);
            var roomCodes = await RoomCodesAsync(stays.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
            var partnerIds = orders.Values.Select(x => x.PartnerId).Distinct().ToList();
            var partnerNames = (await _partners.SearchAsync(predicate: x => partnerIds.Contains(x.Id), orderBy: null, select: x => new Partner { Id = x.Id, Name = x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
            Expression<Func<Transaction, bool>> ofBatch = x => batch.Contains(x.ReservationId) && x.Id <= mark;
            scanned += await _transactions.CountAsync(ofBatch, ct);
            if (scanned > ScanLimitTransactions)
                throw TooHeavy();
            var txs = (await _transactions.SearchAsync(predicate: ofBatch, orderBy: null, select: TxSelect, cancellationToken: ct)).ToLookup(x => x.ReservationId);
            var needName = orders.Values.Where(x => string.IsNullOrWhiteSpace(x.OrdererFullName) && (nameIds is null || nameIds.Contains(x.Id))).Select(x => x.Id).ToHashSet();
            var firstStay = stays.Where(x => needName.Contains(x.ReservationId) && x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout)
                .GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Min(x => x.Id));
            var representative = await RepresentativeNamesAsync(firstStay.Values, ct);
            var debt = await PartnerDebtOfAsync(txs.SelectMany(g => g).Where(x => x.Nature == GuestReportRules.NaturePayment && x.PaymentKind == GuestReportRules.KindReceivable).Select(x => x.Id), batch, systemDate, ledgers, ct);
            var balance = await BalancesAsync(batch, ct);
            var staysOf = stays.ToLookup(x => x.ReservationId);
            foreach (var id in batch)
            {
                if (!orders.TryGetValue(id, out var order))
                    continue;
                var row = new GuestReportOrderRowDTO
                {
                    ReservationId = id, BookingReference = order.BookingReference, OrderStatus = (int)order.Status, OrderStatusLabel = order.Status.ToDisplayName(),
                    GuestName = !string.IsNullOrWhiteSpace(order.OrdererFullName) ? order.OrdererFullName : firstStay.TryGetValue(id, out var s) ? representative.GetValueOrDefault(s) : null,
                    PartnerName = partnerNames.GetValueOrDefault(order.PartnerId), PartnerDebtRemaining = debt.GetValueOrDefault(id),
                };
                GuestReportMath.OrderRooms(row, staysOf[id], roomCodes);
                GuestReportMath.OrderMoney(row, txs[id]);
                var expected = balance.GetValueOrDefault(id);
                if (row.Remaining - row.Receivable != expected)
                    gaps.Add((id, expected, row.Remaining - row.Receivable));
                rows.Add(row);
            }
        }

        return (rows, gaps);
    }

    /// <summary>
    /// Hàm làm gì: Σ <c>Balance</c> các bill của mỗi đơn (VW-22 <see cref="IFolioBalanceView.GetBillsAsync"/>, lô ≤ 100, đọc hết các trang). Khung nhìn từ chối ⇒ REPORT_FAILED (thông điệp riêng không chuyển cho người dùng).
    /// Tác dụng phụ: 1+ lần đọc.
    /// </summary>
    /// <param name="batch">Mã đơn (≤ 100).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã đơn ⇒ Balance.</returns>
    private async Task<Dictionary<int, decimal>> BalancesAsync(List<int> batch, CancellationToken ct)
    {
        var result = new Dictionary<int, decimal>();
        for (var page = 1; ; page++)
        {
            var bills = await _balances.GetBillsAsync(new FolioBillQuery(batch, null, page, FolioRules.MaxPageSize), ct);
            if (!bills.IsAccepted)
                throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "VW-22");
            foreach (var bill in bills.Items)
                result[bill.ReservationId] = result.GetValueOrDefault(bill.ReservationId) + bill.Balance;
            if (bills.Items.Count == 0 || page * FolioRules.MaxPageSize >= bills.Total)
                return result;
        }
    }

    /// <summary>
    /// Hàm làm gì: công nợ đối tác còn lại của mỗi đơn tại D (R-15-19-23; VW-20): đối tác của các khoản Receivable (<see cref="IFolioReceivableView.GetByIdsAsync"/>) → sổ công nợ của đối tác (<see cref="PartnerDebtReader"/>,
    /// MỘT lần mỗi đối tác mỗi lần chạy — bộ đệm <paramref name="ledgers"/>) → Σ <c>Outstanding</c> của dòng thuộc đơn. Tác dụng phụ: chỉ đọc (GAPS G3: VW-20 chưa lọc theo danh sách đơn).
    /// </summary>
    /// <param name="receivableIds">Mã giao dịch Receivable của lô.</param>
    /// <param name="batch">Mã đơn của lô.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="ledgers">Bộ đệm sổ theo đối tác.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã đơn ⇒ còn nợ.</returns>
    private async Task<Dictionary<int, decimal>> PartnerDebtOfAsync(IEnumerable<int> receivableIds, List<int> batch, DateTime systemDate, Dictionary<int, PartnerDebtLedger> ledgers, CancellationToken ct)
    {
        var ids = receivableIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var partnerIds = (await _receivables.GetByIdsAsync(ids, ct)).Select(x => x.PartnerId).Distinct().ToList();
        var wanted = batch.ToHashSet();
        var result = new Dictionary<int, decimal>();
        foreach (var partnerId in partnerIds)
        {
            ct.ThrowIfCancellationRequested();
            if (!ledgers.TryGetValue(partnerId, out var ledger))
                ledgers[partnerId] = ledger = await _partnerDebts.LoadAsync(partnerId, systemDate, ct);
            foreach (var line in ledger.Lines.Where(x => wanted.Contains(x.ReservationId)))
                result[line.ReservationId] = result.GetValueOrDefault(line.ReservationId) + line.Outstanding;
        }

        return result;
    }
}
