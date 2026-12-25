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
/// F-15-18 Báo cáo thanh toán của khách (M5) của <see cref="GuestReportService"/>: giao dịch Nature Payment lọc ở CSDL (khoảng DateSystem, Loại, Hình thức, Ca, đơn / phòng); trang đọc ở CSDL; hai bảng tổng cộng trên
/// PHÉP CHIẾU cột (trần cứng, ReadMark + đọc lặp D) ở lần gọi đầu; bảng ca KHÔNG lọc trang (R-15-18-14…35). KHÔNG ô Người ghi (DEV CHỐT 5).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Chiếu cột dòng giao dịch thanh toán.</summary>
    private static readonly Expression<Func<Transaction, Transaction>> PaymentSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, ReservationId = x.ReservationId, FolioReservationRoomId = x.FolioReservationRoomId, RoomId = x.RoomId, ServiceId = x.ServiceId,
        PaymentKind = x.PaymentKind, Total = x.Total, PaymentRef = x.PaymentRef, ShiftId = x.ShiftId, Page = x.Page, ReferentType = x.ReferentType, CreatedUser = x.CreatedUser,
    };

    /// <inheritdoc />
    public Task<APIResponse<GuestReportPaymentPageDTO>> GetGuestPayments(GuestReportPaymentQuery query, CancellationToken ct = default)
        => RunAsync($"GetGuestPayments {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} s[{Ids(query.ServiceIds)}] k[{Ids(query.PaymentKinds)}] shift {query.ShiftId}", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var first = query.ReadMark is null;
            return APIResponseWith<GuestReportPaymentPageDTO>.StatusOk(await BuildPaymentsAsync(query, query.PageIndex, query.PageSize, first, query.ReadMark, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính F-15-18 (Xem, Xuất, In dùng chung). Tham số: bộ lọc; trang (≤ 0 ⇒ mọi dòng, trần đọc = <paramref name="rowCap"/>); <paramref name="withTables"/> — tính hai bảng tổng (lần gọi đầu / Xuất / In);
    /// mốc client gửi (lật trang). Trả về: kết quả. Tác dụng phụ: chỉ đọc; mã dịch vụ lạ ⇒ NOT_FOUND; kiểm chéo R-15-18-29 sai ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = mọi dòng).</param>
    /// <param name="withTables">Tính hai bảng tổng.</param>
    /// <param name="readMark">Mốc client gửi.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <param name="rowCap">Trần số dòng giao dịch khi lấy mọi dòng (Xuất 50.000 / In 2.000).</param>
    /// <param name="overflow">Lỗi khi vượt trần dòng.</param>
    /// <returns>Kết quả.</returns>
    private async Task<GuestReportPaymentPageDTO> BuildPaymentsAsync(GuestReportPaymentQuery query, int pageIndex, int pageSize, bool withTables, int? readMark, CancellationToken ct,
        int rowCap = 0, Func<GuestReportException>? overflow = null)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var (filter, filterText) = await PaymentFilterAsync(query, ct);
        var mark = await ResolveReadMarkAsync(readMark, ct);
        var dataAt = Now();
        var listFilter = query.IncludeCancelled ? filter : SearchBuilder.Combine(filter, x => x.Page != GuestReportRules.CancelledPage);
        var result = new GuestReportPaymentPageDTO { PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = from <= systemDate && systemDate <= to };

        List<Transaction> items;
        if (pageSize > 0)
        {
            var page = await _transactions.SearchPagedAsync(pageIndex, pageSize, InRangeWithMark(listFilter, from, to, systemDate, mark), q => q.OrderBy(x => x.DateSystem).ThenBy(x => x.Id), PaymentSelect, cancellationToken: ct);
            items = page.Data ?? [];
            result.TotalRows = (int)(page.Total ?? items.Count);
        }
        else
        {
            items = (await ReadLedgerAsync(listFilter, from, to, systemDate, mark, PaymentSelect, x => x.Id, x => x.Total, rowCap, overflow!, ct)).OrderBy(x => x.DateSystem).ThenBy(x => x.Id).ToList();
            result.TotalRows = items.Count;
        }

        result.Rows = await PaymentRowsAsync(items, ct);
        if (withTables)
        {
            // Một lần đọc KHÔNG lọc trang (bảng ca — R-15-18-28); bảng theo hình thức lọc trang trong bộ nhớ khi hộp huỷ tắt (R-15-18-15).
            var all = await ReadTransactionsAsync(filter, from, to, systemDate, mark, ct);
            var methodsSource = query.IncludeCancelled ? all : all.Where(x => x.Page != GuestReportRules.CancelledPage).ToList();
            var names = await ServiceNamesAsync(all.Select(x => x.ServiceId), ct);
            (result.Methods, result.MethodTotal) = GuestReportMath.MethodRows(methodsSource, names);
            (result.Shifts, result.ShiftTotal) = GuestReportMath.ShiftRows(all);
            result.CrossCheckSkipped = query.ShiftId is not null && !query.IncludeCancelled;
            var cashByMethod = result.Methods.Where(x => x.IsCash == true).Sum(x => x.NetReceived);
            if (!result.CrossCheckSkipped && result.ShiftTotal.NetCash != cashByMethod)
            {
                _logger.LogWarning("Báo cáo khách F-15-18 lệch kiểm chéo ca {Shift} ≠ hình thức {Method} — {Filter}", result.ShiftTotal.NetCash, cashByMethod, filterText);
                throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "ShiftCash=MethodCash");   // R-15-18-29
            }
        }

        result.Header = await HeaderAsync(EGuestReportKind.GuestPayments, $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; {filterText}", systemDate, dataAt, mark, ct,
            await PaymentShownTextAsync(query, from, to, ct));
        if (result.CrossCheckSkipped)
            result.Header.Notes.Add(GuestReportRules.MsgCrossCheckSkipped);
        if (result.HasSystemDay)
            result.Header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
        return result;
    }

    /// <summary>
    /// Hàm làm gì: điều kiện CSDL + chuỗi bộ lọc (mã + cờ) của F-15-18 (R-15-18-4, 8…12): Nature Payment; Loại (1…4 giá trị trong 0…3; rỗng ⇒ KIND_REQUIRED; ngoài miền ⇒ PARAM_INVALID); Hình thức (mã của khách sạn,
    /// Nature Payment — lạ ⇒ NOT_FOUND); Ca (≤ 0 ⇒ SHIFT_INVALID) hoặc chỉ không gắn ca; đơn / phòng của ô tìm. Tác dụng phụ: 0–3 lần đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(điều kiện, chuỗi bộ lọc).</returns>
    private async Task<(Expression<Func<Transaction, bool>> Filter, string Text)> PaymentFilterAsync(GuestReportPaymentQuery query, CancellationToken ct)
    {
        var kinds = (query.PaymentKinds ?? []).Distinct().ToList();
        if (kinds.Count == 0)
            throw new GuestReportException(GuestReportRules.CodeKindRequired, GuestReportRules.MsgKindRequired, nameof(query.PaymentKinds));
        if (kinds.Any(x => x is < GuestReportRules.KindPayment or > GuestReportRules.KindReceivable))
            throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(query.PaymentKinds));
        if (!query.UnassignedShiftOnly && query.ShiftId is <= 0)
            throw new GuestReportException(GuestReportRules.CodeShiftInvalid, GuestReportRules.MsgShiftInvalid, nameof(query.ShiftId));
        var keyword = GuestReportRules.NormalizeKeyword(query.Keyword, nameof(query.Keyword));
        var serviceIds = (query.ServiceIds ?? []).Distinct().ToList();
        if (serviceIds.Count > 0)
        {
            var paymentTypes = await _serviceTypes.SearchAsync(predicate: x => x.Nature != EServiceTypeNature.Revenue, orderBy: null, select: x => x.Id, cancellationToken: ct);
            if (await _services.CountAsync(x => serviceIds.Contains(x.Id) && paymentTypes.Contains(x.ServiceTypeId), ct) != serviceIds.Count)
                throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.ServiceIds));
        }

        var kindBytes = kinds.Select(x => (byte?)x).ToList();
        Expression<Func<Transaction, bool>> filter = x => x.Nature == GuestReportRules.NaturePayment && kindBytes.Contains(x.PaymentKind);   // MỘT lần gọi cho cả danh sách Loại (R-15-18-9)
        if (serviceIds.Count > 0)
            filter = SearchBuilder.Combine(filter, x => serviceIds.Contains(x.ServiceId));
        if (query.UnassignedShiftOnly)
            filter = SearchBuilder.Combine(filter, x => x.ShiftId == null);
        else if (query.ShiftId is { } shift)
            filter = SearchBuilder.Combine(filter, x => x.ShiftId == shift);   // mã ca của khách sạn khác / không tồn tại ⇒ rỗng (R-15-18-4 c)
        if (keyword is not null)
        {
            var (orders, rooms) = await MatchKeywordAsync(keyword, ct);
            filter = SearchBuilder.Combine(filter, x => orders.Contains(x.ReservationId) || (x.RoomId != null && rooms.Contains(x.RoomId.Value)));
        }

        var shiftText = query.UnassignedShiftOnly ? "Chỉ không gắn ca bật" : query.ShiftId is { } s ? $"Ca {s}" : "Ca -";
        var text = $"Hình thức {Ids(serviceIds)}; Loại {Ids(kinds)}; {shiftText}; Gồm đã huỷ {(query.IncludeCancelled ? "bật" : "tắt")}{(keyword is null ? string.Empty : "; Tìm kiếm: có nhập")}";
        return (filter, text);
    }

    /// <summary>
    /// Hàm làm gì: dựng dòng F-15-18 (R-15-18-17…21): Số tiền = −Total; khách = khách đại diện của phòng-đơn chịu ghi nợ, không có thì người đặt; phòng / «Sổ quỹ chung» / «-»; hình thức; ca; người thu.
    /// Tác dụng phụ: các lần đọc theo lô (không gọi khi rỗng).
    /// </summary>
    /// <param name="items">Giao dịch.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng.</returns>
    private async Task<List<GuestReportPaymentRowDTO>> PaymentRowsAsync(IReadOnlyCollection<Transaction> items, CancellationToken ct)
    {
        if (items.Count == 0)
            return [];
        var orders = await ReservationsAsync(items.Select(x => x.ReservationId), ct);
        var guests = await RepresentativeNamesAsync(items.Where(x => x.FolioReservationRoomId is not null).Select(x => x.FolioReservationRoomId!.Value), ct);
        var rooms = await RoomCodesAsync(items.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        var names = await ServiceNamesAsync(items.Select(x => x.ServiceId), ct);
        var rows = items.Select(x =>
        {
            orders.TryGetValue(x.ReservationId, out var order);
            return new GuestReportPaymentRowDTO
            {
                Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, BookingReference = order?.BookingReference,
                RoomLabel = x.RoomId is { } roomId ? rooms.GetValueOrDefault(roomId) ?? "-" : x.FolioReservationRoomId is null ? GuestReportRules.LabelGeneralLedger : "-",
                GuestName = x.FolioReservationRoomId is { } stay && guests.TryGetValue(stay, out var name) && name.Length > 0 ? name : order?.OrdererFullName,
                ServiceName = names.GetValueOrDefault(x.ServiceId), PaymentKind = x.PaymentKind ?? GuestReportRules.KindPayment, PaymentKindLabel = GuestReportRules.PaymentKindLabel(x.PaymentKind),
                Amount = -x.Total, PaymentRef = string.IsNullOrWhiteSpace(x.PaymentRef) ? "-" : x.PaymentRef,
                ShiftLabel = x.ShiftId is { } shift ? shift.ToString(System.Globalization.CultureInfo.InvariantCulture) : GuestReportRules.LabelNoShift,
                TransactionKind = GuestReportRules.TransactionKind(x.Page, x.ReferentType), CreatedUser = x.CreatedUser,
            };
        }).ToList();
        await _userMapping.MapUserObjectsAsync<GuestReportPaymentRowDTO, MinApplicationUserDTO>(rows);
        return rows;
    }

    /// <summary>Hàm làm gì: tên dịch vụ theo Id (VW-07; kể cả Ngừng sử dụng). Tác dụng phụ: một lần đọc (không đọc khi rỗng).</summary>
    /// <param name="serviceIds">Mã dịch vụ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id ⇒ tên.</returns>
    private async Task<Dictionary<int, string>> ServiceNamesAsync(IEnumerable<int> serviceIds, CancellationToken ct)
    {
        var ids = serviceIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _services.SearchAsync(predicate: x => ids.Contains(x.Id), orderBy: null, select: x => new Service { Id = x.Id, Name = x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
    }
}
