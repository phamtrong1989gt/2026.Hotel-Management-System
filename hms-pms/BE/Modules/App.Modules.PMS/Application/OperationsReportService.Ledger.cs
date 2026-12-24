using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-05 Sổ công nợ đang mở của <see cref="OperationsReportService"/>: Guest Ledger (bill còn dư của đơn Checkin), Tiền cọc nhận trước (bill âm của đơn Booked), City Ledger (VW-20) + hai hộp chi tiết.
/// VW-04 lọc trạng thái ⇒ VW-22 MỘT lần mỗi lô ≤ 100 mã đơn (đọc hết trang bill của lô), lô rỗng KHÔNG gọi; VW-22 từ chối ⇒ REPORT_FAILED (R-15-05-14, 42). Chỉ đọc; không ReadMark (R-15-05-40).
/// </summary>
public partial class OperationsReportService
{
    private const string SignNonZero = "NonZero";
    private const string SignPositive = "Positive";
    private const string SignNegative = "Negative";
    private static readonly string[] _ledgerSortable = ["BookingReference", "Debit", "Credit", "CheckInTime"];

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>>> GetGuestLedger(OperationsReportGuestLedgerQuery query, CancellationToken ct = default)
        => RunAsync("GetGuestLedger", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>>.StatusOk(
                await BuildGuestLedgerAsync(query.Keyword, query.BalanceKind, query.SortBy, query.SortType, query.PageIndex, query.PageSize, token));
        }, ct, query);

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportPageDTO<OperationsReportDepositRowDTO>>> GetDeposits(OperationsReportDepositQuery query, CancellationToken ct = default)
        => RunAsync("GetDeposits", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<OperationsReportPageDTO<OperationsReportDepositRowDTO>>.StatusOk(await BuildDepositsAsync(query.Keyword, query.PageIndex, query.PageSize, token));
        }, ct, query);

    /// <inheritdoc />
    /// <remarks>[Rule] Đơn không thuộc khách sạn (đọc THEO ĐIỀU KIỆN ⇒ không thấy) hoặc không Booked ⇒ NOT_FOUND (R-15-05-6). Tổng cột Tiền cọc = số của dòng đơn (R-15-05-26). [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<OperationsReportDepositBillDTO>>> GetDepositDetail(OperationsReportReservationQuery query, CancellationToken ct = default)
        => RunAsync("GetDepositDetail", async token =>
        {
            await RequireSystemDateAsync(token);
            var id = query.ReservationId;
            var reservation = (await _reservations.GetAllAsync(x => x.Id == id, token)).FirstOrDefault();
            if (reservation is null || reservation.Status != EReservationRoomStatus.Booked)
                throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, nameof(query.ReservationId));
            var bills = await BillsAsync([id], SignNegative, token);
            var folios = await FolioNamesAsync(bills, token);
            var rows = bills.Where(x => x.Balance < 0).OrderBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page)
                .Select(x => new OperationsReportDepositBillDTO { FolioReservationRoomId = x.FolioReservationRoomId, FolioName = folios.GetValueOrDefault(x.FolioReservationRoomId ?? 0, OperationsReportRules.LabelCommonFolio), Page = x.Page, Deposit = -x.Balance })
                .ToList();
            return APIResponseWith<List<OperationsReportDepositBillDTO>>.StatusOk(rows);
        }, ct, query);

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>>> GetCityLedger(OperationsReportCityLedgerQuery query, CancellationToken ct = default)
        => RunAsync("GetCityLedger", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>>.StatusOk(await BuildCityLedgerAsync(query.AsOfDate, query.PartnerId, query.PageIndex, query.PageSize, token));
        }, ct, query);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Đơn của đối tác có phần còn nợ &gt; 0 tại Đến ngày (R-15-05-37; cùng tập với bốn thẻ tuổi nợ — PartnerDebtMath cộng phần dương); sắp Phần còn nợ giảm dần; phép kiểm Σ = Σ bốn thẻ.
    /// [Side-effect] Chỉ đọc.
    /// </remarks>
    public Task<APIResponse<List<OperationsReportCityLedgerDetailRowDTO>>> GetCityLedgerDetail(OperationsReportCityLedgerDetailQuery query, CancellationToken ct = default)
        => RunAsync("GetCityLedgerDetail", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var systemDate = await RequireSystemDateAsync(token);
            await RequirePartnerAsync(query.PartnerId, token);
            var asOf = AsOf(query.AsOfDate, systemDate);
            var ledger = await _partnerDebts.LoadAsync(query.PartnerId, asOf, token);
            var open = ledger.Lines.Where(x => x.Outstanding > 0).ToList();
            OperationsReportMath.EnsureEqual("CityLedgerDetail", open.Sum(x => x.Outstanding), ledger.Age0To30 + ledger.Age31To60 + ledger.Age61To90 + ledger.AgeOver90);
            var rows = open.GroupBy(x => (x.ReservationId, x.BookingReference))
                .Select(g => new OperationsReportCityLedgerDetailRowDTO { ReservationId = g.Key.ReservationId, BookingReference = g.Key.BookingReference, TransactionCount = g.Count(), Outstanding = g.Sum(x => x.Outstanding), OldestDate = g.Min(x => x.DateSystem) })
                .OrderByDescending(x => x.Outstanding).ThenBy(x => x.BookingReference, StringComparer.Ordinal).ToList();
            return APIResponse<List<OperationsReportCityLedgerDetailRowDTO>>.CreatePaged(Slice(rows, query.PageIndex, query.PageSize), rows.Count, query.PageSize, query.PageIndex);
        }, ct, query);

    /// <summary>Hàm làm gì: đầu đơn (VW-04) theo trạng thái, CHIẾU năm cột dùng ở Guest Ledger / Tiền cọc (Id, mã đặt phòng, người đặt, đối tác, trạng thái) ở CSDL — review #47 minor 9. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="status">Trạng thái đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đơn đã chiếu cột.</returns>
    private Task<List<Reservation>> ReservationHeadsAsync(EReservationRoomStatus status, CancellationToken ct)
        => _reservations.SearchAsync(predicate: x => x.Status == status, orderBy: q => q.OrderBy(x => x.Id),
            select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference, OrdererFullName = x.OrdererFullName, PartnerId = x.PartnerId, Status = x.Status }, cancellationToken: ct);

    /// <summary>
    /// Hàm làm gì: dựng Guest Ledger (R-15-05-13…19): bill còn dư của đơn Checkin, lọc dấu theo Loại số dư, Folio / Khách / Ngày nhận-trả, ô Tìm kiếm, sắp, hàng Tổng (số bill, Σ Dư nợ, Σ Dư có KHÔNG bù trừ).
    /// Tác dụng phụ: đọc VW-04, VW-22 (theo lô), VW-03, VW-21, VW-09.
    /// </summary>
    /// <param name="keyword">Ô Tìm kiếm.</param>
    /// <param name="balanceKind">Loại số dư.</param>
    /// <param name="sortBy">Cột sắp.</param>
    /// <param name="sortType">Chiều sắp.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>> BuildGuestLedgerAsync(string? keyword, int balanceKind, string? sortBy, string? sortType, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        OperationsReportRules.ValidateOption(balanceKind, 2, "BalanceKind");
        var key = OperationsReportRules.NormalizeKeyword(keyword);
        var dataAt = Now();
        var reservations = (await ReservationHeadsAsync(EReservationRoomStatus.Checkin, ct)).ToDictionary(x => x.Id);
        var sign = balanceKind switch { 1 => SignPositive, 2 => SignNegative, _ => SignNonZero };
        var bills = await BillsAsync(reservations.Keys, sign, ct);
        var stays = await StaysOfAsync(bills.Select(x => x.ReservationId), ct);
        var folios = await FolioNamesAsync(bills, ct, stays);
        var guests = await GuestNamesByStayAsync(stays.Select(x => x.Id), ct);
        var partners = await PartnersAsync(reservations.Values.Select(x => x.PartnerId), ct);
        var staysByReservation = stays.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<OperationsReportGuestLedgerRowDTO>();
        foreach (var bill in bills.Where(x => x.Balance != 0))
        {
            var reservation = reservations[bill.ReservationId];
            var own = staysByReservation.GetValueOrDefault(bill.ReservationId) ?? [];
            var folioStays = bill.FolioReservationRoomId is { } rr ? own.Where(x => x.Id == rr).ToList() : own;
            var names = folioStays.SelectMany(x => guests.GetValueOrDefault(x.Id) ?? []).Distinct().ToList();
            var folioName = bill.FolioReservationRoomId is { } fid ? folios.GetValueOrDefault(fid, OperationsReportRules.LabelUnassigned) : OperationsReportRules.LabelCommonFolio;
            if (!OperationsReportMath.Matches(key, [reservation.BookingReference, reservation.OrdererFullName, folioName, .. names]))
                continue;
            rows.Add(new OperationsReportGuestLedgerRowDTO
            {
                ReservationId = reservation.Id, BookingReference = reservation.BookingReference, FolioReservationRoomId = bill.FolioReservationRoomId, FolioName = folioName, Page = bill.Page,
                Guests = OperationsReportMath.GuestNames(names), OrdererFullName = reservation.OrdererFullName, PartnerName = partners.GetValueOrDefault(reservation.PartnerId)?.Name ?? string.Empty,
                CheckInTime = folioStays.Count == 0 ? null : folioStays.Min(x => x.CheckInTime), CheckOutTime = folioStays.Count == 0 ? null : folioStays.Max(x => x.CheckOutTime),
                Debit = bill.Balance > 0 ? bill.Balance : 0, Credit = bill.Balance < 0 ? -bill.Balance : 0,
            });
        }

        var sorted = SortLedger(rows, sortBy, sortType);
        var total = new OperationsReportGuestLedgerRowDTO { Label = OperationsReportRules.LabelTotal, BillCount = sorted.Count, Debit = sorted.Sum(x => x.Debit), Credit = sorted.Sum(x => x.Credit) };
        var searched = key is null ? string.Empty : "; Tìm kiếm: có nhập";
        var filter = $"Loại số dư: {balanceKind}{searched}";
        var shown = $"Loại số dư: {balanceKind switch { 1 => "Chỉ dư nợ", 2 => "Chỉ dư có", _ => "Tất cả khác 0" }}{searched}";
        return new OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>
        {
            Header = await HeaderAsync(EOperationsReportKind.GuestLedger, filter, systemDate, dataAt, ct, shown), Rows = Slice(sorted, pageIndex, pageSize), Total = total, TotalRows = sorted.Count,
            PageIndex = pageIndex, PageSize = pageSize,
        };
    }

    /// <summary>Hàm làm gì: sắp Guest Ledger (R-15-05-18): mặc định |số dư| giảm dần rồi mã đặt phòng, Folio, Trang; cột bấm được qua ListStandard. Tác dụng phụ: không.</summary>
    /// <param name="rows">Dòng.</param>
    /// <param name="sortBy">Cột.</param>
    /// <param name="sortType">Chiều.</param>
    /// <returns>Dòng đã sắp.</returns>
    private static List<OperationsReportGuestLedgerRowDTO> SortLedger(List<OperationsReportGuestLedgerRowDTO> rows, string? sortBy, string? sortType)
    {
        var valid = ListStandard.ValidateSortBy(sortBy, _ledgerSortable);
        var column = _ledgerSortable.FirstOrDefault(x => string.Equals(x, valid, StringComparison.OrdinalIgnoreCase));
        var ascending = ListStandard.IsAscending(sortType);
        IOrderedEnumerable<OperationsReportGuestLedgerRowDTO> ordered = column switch
        {
            "BookingReference" => ascending ? rows.OrderBy(x => x.BookingReference, StringComparer.Ordinal) : rows.OrderByDescending(x => x.BookingReference, StringComparer.Ordinal),
            "Debit" => ascending ? rows.OrderBy(x => x.Debit) : rows.OrderByDescending(x => x.Debit),
            "Credit" => ascending ? rows.OrderBy(x => x.Credit) : rows.OrderByDescending(x => x.Credit),
            "CheckInTime" => ascending ? rows.OrderBy(x => x.CheckInTime) : rows.OrderByDescending(x => x.CheckInTime),
            _ => rows.OrderByDescending(x => x.Debit + x.Credit),
        };
        return ordered.ThenBy(x => x.BookingReference, StringComparer.Ordinal).ThenBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page).ToList();
    }

    /// <summary>
    /// Hàm làm gì: dựng thẻ Tiền cọc nhận trước (R-15-05-22…25): đơn Booked có ≥ 1 bill âm; Tiền cọc = Σ |bill âm|, Dư nợ chưa nhận phòng = Σ bill dương (KHÔNG bù trừ); sắp Tiền cọc giảm dần rồi mã đặt phòng.
    /// Tác dụng phụ: đọc VW-04, VW-22 (theo lô), VW-03.
    /// </summary>
    /// <param name="keyword">Ô Tìm kiếm.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<OperationsReportPageDTO<OperationsReportDepositRowDTO>> BuildDepositsAsync(string? keyword, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var key = OperationsReportRules.NormalizeKeyword(keyword);
        var dataAt = Now();
        var reservations = (await ReservationHeadsAsync(EReservationRoomStatus.Booked, ct)).ToDictionary(x => x.Id);
        var bills = await BillsAsync(reservations.Keys, SignNonZero, ct);
        var withDeposit = bills.Where(x => x.Balance < 0).Select(x => x.ReservationId).ToHashSet();
        var stays = await StaysOfAsync(withDeposit, ct);
        var partners = await PartnersAsync(withDeposit.Select(x => reservations[x].PartnerId), ct);

        var rows = new List<OperationsReportDepositRowDTO>();
        foreach (var group in bills.Where(x => withDeposit.Contains(x.ReservationId)).GroupBy(x => x.ReservationId))
        {
            var reservation = reservations[group.Key];
            var partnerName = partners.GetValueOrDefault(reservation.PartnerId)?.Name ?? string.Empty;
            if (!OperationsReportMath.Matches(key, reservation.BookingReference, reservation.OrdererFullName, partnerName))
                continue;
            var booked = stays.Where(x => x.ReservationId == group.Key && x.Status == EReservationRoomStatus.Booked).ToList();
            rows.Add(new OperationsReportDepositRowDTO
            {
                ReservationId = reservation.Id, BookingReference = reservation.BookingReference, OrdererFullName = reservation.OrdererFullName, PartnerName = partnerName,
                EarliestCheckIn = booked.Count == 0 ? null : booked.Min(x => x.CheckInTime).Date, RoomCount = booked.Count,
                DepositBillCount = group.Count(x => x.Balance < 0), Deposit = -group.Where(x => x.Balance < 0).Sum(x => x.Balance), UnpaidDebit = group.Where(x => x.Balance > 0).Sum(x => x.Balance),
            });
        }

        var sorted = rows.OrderByDescending(x => x.Deposit).ThenBy(x => x.BookingReference, StringComparer.Ordinal).ToList();
        var total = new OperationsReportDepositRowDTO { Label = OperationsReportRules.LabelTotal, ReservationCount = sorted.Count, Deposit = sorted.Sum(x => x.Deposit), UnpaidDebit = sorted.Sum(x => x.UnpaidDebit) };
        return new OperationsReportPageDTO<OperationsReportDepositRowDTO>
        {
            Header = await HeaderAsync(EOperationsReportKind.Deposit, key is null ? string.Empty : "Tìm kiếm: có nhập", systemDate, dataAt, ct), Rows = Slice(sorted, pageIndex, pageSize), Total = total,
            TotalRows = sorted.Count, PageIndex = pageIndex, PageSize = pageSize, Notes = [OperationsReportRules.MsgDepositNote],
        };
    }

    /// <summary>
    /// Hàm làm gì: dựng City Ledger (R-15-05-27…36) từ VW-20 tại Đến ngày: mỗi đối tác còn phần còn nợ hoặc Dư chưa phân bổ một dòng; phép kiểm Σ bốn thẻ − Dư chưa phân bổ = Công nợ phải thu (R-15-05-33);
    /// sắp Công nợ giảm dần rồi tên [AI-PROPOSED: SRS không nêu thứ tự]. Tác dụng phụ: đọc VW-20 (toàn khách sạn), đối tác, nhóm.
    /// </summary>
    /// <param name="asOfDate">Đến ngày.</param>
    /// <param name="partnerId">Đối tác (trống = mọi đối tác).</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>> BuildCityLedgerAsync(DateTime? asOfDate, int? partnerId, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        if (partnerId is { } pid)
            await RequirePartnerAsync(pid, ct);
        var asOf = AsOf(asOfDate, systemDate);
        var dataAt = Now();
        // review #47 minor 7: có Đối tác ⇒ đọc MỘT sổ (LoadAsync), không dựng sổ mọi đối tác rồi lọc.
        List<PartnerDebtLedger> ledgers = partnerId is { } onlyPartner ? [await _partnerDebts.LoadAsync(onlyPartner, asOf, ct)] : await _partnerDebts.LoadAllAsync(asOf, ct);
        var partners = await PartnersAsync(ledgers.Select(x => x.PartnerId), ct);
        var groupIds = partners.Values.Select(x => x.PartnerGroupId).Distinct().ToList();
        var groups = groupIds.Count == 0 ? [] : (await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        var rows = new List<OperationsReportCityLedgerRowDTO>();
        foreach (var ledger in ledgers)
        {
            var aging = ledger.Age0To30 + ledger.Age31To60 + ledger.Age61To90 + ledger.AgeOver90;
            if (aging == 0 && ledger.Unallocated == 0)
                continue;   // R-15-05-34
            OperationsReportMath.EnsureEqual("CityLedgerAging", aging - ledger.Unallocated, ledger.Debt);
            var open = ledger.Lines.Where(x => x.Outstanding > 0).ToList();
            var partner = partners.GetValueOrDefault(ledger.PartnerId);
            rows.Add(new OperationsReportCityLedgerRowDTO
            {
                PartnerId = ledger.PartnerId, PartnerName = partner?.Name ?? string.Empty, PartnerGroupName = partner is null ? string.Empty : groups.GetValueOrDefault(partner.PartnerGroupId, string.Empty),
                ReservationCount = open.Select(x => x.ReservationId).Distinct().Count(), TransactionCount = open.Count, Debt = ledger.Debt,
                Age0To30 = ledger.Age0To30, Age31To60 = ledger.Age31To60, Age61To90 = ledger.Age61To90, AgeOver90 = ledger.AgeOver90, Unallocated = ledger.Unallocated,
                OldestDate = open.Count == 0 ? null : open.Min(x => x.DateSystem), LatestDate = open.Count == 0 ? null : open.Max(x => x.DateSystem),
            });
        }

        var sorted = rows.OrderByDescending(x => x.Debt).ThenBy(x => x.PartnerName, StringComparer.CurrentCultureIgnoreCase).ToList();
        var total = new OperationsReportCityLedgerRowDTO
        {
            Label = OperationsReportRules.LabelTotal, Debt = sorted.Sum(x => x.Debt), Age0To30 = sorted.Sum(x => x.Age0To30), Age31To60 = sorted.Sum(x => x.Age31To60),
            Age61To90 = sorted.Sum(x => x.Age61To90), AgeOver90 = sorted.Sum(x => x.AgeOver90), Unallocated = sorted.Sum(x => x.Unallocated),
            ReservationCount = sorted.Sum(x => x.ReservationCount), TransactionCount = sorted.Sum(x => x.TransactionCount),
        };
        var notes = asOfDate is { } requested && requested.Date > systemDate ? new List<string> { OperationsReportRules.MsgAsOfAfterSystem(systemDate) } : [];
        var filter = $"Đến ngày: {OperationsReportRules.Day(asOf)}" + (partnerId is null ? string.Empty : $"; Đối tác: {partnerId}");
        var shown = $"Đến ngày: {OperationsReportRules.Day(asOf)}" + (partnerId is { } chosen ? $"; Đối tác: {partners.GetValueOrDefault(chosen)?.Name ?? chosen.ToString()}" : string.Empty);
        return new OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>
        {
            Header = await HeaderAsync(EOperationsReportKind.CityLedger, filter, systemDate, dataAt, ct, shown), Rows = Slice(sorted, pageIndex, pageSize), Total = total, TotalRows = sorted.Count,
            PageIndex = pageIndex, PageSize = pageSize, Notes = notes,
        };
    }

    /// <summary>Hàm làm gì: Đến ngày của City Ledger (R-15-05-31): trống ⇒ D; sau D ⇒ D. Tác dụng phụ: không.</summary>
    /// <param name="asOfDate">Ngày người dùng chọn.</param>
    /// <param name="systemDate">D.</param>
    /// <returns>Ngày tính.</returns>
    private static DateTime AsOf(DateTime? asOfDate, DateTime systemDate) => asOfDate is { } d && d.Date < systemDate ? d.Date : systemDate;

    /// <summary>Hàm làm gì: đối tác thuộc khách sạn (đọc THEO ĐIỀU KIỆN — khách sạn khác ⇒ không thấy) hoặc ném NOT_FOUND cho cả yêu cầu (R-15-05-6). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task RequirePartnerAsync(int partnerId, CancellationToken ct)
    {
        if (!await _partners.AnyAsync(x => x.Id == partnerId, ct))
            throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, "PartnerId");
    }

    /// <summary>
    /// Hàm làm gì: VW-22 cho tập đơn: MỘT lời gọi mỗi lô ≤ 100 mã (lô rỗng KHÔNG gọi), đọc hết các trang bill của lô; VW-22 từ chối ⇒ REPORT_FAILED (R-15-05-14, 42). Tác dụng phụ: đọc VW-22.
    /// </summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="sign">Dấu số dư.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Bill.</returns>
    private async Task<List<FolioBillBalance>> BillsAsync(IEnumerable<int> reservationIds, string sign, CancellationToken ct)
    {
        var result = new List<FolioBillBalance>();
        foreach (var batch in Batches(reservationIds))
        {
            var page = 1;
            while (true)
            {
                var response = await _balances.GetBillsAsync(new FolioBillQuery(batch, sign, page, FolioRules.MaxPageSize), ct);
                if (!response.IsAccepted)
                    throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, "VW-22");
                result.AddRange(response.Items);
                if (response.Items.Count == 0 || page * FolioRules.MaxPageSize >= response.Total)
                    break;
                page++;
            }
        }

        return result;
    }

    /// <summary>Hàm làm gì: phòng-đơn của các đơn (VW-03), theo lô ≤ 100 mã đơn. Tác dụng phụ: một lần đọc mỗi lô.</summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn.</returns>
    private async Task<List<OperationsReportStayRow>> StaysOfAsync(IEnumerable<int> reservationIds, CancellationToken ct)
    {
        var result = new List<OperationsReportStayRow>();
        foreach (var batch in Batches(reservationIds))
            result.AddRange(await _reservationRooms.SearchAsync(predicate: x => batch.Contains(x.ReservationId), orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct));
        return result;
    }

    /// <summary>Hàm làm gì: tên Folio của bill = mã phòng của phòng-đơn (VW-03 + VW-07) — «Chưa xếp» khi phòng-đơn chưa có phòng. Tác dụng phụ: đọc phòng-đơn (nếu chưa có) + phòng.</summary>
    /// <param name="bills">Bill.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <param name="known">Phòng-đơn đã đọc (tuỳ chọn).</param>
    /// <returns>Id phòng-đơn → tên Folio.</returns>
    private async Task<Dictionary<int, string>> FolioNamesAsync(IReadOnlyCollection<FolioBillBalance> bills, CancellationToken ct, IReadOnlyCollection<OperationsReportStayRow>? known = null)
    {
        var ids = bills.Where(x => x.FolioReservationRoomId is not null).Select(x => x.FolioReservationRoomId!.Value).ToHashSet();
        if (ids.Count == 0)
            return [];
        var stays = known ?? await StaysOfAsync(bills.Select(x => x.ReservationId), ct);
        var roomOf = stays.Where(x => ids.Contains(x.Id)).ToDictionary(x => x.Id, x => x.RoomId);
        var rooms = await RoomsAsync(roomOf.Values.Where(x => x is not null).Select(x => x!.Value), ct);
        return ids.ToDictionary(id => id, id => roomOf.GetValueOrDefault(id) is { } roomId && rooms.TryGetValue(roomId, out var room) ? room.Code : OperationsReportRules.LabelUnassigned);
    }

    /// <summary>Hàm làm gì: họ tên khách của từng phòng-đơn (VW-21 theo lô ≤ 100 + VW-09), theo thứ tự dòng VW-21. Tác dụng phụ: đọc VW-21 + VW-09.</summary>
    /// <param name="stayIds">Mã phòng-đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn → họ tên.</returns>
    private async Task<Dictionary<int, List<string>>> GuestNamesByStayAsync(IEnumerable<int> stayIds, CancellationToken ct)
    {
        var lines = new List<ReservationRoomCustomer>();
        foreach (var batch in Batches(stayIds))
            lines.AddRange(await _roomCustomers.GetAllAsync(x => batch.Contains(x.ReservationRoomId), ct));
        var names = await CustomerNamesAsync(lines.Select(x => x.CustomerId), ct);
        return lines.OrderBy(x => x.Id).GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.Select(x => names.GetValueOrDefault(x.CustomerId, string.Empty)).Where(x => x.Length > 0).Distinct().ToList());
    }
}
