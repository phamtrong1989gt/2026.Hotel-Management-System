using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-11 Đối chiếu doanh thu và hoá đơn (M8) của <see cref="RevenueReportService"/>: đặt cạnh nhau doanh thu của sổ giao dịch (theo <c>DateSystem</c> và thuế suất ĐÃ CHÉP vào giao dịch) và tổng hoá đơn điện tử
/// đã phát hành (VW-12, theo ngày lập pháp lý) theo năm nhóm thuế suất; liệt kê bill của đơn hoàn tất chưa nằm trong hoá đơn còn hiệu lực. CHỈ ĐỌC (R-15-11-1).
/// </summary>
public partial class RevenueReportService
{
    /// <summary>Hoá đơn được tính (R-15-11-11): đã phát hành hoặc đã điều chỉnh.</summary>
    private static readonly IReadOnlyList<EInvoiceStatus> CountedInvoiceStatuses = [EInvoiceStatus.Issued, EInvoiceStatus.Adjusted];

    /// <inheritdoc />
    public Task<APIResponse<RevenueReportReconciliationDTO>> GetReconciliation(RevenueReportReconciliationQuery query, CancellationToken ct = default)
        => RunAsync("GetReconciliation " + PeriodText(query.FromDate, query.ToDate), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportReconciliationDTO>.StatusOk(await BuildReconciliationAsync(query.FromDate, query.ToDate, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> ExportReconciliation(RevenueReportReconciliationExportCommand command, CancellationToken ct = default)
        => RunAsync("ExportReconciliation " + PeriodText(command.FromDate, command.ToDate), async token =>
        {
            var report = await BuildReconciliationAsync(command.FromDate, command.ToDate, 1, 0, token);
            if (report.BillCount > RevenueReportRules.ExportLimit)
                throw new RevenueReportException(RevenueReportRules.CodeExportLimit, RevenueReportRules.MsgLimit(RevenueReportRules.ExportLimit));
            await RequireOutputLogAsync("Xuất", $"{RevenueReportRules.ReconciliationTrace}-EXPORT", RevenueReportRules.ReconciliationName, report.Header.FilterCodes, report.BillCount, token);
            var name = $"DoiChieuDoanhThu_{command.FromDate:yyyyMMdd}_{command.ToDate:yyyyMMdd}.xlsx";
            return APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = name, Content = RevenueReconciliationWorkbook.Build(report) });
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<RevenueReportReconciliationDTO>> PrintReconciliation(RevenueReportReconciliationExportCommand command, CancellationToken ct = default)
        => RunAsync("PrintReconciliation " + PeriodText(command.FromDate, command.ToDate), async token =>
        {
            var report = await BuildReconciliationAsync(command.FromDate, command.ToDate, 1, 0, token);
            if (report.BillCount > RevenueReportRules.PrintLimit)
                throw new RevenueReportException(RevenueReportRules.CodePrintLimit, RevenueReportRules.MsgLimit(RevenueReportRules.PrintLimit));
            await RequireOutputLogAsync("In", $"{RevenueReportRules.ReconciliationTrace}-PRINT", RevenueReportRules.ReconciliationName, report.Header.FilterCodes, report.BillCount, token);
            return APIResponseWith<RevenueReportReconciliationDTO>.StatusOk(report);
        }, ct);

    /// <summary>Hàm làm gì: chuỗi kỳ cho đầu báo cáo, nhật ký và log máy chủ (chỉ ngày). Tác dụng phụ: không.</summary>
    private static string PeriodText(DateTime? from, DateTime? to)
        => $"Từ {(from is { } f ? RevenueReportRules.Day(f) : "?")} đến {(to is { } t ? RevenueReportRules.Day(t) : "?")}";

    /// <summary>
    /// Hàm làm gì: tính cả hai bảng của một lần Xem / Xuất (R-15-11-6…22). Tham số: kỳ; trang của bảng bill (cỡ ≤ 0 ⇒ mọi dòng — Xuất). Trả về: kết quả. Tác dụng phụ: chỉ đọc; log máy chủ khi có dòng lệch.
    /// </summary>
    private async Task<RevenueReportReconciliationDTO> BuildReconciliationAsync(DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(fromDate, toDate, systemDate, afterSystemMessage: RevenueReportRules.MsgReconciliationAfterSystem);
        var dataAt = Now();
        var (txs, mark) = await ReadTransactionsAsync(from, to, systemDate, null, ct);
        var revenue = txs.Where(x => x.Nature == RevenueReportRules.NatureRevenue).ToList();
        var hasInvoices = await HasCountedInvoiceAsync(ct);
        var taxes = hasInvoices ? await ReadInvoiceTaxesAsync(from, to, ct) : [];

        var rows = new List<RevenueReportReconciliationRowDTO>();
        for (var group = 0; group < RevenueReportRules.ReconciliationGroups.Count; group++)
        {
            var ledger = revenue.Where(x => RateGroup(x.TaxRate) == group).ToList();
            var invoiced = taxes.Where(x => TaxTypeGroup(x.TaxRateType) == group).ToList();
            rows.Add(ReconciliationRow(RevenueReportRules.ReconciliationGroups[group],
                ledger.Sum(x => x.TotalFirstTax + x.TotalService), ledger.Sum(x => x.TotalTax), ledger.Sum(x => x.Total),
                hasInvoices ? invoiced.Sum(x => x.TotalAmountBeforeTax) : null, hasInvoices ? invoiced.Sum(x => x.TotalTaxAmount) : null));
        }

        var total = ReconciliationRow(RevenueReportRules.LabelTotal,
            rows.Sum(x => x.LedgerBeforeTax), rows.Sum(x => x.LedgerTax), rows.Sum(x => x.LedgerTotal),
            hasInvoices ? rows.Sum(x => x.InvoiceBeforeTax ?? 0m) : null, hasInvoices ? rows.Sum(x => x.InvoiceTax ?? 0m) : null);
        RevenueReportMath.EnsureSum("Reconciliation.Ledger", total.LedgerTotal, revenue.Sum(x => x.Total));
        var mismatched = rows.Where(x => x.Mismatch != 0m).Select(x => x.Label).ToList();
        if (mismatched.Count > 0)
            _logger.LogWarning("Đối chiếu doanh thu: tổng cộng khác trước thuế + thuế — khách sạn {HotelId}, {Period}, nhóm {Groups}",
                await _hotelContext.GetHotelIdAsync(ct), PeriodText(from, to), string.Join(", ", mismatched));

        var bills = await UnbilledBillsAsync(from, to, ct);
        return new RevenueReportReconciliationDTO
        {
            Header = await HeaderAsync(RevenueReportRules.ReconciliationName, PeriodText(from, to), systemDate, dataAt, mark, ct),
            Rows = rows, Total = total, HasInvoices = hasInvoices,
            Bills = Slice(bills, pageIndex, pageSize), BillCount = bills.Count, BillRevenueTotal = bills.Sum(x => x.RevenueTotal), PageIndex = pageIndex, PageSize = pageSize,
        };
    }

    /// <summary>Hàm làm gì: dựng một dòng đối chiếu; phía hoá đơn null ⇒ hoá đơn và chênh lệch đều trống. Tác dụng phụ: không.</summary>
    private static RevenueReportReconciliationRowDTO ReconciliationRow(string label, decimal beforeTax, decimal tax, decimal total, decimal? invoiceBeforeTax, decimal? invoiceTax)
    {
        var invoiceTotal = invoiceBeforeTax + invoiceTax;
        return new RevenueReportReconciliationRowDTO
        {
            Label = label, LedgerBeforeTax = beforeTax, LedgerTax = tax, LedgerTotal = total,
            InvoiceBeforeTax = invoiceBeforeTax, InvoiceTax = invoiceTax, InvoiceTotal = invoiceTotal,
            DiffBeforeTax = beforeTax - invoiceBeforeTax, DiffTax = tax - invoiceTax, DiffTotal = total - invoiceTotal,
            Mismatch = total - (beforeTax + tax),
        };
    }

    /// <summary>Hàm làm gì: nhóm của một mức thuế đã chép vào giao dịch (R-15-11-13): 0, 5, 8, 10 (so 3 chữ số thập phân) hoặc «Khác». Tác dụng phụ: không.</summary>
    private static int RateGroup(decimal taxRate)
    {
        var rate = Math.Round(taxRate, 3);
        for (var i = 0; i < RevenueReportRules.ReconciliationRates.Count; i++)
            if (RevenueReportRules.ReconciliationRates[i] == rate)
                return i;
        return RevenueReportRules.ReconciliationRates.Count;
    }

    /// <summary>Hàm làm gì: nhóm của một loại thuế suất trên hoá đơn (R-15-11-13, 14): ba loại «0%», không chịu thuế, không kê khai cùng nhóm 0%; giá trị thêm sau vào «Khác». Tác dụng phụ: không.</summary>
    private static int TaxTypeGroup(ETaxRateType type) => type switch
    {
        ETaxRateType.Percent0 or ETaxRateType.KCT_KhongChiuThue or ETaxRateType.KKKNT_KhongKeKhai => 0,
        ETaxRateType.Percent5 => 1,
        ETaxRateType.Percent8 => 2,
        ETaxRateType.Percent10 => 3,
        _ => 4,
    };

    /// <summary>Hàm làm gì: khách sạn đã có ít nhất một hoá đơn được tính hay chưa (R-15-11-18 — không lọc ngày). Tác dụng phụ: một lần đọc VW-12.</summary>
    private async Task<bool> HasCountedInvoiceAsync(CancellationToken ct)
        => (await _invoiceView.GetPageAsync(new EInvoiceReportQuery { Statuses = CountedInvoiceStatuses, PageSize = 1 }, ct)).Total > 0;

    /// <summary>
    /// Hàm làm gì: phần tổng theo loại thuế suất của hoá đơn được tính có ngày lập pháp lý trong kỳ (R-15-11-11), đọc hết mọi trang VW-12. VW-12 phân trang theo vị trí nên hoá đơn phát hành / huỷ GIỮA hai trang làm trang sau
    /// lặp hoặc sót: tổng số đổi, một hoá đơn đến hai lần hoặc đọc thiếu ⇒ đọc lại từ đầu (tối đa <see cref="RevenueReportRules.MaxStableReads"/> lượt), vẫn đổi ⇒ báo lỗi, không trả số lệch. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<EInvoiceReportTaxRow>> ReadInvoiceTaxesAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        for (var round = 0; round < RevenueReportRules.MaxStableReads; round++)
        {
            var taxes = new List<EInvoiceReportTaxRow>();
            var seen = new HashSet<int>();
            var total = 0;
            for (var page = 1; ; page++)
            {
                ct.ThrowIfCancellationRequested();
                var result = await _invoiceView.GetPageAsync(new EInvoiceReportQuery
                {
                    Statuses = CountedInvoiceStatuses, LegalInvoiceDateFrom = DateOnly.FromDateTime(from), LegalInvoiceDateTo = DateOnly.FromDateTime(to),
                    PageIndex = page, PageSize = EInvoiceReportView.MaxPageSize,
                }, ct);
                if (page == 1)
                    total = result.Total;
                if (total > RevenueReportRules.MaxScanInvoices)
                    throw TooHeavy();
                if (result.Total != total || !result.Invoices.All(x => seen.Add(x.Id)))
                    break;
                taxes.AddRange(result.Taxes);
                if (seen.Count >= total)
                    return taxes;
                if (result.Invoices.Count == 0)
                    break;
            }
        }

        throw new RevenueReportException(RevenueReportRules.CodeReportFailed, RevenueReportRules.MsgReportFailed, "InvoicePaging");
    }

    /// <summary>
    /// Hàm làm gì: bill chưa có hoá đơn của đơn hoàn tất trong kỳ (R-15-11-19…22): mọi phòng-đơn ở trạng thái cuối, ngày hoàn tất = <c>StatusDateSystem</c> lớn nhất; đơn Checkout / Cancel / NoShow;
    /// bill (đơn, Folio, trang ≠ 100) có tổng doanh thu &gt; 0 và không nằm trong hoá đơn còn hiệu lực (<c>IsLocked</c>). Đọc theo lô ≤ 100 đơn, không đọc từng đơn.
    /// Trả về: MỌI bill, sắp theo ngày hoàn tất, mã đặt phòng, Folio, trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<RevenueReportUnbilledRowDTO>> UnbilledBillsAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var first = DateOnly.FromDateTime(from);
        var last = DateOnly.FromDateTime(to);
        Expression<Func<ReservationRoom, bool>> finishedInPeriod = x => x.StatusDateSystem != null && x.StatusDateSystem >= first && x.StatusDateSystem <= last
            && (x.Status == EReservationRoomStatus.Checkout || x.Status == EReservationRoomStatus.Cancel || x.Status == EReservationRoomStatus.NoShow);
        if (await _reservationRooms.CountAsync(finishedInPeriod, ct) > ScanLimitStays)
            throw TooHeavy();
        var candidates = (await _reservationRooms.SearchAsync(predicate: finishedInPeriod, orderBy: null, select: x => x.ReservationId, cancellationToken: ct)).Distinct().OrderBy(x => x).ToList();

        var result = new List<RevenueReportUnbilledRowDTO>();
        var folioRoomIds = new Dictionary<int, int?>();
        var partnerOfBill = new Dictionary<int, int>();
        var scanned = 0;
        foreach (var batch in candidates.Chunk(RevenueReportRules.ReservationBatch))
        {
            ct.ThrowIfCancellationRequested();
            var ids = batch.ToList();
            var rooms = await _reservationRooms.SearchAsync(predicate: x => ids.Contains(x.ReservationId), orderBy: null,
                select: x => new ReservationRoom { Id = x.Id, ReservationId = x.ReservationId, RoomId = x.RoomId, Status = x.Status, StatusDateSystem = x.StatusDateSystem }, cancellationToken: ct);
            var completed = rooms.GroupBy(x => x.ReservationId)
                .Where(g => g.All(x => IsFinal(x.Status)))
                .Select(g => (Id: g.Key, Date: g.Max(x => x.StatusDateSystem)))
                .Where(x => x.Date is { } d && d >= first && d <= last)
                .ToDictionary(x => x.Id, x => x.Date!.Value);
            if (completed.Count == 0)
                continue;
            var done = completed.Keys.ToList();
            var orders = (await _reservations.SearchAsync(
                    predicate: x => done.Contains(x.Id) && (x.Status == EReservationRoomStatus.Checkout || x.Status == EReservationRoomStatus.Cancel || x.Status == EReservationRoomStatus.NoShow),
                    orderBy: null, select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference, PartnerId = x.PartnerId }, cancellationToken: ct))
                .ToDictionary(x => x.Id);
            if (orders.Count == 0)
                continue;
            var billed = orders.Keys.ToList();
            var lines = await _transactions.SearchAsync(
                predicate: x => billed.Contains(x.ReservationId) && x.Nature == RevenueReportRules.NatureRevenue && x.Page != RevenueReportRules.CancelledPage, orderBy: null,
                select: x => new Transaction { Id = x.Id, ReservationId = x.ReservationId, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page, Total = x.Total }, cancellationToken: ct);
            // A-131 mục 2: trần cộng dồn dòng giao dịch của bảng bill (gồm cả dòng ngoài kỳ, R-15-11-22) — vượt thì từ chối, không chạy tới hết giờ.
            scanned += lines.Count;
            if (scanned > ScanLimitTransactions)
                throw TooHeavy();
            var locked = (await _invoiceBills.SearchAsync(predicate: x => billed.Contains(x.ReservationId) && x.IsLocked, orderBy: null,
                    select: x => new EInvoiceReservation { Id = x.Id, ReservationId = x.ReservationId, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page }, cancellationToken: ct))
                .Select(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)).ToHashSet();
            foreach (var room in rooms)
                folioRoomIds[room.Id] = room.RoomId;

            foreach (var bill in lines.GroupBy(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)))
            {
                var sum = bill.Sum(x => x.Total);
                if (sum <= 0m || locked.Contains(bill.Key))
                    continue;
                var order = orders[bill.Key.ReservationId];
                partnerOfBill[order.Id] = order.PartnerId;
                result.Add(new RevenueReportUnbilledRowDTO
                {
                    ReservationId = order.Id, FolioReservationRoomId = bill.Key.FolioReservationRoomId, Page = bill.Key.Page, BookingReference = order.BookingReference,
                    CompletedDate = completed[order.Id].ToDateTime(TimeOnly.MinValue), TransactionCount = bill.Count(), RevenueTotal = sum,
                });
            }
        }

        await NameBillsAsync(result, folioRoomIds, partnerOfBill, ct);
        return result.OrderBy(x => x.CompletedDate).ThenBy(x => x.BookingReference, StringComparer.Ordinal).ThenBy(x => x.FolioName, StringComparer.Ordinal)
            .ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page).ToList();
    }

    /// <summary>Hàm làm gì: điền mã phòng của Folio («Sổ quỹ chung» khi bill không gắn phòng; «Chưa gán phòng» khi phòng-đơn chưa có phòng) và tên đối tác cho các bill (R-15-11-29). Tác dụng phụ: tối đa hai lần đọc.</summary>
    private async Task NameBillsAsync(List<RevenueReportUnbilledRowDTO> bills, IReadOnlyDictionary<int, int?> folioRoomIds, IReadOnlyDictionary<int, int> partnerOfBill, CancellationToken ct)
    {
        if (bills.Count == 0)
            return;
        var roomIds = bills.Select(x => x.FolioReservationRoomId is { } f ? folioRoomIds.GetValueOrDefault(f) : null).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var roomCodes = roomIds.Count == 0 ? new Dictionary<int, string>()
            : (await _rooms.SearchAsync(predicate: x => roomIds.Contains(x.Id), orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Code);
        var partnerIds = partnerOfBill.Values.Distinct().ToList();
        var partnerNames = (await _partners.SearchAsync(predicate: x => partnerIds.Contains(x.Id), orderBy: null, select: x => new Partner { Id = x.Id, Name = x.Name }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.Name);
        foreach (var bill in bills)
        {
            bill.PartnerName = partnerNames.GetValueOrDefault(partnerOfBill[bill.ReservationId]);
            bill.FolioName = bill.FolioReservationRoomId is not { } folio ? RevenueReportRules.LabelCommonFolio
                : folioRoomIds.GetValueOrDefault(folio) is { } room && roomCodes.TryGetValue(room, out var code) ? code : RevenueReportRules.LabelNoRoomFolio;
        }
    }

    /// <summary>Hàm làm gì: phòng-đơn đã ở trạng thái cuối (Checkout, Cancel, NoShow). Tác dụng phụ: không.</summary>
    private static bool IsFinal(EReservationRoomStatus status)
        => status is EReservationRoomStatus.Checkout or EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow;
}
