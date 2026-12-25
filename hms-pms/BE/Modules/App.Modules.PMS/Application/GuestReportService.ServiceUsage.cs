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
/// F-15-17 Danh sách dịch vụ sử dụng (M4) của <see cref="GuestReportService"/>: giao dịch Nature Revenue lọc ở CSDL (khoảng DateSystem, dịch vụ, người ghi, đơn / phòng, trang ≠ 100 khi hộp huỷ tắt);
/// trang đọc ở CSDL (<c>SearchPagedAsync</c>); số dòng, hàng Tổng và dòng lệch GOM Ở CSDL (<c>CountAsync</c> / <c>SumAsync</c>) ở lần gọi đầu với ReadMark + đọc lặp ngày D (R-15-17-12…34).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Chiếu cột dòng chi tiết trên MÀN (có Ghi chú — OQ-M15-043).</summary>
    private static readonly Expression<Func<Transaction, Transaction>> UsageWithNoteSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, ReservationId = x.ReservationId, UseReservationRoomId = x.UseReservationRoomId, RoomId = x.RoomId, ServiceId = x.ServiceId, ServiceName = x.ServiceName,
        Quantity = x.Quantity, Price = x.Price, TotalDiscount = x.TotalDiscount, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total, IsNET = x.IsNET,
        Page = x.Page, ReferentType = x.ReferentType, BillType = x.BillType, CreatedUser = x.CreatedUser, Note = x.Note,
    };

    /// <summary>Chiếu cột dòng chi tiết cho Xuất / In — KHÔNG đọc Ghi chú (OQ-M15-043, DEV CHỐT 4).</summary>
    private static readonly Expression<Func<Transaction, Transaction>> UsageSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, ReservationId = x.ReservationId, UseReservationRoomId = x.UseReservationRoomId, RoomId = x.RoomId, ServiceId = x.ServiceId, ServiceName = x.ServiceName,
        Quantity = x.Quantity, Price = x.Price, TotalDiscount = x.TotalDiscount, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total, IsNET = x.IsNET,
        Page = x.Page, ReferentType = x.ReferentType, BillType = x.BillType, CreatedUser = x.CreatedUser,
    };

    /// <inheritdoc />
    public Task<APIResponse<GuestReportServiceUsagePageDTO>> GetServiceUsage(GuestReportServiceUsageQuery query, CancellationToken ct = default)
        => RunAsync($"GetServiceUsage {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} st[{Ids(query.ServiceTypeIds)}] s[{Ids(query.ServiceIds)}] u[{Ids(query.CreatedUserIds)}]", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var systemDate = await RequireSystemDateAsync(token);
            var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
            var filter = await UsageFilterAsync(query, token);
            var first = query.ReadMark is null;
            var mark = await ResolveReadMarkAsync(query.ReadMark, token);
            var dataAt = Now();
            var predicate = InRangeWithMark(filter, from, to, systemDate, mark);

            var page = await _transactions.SearchPagedAsync(query.PageIndex, query.PageSize, predicate, q => q.OrderBy(x => x.DateSystem).ThenBy(x => x.Id), UsageWithNoteSelect, cancellationToken: token);
            var result = new GuestReportServiceUsagePageDTO
            {
                Rows = await UsageRowsAsync(page.Data ?? [], token), TotalRows = (int)(page.Total ?? 0), PageIndex = query.PageIndex, PageSize = query.PageSize,
                HasSystemDay = from <= systemDate && systemDate <= to,
            };
            if (first)   // hàng Tổng + dòng lệch CHỈ ở lần gọi đầu; lật trang giữ số của lần đầu (R-15-17-30)
            {
                result.Total = await UsageTotalAsync(filter, from, to, systemDate, mark, token);
                var mismatch = SearchBuilder.Combine(predicate, x => x.Total != x.TotalFirstTax + x.TotalService + x.TotalTax);
                result.MismatchCount = await _transactions.CountAsync(mismatch, token);
                result.MismatchAmount = result.MismatchCount == 0 ? 0m : await _transactions.SumAsync(mismatch, x => x.Total - (x.TotalFirstTax + x.TotalService + x.TotalTax), token);
                result.Mismatches = result.MismatchCount == 0 ? [] : (await _transactions.SearchTopAsync(GuestReportRules.MaxMismatches, mismatch, q => q.OrderBy(x => x.DateSystem).ThenBy(x => x.Id),
                    x => new Transaction { Id = x.Id, DateSystem = x.DateSystem, ServiceName = x.ServiceName, Total = x.Total, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax }, cancellationToken: token))
                    .Select(x => new GuestReportMismatchDTO { TransactionId = x.Id, DateSystem = x.DateSystem, ServiceName = x.ServiceName, Amount = x.Total - (x.TotalFirstTax + x.TotalService + x.TotalTax) }).ToList();
                if (result.MismatchCount > 0)
                    _logger.LogWarning("Báo cáo khách F-15-17: {Count} giao dịch lệch Total ≠ thuần + phí + thuế (≤ 20 mã: {Ids}) — khách sạn {HotelId}, bộ lọc {Filter}", result.MismatchCount,
                        string.Join(",", result.Mismatches.Select(x => x.TransactionId)), await _hotelContext.GetHotelIdAsync(token), UsageFilterText(query, from, to));   // bộ lọc chỉ mã + cờ (R-15-17-38)
            }

            result.Header = await HeaderAsync(EGuestReportKind.ServiceUsage, UsageFilterText(query, from, to), systemDate, dataAt, mark, token,
                await UsageShownTextAsync(query, from, to, token));
            if (result.HasSystemDay)
                result.Header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
            return APIResponseWith<GuestReportServiceUsagePageDTO>.StatusOk(result);
        }, ct);

    /// <summary>
    /// Hàm làm gì: điều kiện CSDL của F-15-17 (R-15-17-4, 8…13): Nature Revenue; dịch vụ (kiểm mã thuộc khách sạn + Nature Revenue, thiếu ⇒ NOT_FOUND cho cả yêu cầu); người ghi (≤ 100); đơn / phòng của ô tìm
    /// (không khớp ⇒ điều kiện rỗng — kết quả rỗng, không lỗi); trang ≠ 100 khi hộp huỷ tắt. Tác dụng phụ: 1–4 lần đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Điều kiện giao dịch (chưa có khoảng ngày).</returns>
    private async Task<Expression<Func<Transaction, bool>>> UsageFilterAsync(GuestReportServiceUsageQuery query, CancellationToken ct)
    {
        var typeIds = (query.ServiceTypeIds ?? []).Distinct().ToList();
        var serviceIds = (query.ServiceIds ?? []).Distinct().ToList();
        var users = (query.CreatedUserIds ?? []).Distinct().ToList();
        if (users.Count > GuestReportRules.MaxCreatedUsers)
            throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(query.CreatedUserIds));
        var keyword = GuestReportRules.NormalizeKeyword(query.Keyword, nameof(query.Keyword));

        List<int>? services = null;
        if (typeIds.Count > 0 || serviceIds.Count > 0)
        {
            var revenueTypes = await _serviceTypes.SearchAsync(predicate: x => x.Nature == EServiceTypeNature.Revenue, orderBy: null, select: x => x.Id, cancellationToken: ct);
            if (typeIds.Any(x => !revenueTypes.Contains(x)))
                throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.ServiceTypeIds));
            if (serviceIds.Count > 0)
            {
                var found = await _services.SearchAsync(predicate: x => serviceIds.Contains(x.Id) && revenueTypes.Contains(x.ServiceTypeId), orderBy: null, select: x => new Service { Id = x.Id, ServiceTypeId = x.ServiceTypeId }, cancellationToken: ct);
                if (found.Count != serviceIds.Count)
                    throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, nameof(query.ServiceIds));
                services = found.Where(x => typeIds.Count == 0 || typeIds.Contains(x.ServiceTypeId)).Select(x => x.Id).ToList();
            }
            else
            {
                services = await _services.SearchAsync(predicate: x => typeIds.Contains(x.ServiceTypeId), orderBy: null, select: x => x.Id, cancellationToken: ct);
            }
        }

        Expression<Func<Transaction, bool>> filter = x => x.Nature == GuestReportRules.NatureRevenue;
        if (!query.IncludeCancelled)
            filter = SearchBuilder.Combine(filter, x => x.Page != GuestReportRules.CancelledPage);
        if (services is not null)
            filter = SearchBuilder.Combine(filter, x => services.Contains(x.ServiceId));
        if (users.Count > 0)
            filter = SearchBuilder.Combine(filter, x => users.Contains(x.CreatedUser));
        if (keyword is not null)
        {
            var (orders, rooms) = await MatchKeywordAsync(keyword, ct);
            filter = SearchBuilder.Combine(filter, x => orders.Contains(x.ReservationId) || (x.RoomId != null && rooms.Contains(x.RoomId.Value)));   // khớp cả hai ⇒ MỘT lần đọc, mỗi giao dịch một lần (R-15-17-9)
        }

        return filter;
    }

    /// <summary>
    /// Hàm làm gì: hàng Tổng F-15-17 GOM Ở CSDL (R-15-17-24, 30, 31): số giao dịch + Σ năm cột tiền; phần ngày đã qua ≤ mốc; phần ngày D đọc LẶP (so số dòng và từng tổng) tối đa 5 lượt. Dòng con KHÔNG cộng.
    /// Tác dụng phụ: 6 lần gom mỗi phần / lượt; D không ổn định ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="filter">Điều kiện giao dịch.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="mark">Mốc đọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Hàng Tổng.</returns>
    private async Task<GuestReportServiceUsageRowDTO> UsageTotalAsync(Expression<Func<Transaction, bool>> filter, DateTime from, DateTime to, DateTime systemDate, int mark, CancellationToken ct)
    {
        async Task<decimal[]> SumsAsync(Expression<Func<Transaction, bool>> p) =>
        [
            await _transactions.CountAsync(p, ct), await _transactions.SumAsync(p, x => x.TotalDiscount, ct), await _transactions.SumAsync(p, x => x.TotalFirstTax, ct),
            await _transactions.SumAsync(p, x => x.TotalService, ct), await _transactions.SumAsync(p, x => x.TotalTax, ct), await _transactions.SumAsync(p, x => x.Total, ct),
        ];

        var sums = new decimal[6];
        var pastEnd = to < systemDate ? to : systemDate.AddDays(-1);
        if (from <= pastEnd)
        {
            var start = from;
            var endExclusive = pastEnd.AddDays(1);
            sums = await SumsAsync(SearchBuilder.Combine(filter, x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark));
        }

        if (from <= systemDate && systemDate <= to)
        {
            var day = systemDate.Date;
            var next = day.AddDays(1);
            var today = SearchBuilder.Combine(filter, x => x.DateSystem >= day && x.DateSystem < next);
            string? previous = null;
            decimal[]? stable = null;
            for (var round = 0; round < GuestReportRules.MaxStableReads && stable is null; round++)
            {
                ct.ThrowIfCancellationRequested();
                var read = await SumsAsync(today);
                var signature = GuestReportMath.Signature(read);
                if (signature == previous)
                    stable = read;
                previous = signature;
            }

            if (stable is null)
                throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "StableReadDayD");
            sums = sums.Zip(stable, (a, b) => a + b).ToArray();
        }

        return new GuestReportServiceUsageRowDTO
        {
            ServiceName = GuestReportRules.LabelTotal, Count = (int)sums[0], Discount = sums[1], NetAmount = sums[2], ServiceCharge = sums[3], Tax = sums[4], Total = sums[5],
        };
    }

    /// <summary>
    /// Hàm làm gì: dựng dòng F-15-17 từ giao dịch của trang (R-15-17-17…21, 26, 27, 29): mã đơn + người đặt (VW-04 lô ≤ 100), khách đại diện của phòng-đơn phát sinh (VW-03 / VW-09), mã phòng, mã dịch vụ + nhóm
    /// (VW-07), dòng con sản phẩm (VW-05 TransactionItem — tên đã chép), tên người ghi (lõi). Tác dụng phụ: các lần đọc theo lô (không gọi khi trang rỗng).
    /// </summary>
    /// <param name="items">Giao dịch của trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng.</returns>
    private async Task<List<GuestReportServiceUsageRowDTO>> UsageRowsAsync(IReadOnlyCollection<Transaction> items, CancellationToken ct)
    {
        if (items.Count == 0)
            return [];
        var orders = await ReservationsAsync(items.Select(x => x.ReservationId), ct);
        var guests = await RepresentativeNamesAsync(items.Where(x => x.UseReservationRoomId is not null).Select(x => x.UseReservationRoomId!.Value), ct);
        var rooms = await RoomCodesAsync(items.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        var serviceIds = items.Select(x => x.ServiceId).Distinct().ToList();
        var services = (await _services.SearchAsync(predicate: x => serviceIds.Contains(x.Id), orderBy: null, select: x => new Service { Id = x.Id, Code = x.Code, ServiceTypeId = x.ServiceTypeId }, cancellationToken: ct))
            .ToDictionary(x => x.Id);
        var typeIds = services.Values.Select(x => x.ServiceTypeId).Distinct().ToList();
        var typeNames = (await _serviceTypes.SearchAsync(predicate: x => typeIds.Contains(x.Id), orderBy: null, select: x => new ServiceType { Id = x.Id, Name = x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var parentIds = items.Where(x => x.BillType == (byte)EBillType.BillItems).Select(x => x.Id).ToList();
        var children = new Dictionary<int, List<GuestReportServiceItemDTO>>();
        foreach (var batch in parentIds.Chunk(1_000))
        {
            var ids = batch.ToList();
            foreach (var item in await _transactionItems.SearchAsync(predicate: x => ids.Contains(x.TransactionId), orderBy: q => q.OrderBy(x => x.Id),
                         select: x => new TransactionItem { TransactionId = x.TransactionId, ProductName = x.ProductName, Quantity = x.Quantity, Price = x.Price, Total = x.Total }, cancellationToken: ct))
                (children.TryGetValue(item.TransactionId, out var list) ? list : children[item.TransactionId] = []).Add(new GuestReportServiceItemDTO
                {
                    ProductName = item.ProductName, Quantity = item.Quantity, Price = item.Price, Total = item.Total,
                });
        }

        var rows = items.OrderBy(x => x.DateSystem).ThenBy(x => x.Id).Select(x =>
        {
            orders.TryGetValue(x.ReservationId, out var order);
            services.TryGetValue(x.ServiceId, out var service);
            var gap = x.Total - (x.TotalFirstTax + x.TotalService + x.TotalTax);
            return new GuestReportServiceUsageRowDTO
            {
                Id = x.Id, DateSystem = x.DateSystem, BookingReference = order?.BookingReference, RoomCode = x.RoomId is { } roomId ? rooms.GetValueOrDefault(roomId) ?? "-" : "-",
                GuestName = x.UseReservationRoomId is { } stay && guests.TryGetValue(stay, out var name) && name.Length > 0 ? name : order?.OrdererFullName,
                ServiceCode = service?.Code, ServiceName = x.ServiceName, ServiceTypeName = service is null ? null : typeNames.GetValueOrDefault(service.ServiceTypeId),
                Quantity = x.Quantity, Price = x.Price, Discount = x.TotalDiscount, NetAmount = x.TotalFirstTax, ServiceCharge = x.TotalService, Tax = x.TotalTax, Total = x.Total, IsNet = x.IsNET,
                TransactionKind = GuestReportRules.TransactionKind(x.Page, x.ReferentType), Mismatch = gap == 0 ? null : gap, Note = x.Note, CreatedUser = x.CreatedUser,
                Items = children.GetValueOrDefault(x.Id) ?? [],
            };
        }).ToList();
        await _userMapping.MapUserObjectsAsync<GuestReportServiceUsageRowDTO, MinApplicationUserDTO>(rows);
        return rows;
    }

    /// <summary>Hàm làm gì: chuỗi bộ lọc F-15-17 cho đầu báo cáo / nhật ký — MÃ + cờ; ô tìm kiếm chỉ «Tìm kiếm: có nhập» (R-15-17-38). Tác dụng phụ: không.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <returns>Chuỗi.</returns>
    private static string UsageFilterText(GuestReportServiceUsageQuery query, DateTime from, DateTime to)
        => $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Loại dịch vụ {Ids(query.ServiceTypeIds)}; Dịch vụ {Ids(query.ServiceIds)}; Người ghi {Ids(query.CreatedUserIds)}; "
           + $"Gồm đã huỷ {(query.IncludeCancelled ? "bật" : "tắt")}{(string.IsNullOrWhiteSpace(query.Keyword) ? string.Empty : "; Tìm kiếm: có nhập")}";
}
