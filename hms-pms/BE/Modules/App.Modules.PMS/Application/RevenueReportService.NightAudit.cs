using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-08 Báo cáo Night Audit (M7) của <see cref="RevenueReportService"/>: một ngày có dòng Close (R-15-08-6) — đầu báo cáo (R-15-08-7, 8), khối (a)…(h) (R-15-08-11…21) và bảng giao dịch cùng ReadMark (R-15-08-22…26).
/// KHÔNG chạy lại kiểm GATE-05, KHÔNG ghi (R-15-08-1).
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportNightAuditDTO>> GetNightAudit(RevenueReportNightAuditQuery query, CancellationToken ct = default)
        => RunAsync("GetNightAudit " + NightAuditFilter(query.Date), async token => APIResponseWith<RevenueReportNightAuditDTO>.StatusOk(await BuildNightAuditAsync(query.Date, token)), ct);

    /// <summary>
    /// Hàm làm gì: tính báo cáo Night Audit của ngày <paramref name="date"/> (trống ⇒ ngày Close mới nhất). Tham số: ngày; token. Trả về: báo cáo (không gồm bảng giao dịch).
    /// Tác dụng phụ: chỉ đọc; chưa có dòng Close ⇒ NO_CLOSED_DAY; ngày không có dòng Close ⇒ PARAM_INVALID.
    /// </summary>
    /// <param name="date">Ngày kinh doanh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Báo cáo.</returns>
    private async Task<RevenueReportNightAuditDTO> BuildNightAuditAsync(DateTime? date, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (day, latestClosedDay) = await ResolveClosedDayAsync(date, ct);
        var next = day.AddDays(1);
        var logs = await _nightLogs.GetAllAsync(x => x.Date >= day && x.Date < next && x.Action != ENightAuditAction.SetDate, ct);
        var close = logs.Where(x => x.Action == ENightAuditAction.Close).OrderByDescending(x => x.Id).First();
        var reopened = logs.OrderByDescending(x => x.Id).First().Action == ENightAuditAction.Reopen;
        var states = RevenueReportMath.DayStates(logs);
        var dataAt = Now();
        var (txs, mark) = await ReadTransactionsAsync(day, day, systemDate, null, ct);

        // (a) công suất + doanh thu phòng (R-15-08-11, 12)
        var typeIds = (await RoomTypesAsync(null, ct)).Select(x => x.Id).ToList();
        var available = (await AvailabilityAsync(day, day, systemDate, typeIds, states, ct)).Values.Sum();
        var sold = (await ReadStaysAsync(day, day, ct)).Count(x => RevenueReportMath.IsSold(x) && RevenueReportMath.Covers(x, day));
        var arrivals = await _reservationRooms.CountAsync(x => (x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout) && x.CheckInTime >= day && x.CheckInTime < next, ct);
        var dayOnly = DateOnly.FromDateTime(day);
        var departures = await _reservationRooms.CountAsync(x => x.Status == EReservationRoomStatus.Checkout && x.StatusDateSystem == dayOnly, ct);
        var notConfigured = RevenueReportMath.RoomDayNotConfigured(await RoomDayBoundAsync(ct), txs);
        var roomRevenue = txs.Where(RevenueReportMath.IsRoomRevenue).Sum(x => x.Total);

        // (b) doanh thu theo loại dịch vụ (R-15-08-13)
        var (services, types) = await ServiceCatalogAsync(txs.Select(x => x.ServiceId), ct);
        var (typeRows, typeTotal, mismatches, mismatchCount) = ServiceRows(txs.Where(x => x.Nature == RevenueReportRules.NatureRevenue).ToList(), services, types, false, false, ct);

        // (c) thanh toán + thu công nợ đối tác (R-15-08-14)
        var paymentTxs = txs.Where(x => x.Nature == RevenueReportRules.NaturePayment).ToList();
        var payments = paymentTxs.GroupBy(x => (x.ServiceId, x.PaymentKind, x.IsCash))
            .Select(g => new RevenueReportPaymentRowDTO
            {
                Label = services.TryGetValue(g.Key.ServiceId, out var s) ? s.Name : string.Empty, ServiceId = g.Key.ServiceId, Kind = RevenueReportRules.PaymentKindLabel(g.Key.PaymentKind),
                IsCash = g.Key.IsCash, NetAmount = -g.Sum(x => x.Total),
            })
            .OrderBy(x => x.Label, StringComparer.CurrentCulture).ToList();
        RevenueReportMath.EnsureSum("NightAudit.Payments", payments.Sum(x => x.NetAmount), -paymentTxs.Sum(x => x.Total));
        var receipts = await _partnerReceipts.SearchAsync(predicate: x => x.DateSystem >= day && x.DateSystem < next, orderBy: null,
            select: x => new PartnerReceipt { Kind = x.Kind, Amount = x.Amount }, cancellationToken: ct);
        var partnerCollection = receipts.Where(x => x.Kind == 0).Sum(x => x.Amount) - receipts.Where(x => x.Kind == 1).Sum(x => x.Amount);

        // (d) theo ca (R-15-08-15) — mỗi giao dịch vào ca và dấu của chính nó (không triệt tiêu)
        var shiftTxs = paymentTxs.Where(x => x.ReferentType != FolioRules.ReferentSplit).ToList();   // cặp chết của lệnh chia không phải tiền vào / ra
        var shifts = shiftTxs.GroupBy(x => x.ShiftId).OrderBy(x => x.Key is null).ThenBy(x => x.Key)
            .Select(g => new RevenueReportShiftRowDTO
            {
                ShiftId = g.Key,
                CashIn = Math.Abs(g.Where(x => x.IsCash && x.HasRealCash && x.Total < 0).Sum(x => x.Total)), CashOut = g.Where(x => x.IsCash && x.HasRealCash && x.Total > 0).Sum(x => x.Total),
                NonCashIn = Math.Abs(g.Where(x => !x.IsCash && x.Total < 0).Sum(x => x.Total)), NonCashOut = g.Where(x => !x.IsCash && x.Total > 0).Sum(x => x.Total),
                NoRealCash = g.Where(x => x.IsCash && !x.HasRealCash).Sum(x => Math.Abs(x.Total)), TransactionCount = g.Count(),
            }).ToList();
        RevenueReportMath.EnsureSum("NightAudit.Shifts", shifts.Sum(x => x.TransactionCount), shiftTxs.Count);

        // (h) niêm phong (R-15-08-20, 21) — số trên báo cáo đổi về dấu lưu
        var reportPayment = paymentTxs.Sum(x => x.Total);
        var reportCash = paymentTxs.Where(x => x.IsCash).Sum(x => x.Total);
        var seal = new List<RevenueReportSealRowDTO>
        {
            SealRow("Số giao dịch", close.SealTransactionCount, txs.Count(x => x.PostMode != FolioRules.PostModeSplit), reopened),
            SealRow("Tổng doanh thu", close.SealRevenue, typeTotal.Total, reopened),
            SealRow("Tổng thanh toán", close.SealPayment, reportPayment, reopened),
            SealRow("Tổng tiền mặt", close.SealCash, reportCash, reopened),
        };

        var result = new RevenueReportNightAuditDTO
        {
            Header = await HeaderAsync(ERevenueReportKind.NightAudit, NightAuditFilter(day), systemDate, dataAt, mark, ct),
            Date = day, Reopened = reopened, UserId = close.UserId, ClosedAt = close.CreatedDate, Note = close.Note,
            ReopenCount = logs.Count(x => x.Action == ENightAuditAction.Reopen),
            Available = available, Sold = sold, OccupancyPercent = RevenueReportMath.Percent(sold, available), Arrivals = arrivals, Departures = departures,
            RoomRevenue = notConfigured ? null : roomRevenue, NonLodgingRevenue = RevenueReportMath.NonLodgingRevenue(txs), Adr = notConfigured ? null : RevenueReportMath.Ratio(roomRevenue, sold),
            Revpar = notConfigured ? null : RevenueReportMath.Ratio(roomRevenue, available), RoomDayNotConfigured = notConfigured,
            ServiceTypes = typeRows, ServiceTotal = typeTotal, MismatchCount = mismatchCount, Mismatches = mismatches,
            Payments = payments, PartnerCollection = partnerCollection, Shifts = shifts, DebtChange = txs.Sum(x => x.Total),
            Deposit = latestClosedDay == day ? await DepositAsync(ct) : null,
            CheckCount = close.CheckCount, WarningCount = close.WarningCount, HighWarningCount = NightAuditSummary.HighWarningCount(close.CheckSummary),
            CheckSeconds = close.CheckDurationMs is { } ms ? RevenueReportMath.RoundHalfUp(ms / 1000m, 1) : null,
            Checks = await CheckRowsAsync(close.CheckSummary), Seal = seal, TransactionCount = txs.Count,
        };
        await _userMapping.MapUserObjectAsync<RevenueReportNightAuditDTO, MinApplicationUserDTO>(result);
        if (result.Mismatches.Count > 0)
            await _userMapping.MapUserObjectsAsync<RevenueReportMismatchDTO, MinApplicationUserDTO>(result.Mismatches);
        return result;
    }

    /// <summary>
    /// Hàm làm gì: ngày đã đóng cần xem (R-15-08-6): danh sách ngày có dòng Close của khách sạn; trống ⇒ NO_CLOSED_DAY; <paramref name="date"/> trống ⇒ ngày mới nhất; không có dòng Close ⇒ PARAM_INVALID.
    /// Trả về: (ngày, ngày Close mới nhất). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="date">Ngày yêu cầu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(ngày, ngày Close mới nhất).</returns>
    private async Task<(DateTime Day, DateTime LatestClosedDay)> ResolveClosedDayAsync(DateTime? date, CancellationToken ct)
    {
        var closedDays = (await _nightLogs.SearchAsync(predicate: x => x.Action == ENightAuditAction.Close, orderBy: null, select: x => x.Date, cancellationToken: ct))
            .Select(x => x.Date).Distinct().OrderByDescending(x => x).ToList();
        if (closedDays.Count == 0)
            throw new RevenueReportException(RevenueReportRules.CodeNoClosedDay, RevenueReportRules.MsgNoClosedDay);
        if (date is null)
            return (closedDays[0], closedDays[0]);
        if (!closedDays.Contains(date.Value.Date))
            throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, "Date");
        return (date.Value.Date, closedDays[0]);
    }

    /// <summary>
    /// Hàm làm gì: khối (f) Tiền cọc nhận trước (R-15-08-17): Σ |số dư| các bill ÂM của đơn Booked (VW-04 + VW-22 theo lô ≤ 100 mã, lô rỗng không gọi), tại thời điểm xem. Tác dụng phụ: chỉ đọc; VW-22 từ chối ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tiền cọc.</returns>
    private async Task<decimal> DepositAsync(CancellationToken ct)
    {
        var booked = await _reservations.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Booked, orderBy: q => q.OrderBy(x => x.Id), select: x => x.Id, cancellationToken: ct);
        var sum = 0m;
        foreach (var batch in booked.Chunk(RevenueReportRules.ReservationBatch))
        {
            for (var page = 1; ; page++)
            {
                var result = await _balances.GetBillsAsync(new FolioBillQuery(batch, "negative", page, FolioRules.MaxPageSize), ct);
                if (!result.IsAccepted)
                    throw new RevenueReportException(RevenueReportRules.CodeReportFailed, RevenueReportRules.MsgReportFailed, "NightAudit.Deposit");
                sum += result.Items.Sum(x => Math.Abs(x.Balance));
                if (page * FolioRules.MaxPageSize >= result.Total || result.Items.Count == 0)
                    break;
            }
        }

        return sum;
    }

    /// <summary>
    /// Hàm làm gì: khối (g) chi tiết từ <c>CheckSummary</c> (R-15-08-18): tách bằng bộ tách của MOD-11 (<see cref="NightAuditSummary.Parse"/>), mức nặng trước (H, R, W) rồi mã kiểm.
    /// Màn và bản in hiện TÊN kiểm, chữ của mức và TÊN người dùng (lõi), không hiện mã <c>NA-nn</c> / <c>R</c> / <c>u91</c>. Tác dụng phụ: một lần tra tên người dùng của lõi (không gọi khi không có người nào).
    /// </summary>
    private async Task<List<RevenueReportCheckRowDTO>> CheckRowsAsync(string? summary)
    {
        var lines = NightAuditSummary.Parse(summary).Where(x => x.Parsed)
            .OrderBy(x => x.Level switch { "H" => 0, "R" => 1, _ => 2 }).ThenBy(x => x.CheckCode, StringComparer.Ordinal).ToList();
        var people = lines.SelectMany(x => x.ByUser).Where(x => x.UserId is not null).Select(x => x.UserId!.Value).Distinct().Select(id => new RevenueReportCheckUserDTO { UserId = id }).ToList();
        if (people.Count > 0)
            await _userMapping.MapUserObjectsAsync<RevenueReportCheckUserDTO, MinApplicationUserDTO>(people);
        var names = people.Where(x => x.UserObject is { DisplayName.Length: > 0 }).ToDictionary(x => x.UserId, x => x.UserObject!.DisplayName);

        string Person(NightAuditUserCountDTO user)
            => user.Key == "khac" ? "Người khác" : user.UserId is { } id && names.TryGetValue(id, out var name) ? name : "Không xác định";

        return lines.Select(x => new RevenueReportCheckRowDTO
        {
            CheckCode = x.CheckCode ?? string.Empty, CheckName = NightAuditCheckNames.Name(x.CheckCode ?? string.Empty),
            Level = x.Level ?? string.Empty, LevelLabel = NightAuditCheckNames.LevelLabel(x.Level ?? string.Empty), IssueCount = x.IssueCount,
            ByUser = string.Join(", ", x.ByUser.Select(u => $"{Person(u)}: {u.Count}")),
            Reason = x.Level == "R" ? x.Reason : null,
        }).ToList();
    }

    /// <summary>Hàm làm gì: một dòng niêm phong (R-15-08-20, 21): Đối chiếu «-» khi ngày đã mở lại hoặc dòng Close cũ chưa niêm phong. Tác dụng phụ: không.</summary>
    private static RevenueReportSealRowDTO SealRow(string label, decimal? sealedValue, decimal reported, bool reopened) => new()
    {
        Label = label, Sealed = sealedValue, Reported = reported,
        Matched = reopened || sealedValue is null ? null : sealedValue.Value == reported, Difference = reopened || sealedValue is null ? null : reported - sealedValue.Value,
    };

    /// <inheritdoc />
    public Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetNightAuditTransactions(RevenueReportNightAuditTransactionQuery query, CancellationToken ct = default)
        => RunAsync("GetNightAuditTransactions " + NightAuditFilter(query.Date), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var (day, _) = await ResolveClosedDayAsync(query.Date, token);
            var next = day.AddDays(1);
            var mark = await ResolveReadMarkAsync(query.ReadMark, token);
            var page = await _transactions.SearchPagedAsync(query.PageIndex, query.PageSize,
                x => x.DateSystem >= day && x.DateSystem < next && x.Id <= mark, q => q.OrderBy(x => x.Id), ListWithNoteSelect, cancellationToken: token);
            var rows = await TransactionRowsAsync(page.Data ?? [], includeNote: true, token);
            return APIResponse<List<RevenueReportTransactionRowDTO>>.CreatePaged(rows, page.Total ?? rows.Count, query.PageSize, query.PageIndex);
        }, ct);

    /// <summary>Hàm làm gì: bộ lọc F-15-08 dạng chuỗi (khách sạn của vai trò + ngày — R-15-08-32). Tác dụng phụ: không.</summary>
    private static string NightAuditFilter(DateTime? day) => $"ngày kinh doanh {(day is { } d ? RevenueReportRules.Day(d) : "mới nhất")}";
}
