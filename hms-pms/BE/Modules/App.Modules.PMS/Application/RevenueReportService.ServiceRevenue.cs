using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-04 Doanh thu theo nhóm dịch vụ (M5) + hộp chi tiết giao dịch (M6) của <see cref="RevenueReportService"/>; bảng dòng dùng lại cho khối (b) của F-15-08 (R-15-08-13).
/// Loại dịch vụ = <c>Service.ServiceTypeId</c> của <c>ServiceId</c> đã chép (R-15-04-25); cột là tổng cột đã lưu (R-15-04-19); KHÔNG lọc Page (R-15-04-22).
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPageDTO<RevenueReportServiceRowDTO>>> GetServiceRevenue(RevenueReportServiceQuery query, CancellationToken ct = default)
        => RunAsync("GetServiceRevenue " + ServiceFilter(query, IdsText(query.ServiceTypeIds)), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportPageDTO<RevenueReportServiceRowDTO>>.StatusOk(await BuildServiceRevenueAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính Doanh thu theo nhóm dịch vụ (R-15-04-14…28): lọc Revenue + khoảng (ReadMark, đọc lặp ngày D), Giảm giá toàn đơn, Loại dịch vụ; dòng theo loại / dịch vụ (+ ngày); Tỷ trọng; Lệch; phép kiểm cộng.
    /// Tham số: bộ lọc, trang (cỡ ≤ 0 ⇒ mọi dòng). Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<RevenueReportPageDTO<RevenueReportServiceRowDTO>> BuildServiceRevenueAsync(RevenueReportServiceQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        RevenueReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        RevenueReportRules.ValidateOption(query.DiscountFilter, 2, nameof(query.DiscountFilter));
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var wantedTypes = (query.ServiceTypeIds ?? []).Distinct().ToList();
        if (wantedTypes.Count > 0 && await _serviceTypes.CountAsync(x => wantedTypes.Contains(x.Id), ct) != wantedTypes.Count)
            throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, nameof(query.ServiceTypeIds));
        var dataAt = Now();
        var (all, mark) = await ReadTransactionsAsync(from, to, systemDate, null, ct);
        var txs = all.Where(x => x.Nature == RevenueReportRules.NatureRevenue
            && (query.DiscountFilter == 0 || (query.DiscountFilter == 1 ? x.IsDiscountTrans : !x.IsDiscountTrans))).ToList();
        var (services, types) = await ServiceCatalogAsync(txs.Select(x => x.ServiceId), ct);
        if (wantedTypes.Count > 0)
            txs = txs.Where(x => services.TryGetValue(x.ServiceId, out var s) && wantedTypes.Contains(s.ServiceTypeId)).ToList();

        var (rows, total, mismatches, mismatchCount) = ServiceRows(txs, services, types, query.ViewMode == 1, query.GroupByDate, ct);
        if (mismatches.Count > 0)
            await _userMapping.MapUserObjectsAsync<RevenueReportMismatchDTO, MinApplicationUserDTO>(mismatches);   // dải lệch hiện tên người ghi (R-15-04-21, 32)
        return new RevenueReportPageDTO<RevenueReportServiceRowDTO>
        {
            Header = await HeaderAsync(ERevenueReportKind.ServiceRevenue, ServiceFilter(query, IdsText(query.ServiceTypeIds)), systemDate, dataAt, mark, ct,
                ServiceFilter(query, ReportFilterText.Names(query.ServiceTypeIds, types.ToDictionary(x => x.Key, x => x.Value.Name)))),
            Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize,
            HasSystemDay = to >= systemDate, MismatchCount = mismatchCount, Mismatches = mismatches,
        };
    }

    /// <summary>Hàm làm gì: dịch vụ (Id, loại, mã, tên) của các mã trong giao dịch + MỌI loại dịch vụ của khách sạn (VW-07). Tác dụng phụ: hai lần đọc (chiếu cột).</summary>
    /// <param name="serviceIds">Mã dịch vụ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(dịch vụ, loại dịch vụ).</returns>
    private async Task<(Dictionary<int, Service> Services, Dictionary<int, ServiceType> Types)> ServiceCatalogAsync(IEnumerable<int> serviceIds, CancellationToken ct)
    {
        var ids = serviceIds.Distinct().ToList();
        var services = ids.Count == 0 ? [] : await _services.SearchAsync(predicate: x => ids.Contains(x.Id), orderBy: null,
            select: x => new Service { Id = x.Id, ServiceTypeId = x.ServiceTypeId, Code = x.Code, Name = x.Name }, cancellationToken: ct);
        var types = await _serviceTypes.GetAllAsync(ct);
        return (services.ToDictionary(x => x.Id), types.ToDictionary(x => x.Id));
    }

    /// <summary>
    /// Hàm làm gì: dựng dòng Doanh thu theo loại dịch vụ / dịch vụ (+ ngày) (R-15-04-13, 18, 24, 26, 27), hàng Tổng, Lệch (≤ 20 nhóm (ngày, dịch vụ, thuế suất, người ghi) — R-15-04-21) và phép kiểm cộng (R-15-04-20).
    /// Tham số: giao dịch Revenue đã lọc; danh mục; <paramref name="byService"/> — Xem theo dịch vụ; <paramref name="byDate"/> — Chia theo ngày. Trả về: (dòng, Tổng, lệch, số lệch). Tác dụng phụ: không.
    /// </summary>
    /// <param name="txs">Giao dịch Revenue.</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="types">Loại dịch vụ.</param>
    /// <param name="byService">Xem theo dịch vụ.</param>
    /// <param name="byDate">Chia theo ngày.</param>
    /// <param name="ct">Token huỷ (kiểm mỗi nhóm).</param>
    /// <returns>Kết quả.</returns>
    internal static (List<RevenueReportServiceRowDTO> Rows, RevenueReportServiceRowDTO Total, List<RevenueReportMismatchDTO> Mismatches, int MismatchCount) ServiceRows(
        IReadOnlyCollection<RevenueReportTxRow> txs, IReadOnlyDictionary<int, Service> services, IReadOnlyDictionary<int, ServiceType> types, bool byService, bool byDate, CancellationToken ct = default)
    {
        int TypeOf(RevenueReportTxRow tx) => services.TryGetValue(tx.ServiceId, out var s) ? s.ServiceTypeId : 0;
        string TypeName(int id) => types.TryGetValue(id, out var t) ? t.Name : string.Empty;
        string TypeCode(int id) => types.TryGetValue(id, out var t) ? t.Code : string.Empty;

        var rows = new List<RevenueReportServiceRowDTO>();
        var baseRows = new List<RevenueReportServiceRowDTO>();
        var typeGroups = txs.GroupBy(TypeOf).Select(g => (TypeId: g.Key, Txs: g.ToList(), Total: g.Sum(x => x.Total)))
            .OrderByDescending(x => x.Total).ThenBy(x => TypeCode(x.TypeId), StringComparer.Ordinal).ToList();
        foreach (var group in typeGroups)
        {
            ct.ThrowIfCancellationRequested();
            if (!byService)
            {
                var typeRows = byDate
                    ? group.Txs.GroupBy(x => x.DateSystem.Date).OrderBy(x => x.Key).Select(d => ServiceRow(TypeName(group.TypeId), 0, group.TypeId, TypeCode(group.TypeId), null, null, d.Key, d.ToList(), false)).ToList()
                    : [ServiceRow(TypeName(group.TypeId), 0, group.TypeId, TypeCode(group.TypeId), null, null, null, group.Txs, false)];
                rows.AddRange(typeRows);
                baseRows.AddRange(typeRows);
                continue;
            }

            rows.Add(ServiceRow(TypeName(group.TypeId), 0, group.TypeId, TypeCode(group.TypeId), null, null, null, group.Txs, false));
            var serviceGroups = group.Txs.GroupBy(x => x.ServiceId).Select(g => (ServiceId: g.Key, Txs: g.ToList(), Total: g.Sum(x => x.Total)))
                .OrderByDescending(x => x.Total).ThenBy(x => services.TryGetValue(x.ServiceId, out var s) ? s.Code : string.Empty, StringComparer.Ordinal);
            foreach (var service in serviceGroups)
            {
                ct.ThrowIfCancellationRequested();
                var known = services.TryGetValue(service.ServiceId, out var s);
                var name = known ? s!.Name : string.Empty;
                var code = known ? s!.Code : null;
                var serviceRows = byDate
                    ? service.Txs.GroupBy(x => x.DateSystem.Date).OrderBy(x => x.Key).Select(d => ServiceRow(name, 1, group.TypeId, TypeCode(group.TypeId), service.ServiceId, code, d.Key, d.ToList(), true)).ToList()
                    : [ServiceRow(name, 1, group.TypeId, TypeCode(group.TypeId), service.ServiceId, code, null, service.Txs, true)];
                rows.AddRange(serviceRows);
                baseRows.AddRange(serviceRows);
            }
        }

        var total = ServiceRow(RevenueReportRules.LabelTotal, 0, null, null, null, null, null, txs, false);
        total.Mismatch = baseRows.Sum(x => x.Mismatch);
        total.SharePercent = total.Total != 0 ? 100.0m : null;
        foreach (var row in rows)
            row.SharePercent = total.Total == 0 ? null : RevenueReportMath.Percent(row.Total, total.Total);
        RevenueReportMath.EnsureSum("Service.NetAmount", baseRows.Sum(x => x.NetAmount), total.NetAmount);
        RevenueReportMath.EnsureSum("Service.ServiceCharge", baseRows.Sum(x => x.ServiceCharge), total.ServiceCharge);
        RevenueReportMath.EnsureSum("Service.Tax", baseRows.Sum(x => x.Tax), total.Tax);
        RevenueReportMath.EnsureSum("Service.Total", baseRows.Sum(x => x.Total), total.Total);

        var mismatchGroups = txs.GroupBy(x => (Date: x.DateSystem.Date, x.ServiceId, x.TaxRate, x.CreatedUser))
            .Select(g => (g.Key, Amount: g.Sum(x => x.Total) - g.Sum(x => x.TotalFirstTax + x.TotalService + x.TotalTax)))
            .Where(x => x.Amount != 0).OrderBy(x => x.Key.Date).ThenBy(x => x.Key.ServiceId).ToList();
        var mismatches = mismatchGroups.Take(RevenueReportRules.MaxMismatches).Select(x => new RevenueReportMismatchDTO
        {
            Date = x.Key.Date, ServiceId = x.Key.ServiceId, ServiceName = services.TryGetValue(x.Key.ServiceId, out var s) ? s.Name : string.Empty,
            TaxRate = x.Key.TaxRate, CreatedUser = x.Key.CreatedUser, Amount = x.Amount,
        }).ToList();
        return (rows, total, mismatches, mismatchGroups.Count);
    }

    /// <summary>Hàm làm gì: một dòng tổng các cột đã lưu (R-15-04-18, 19, 24): Số lượng chỉ ở dòng dịch vụ; Lệch = Tổng cộng − ba khoản. Tác dụng phụ: không.</summary>
    private static RevenueReportServiceRowDTO ServiceRow(string label, int level, int? typeId, string? typeCode, int? serviceId, string? serviceCode, DateTime? date, IReadOnlyCollection<RevenueReportTxRow> txs, bool withQuantity)
    {
        var net = txs.Sum(x => x.TotalFirstTax);
        var charge = txs.Sum(x => x.TotalService);
        var tax = txs.Sum(x => x.TotalTax);
        var total = txs.Sum(x => x.Total);
        return new RevenueReportServiceRowDTO
        {
            Label = label, Level = level, ServiceTypeId = typeId, ServiceTypeCode = typeCode, ServiceId = serviceId, ServiceCode = serviceCode, Date = date,
            Quantity = withQuantity ? txs.Sum(x => x.Quantity) : null, NetAmount = net, ServiceCharge = charge, Tax = tax, Total = total,
            Mismatch = total - (net + charge + tax), TransactionCount = txs.Count,
        };
    }

    /// <summary>Hàm làm gì: bộ lọc F-15-04 dạng chuỗi (ngày + MÃ — R-15-04-41, 42). Tác dụng phụ: không.</summary>
    private static string ServiceFilter(RevenueReportServiceQuery query, string serviceTypes)
        => $"{RangeText(query.FromDate, query.ToDate)}; loại dịch vụ {serviceTypes}; xem theo {(query.ViewMode == 1 ? "dịch vụ" : "loại dịch vụ")}; " +
           $"giảm giá toàn đơn {(query.DiscountFilter switch { 1 => "Chỉ khoản giảm", 2 => "Trừ khoản giảm", _ => "Tất cả" })}; chia theo ngày {(query.GroupByDate ? "Có" : "Không")}";

    /// <inheritdoc />
    public Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetServiceRevenueDetail(RevenueReportServiceDetailQuery query, CancellationToken ct = default)
        => RunAsync("GetServiceRevenueDetail", async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var systemDate = await RequireSystemDateAsync(token);
            var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
            if (query.Date is { } day)
            {
                if (day.Date < from || day.Date > to)
                    throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, nameof(query.Date));
                (from, to) = (day.Date, day.Date);
            }

            List<int> serviceIds;
            if (query.ServiceId is { } serviceId)
            {
                if (!await _services.AnyAsync(x => x.Id == serviceId, token))
                    throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, nameof(query.ServiceId));
                serviceIds = [serviceId];
            }
            else if (query.ServiceTypeId is { } typeId)
            {
                if (!await _serviceTypes.AnyAsync(x => x.Id == typeId, token))
                    throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, nameof(query.ServiceTypeId));
                serviceIds = await _services.SearchAsync(predicate: x => x.ServiceTypeId == typeId, orderBy: null, select: x => x.Id, cancellationToken: token);
            }
            else
            {
                throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, nameof(query.ServiceTypeId));
            }

            var start = from;
            var endExclusive = to.AddDays(1);
            var mark = await ResolveReadMarkAsync(query.ReadMark, token);   // cùng mốc của lần Xem M5 ⇒ tổng chi tiết = số của dòng (R-15-04-30)
            var page = await _transactions.SearchPagedAsync(query.PageIndex, query.PageSize,
                x => x.Nature == RevenueReportRules.NatureRevenue && x.DateSystem >= start && x.DateSystem < endExclusive && serviceIds.Contains(x.ServiceId) && x.Id <= mark,
                q => q.OrderBy(x => x.Id), ListSelect, cancellationToken: token);
            var rows = await TransactionRowsAsync(page.Data ?? [], includeNote: false, token);
            return APIResponse<List<RevenueReportTransactionRowDTO>>.CreatePaged(rows, page.Total ?? rows.Count, query.PageSize, query.PageIndex);
        }, ct);

    /// <summary>
    /// Hàm làm gì: đổi giao dịch sang dòng chi tiết (R-15-04-30, R-15-08-22): Mã đặt phòng (VW-04), mã phòng snapshot (VW-07), loại dịch vụ, nhãn Loại giao dịch, tên người ghi (lõi); Ghi chú chỉ khi <paramref name="includeNote"/>.
    /// Tác dụng phụ: ba lần đọc (chiếu cột) + ánh xạ tên — không N+1.
    /// </summary>
    /// <param name="items">Giao dịch.</param>
    /// <param name="includeNote">Kèm Ghi chú (chỉ màn M7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng.</returns>
    private async Task<List<RevenueReportTransactionRowDTO>> TransactionRowsAsync(IReadOnlyCollection<Transaction> items, bool includeNote, CancellationToken ct)
    {
        var reservationIds = items.Select(x => x.ReservationId).Distinct().ToList();
        var roomIds = items.Where(x => x.RoomId.HasValue).Select(x => x.RoomId!.Value).Distinct().ToList();
        var references = reservationIds.Count == 0 ? [] : await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id), orderBy: null,
            select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference }, cancellationToken: ct);
        var rooms = roomIds.Count == 0 ? [] : await _rooms.SearchAsync(predicate: x => roomIds.Contains(x.Id), orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: ct);
        var (services, types) = await ServiceCatalogAsync(items.Select(x => x.ServiceId), ct);
        var bookingOf = references.ToDictionary(x => x.Id, x => x.BookingReference);
        var roomOf = rooms.ToDictionary(x => x.Id, x => x.Code);

        var rows = items.Select(x => new RevenueReportTransactionRowDTO
        {
            Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, BookingReference = bookingOf.GetValueOrDefault(x.ReservationId),
            RoomCode = x.RoomId is { } roomId ? roomOf.GetValueOrDefault(roomId) : null, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page, ServiceName = x.ServiceName,
            ServiceTypeName = services.TryGetValue(x.ServiceId, out var s) && types.TryGetValue(s.ServiceTypeId, out var t) ? t.Name : null,
            Quantity = x.Quantity, NetAmount = x.TotalFirstTax, ServiceCharge = x.TotalService, Tax = x.TotalTax, Total = x.Total, ShiftId = x.ShiftId,
            TransactionKind = RevenueReportRules.TransactionKind(x.Page, x.ReferentType), Note = includeNote ? x.Note : null, CreatedUser = x.CreatedUser,
        }).ToList();
        if (rows.Count > 0)
            await _userMapping.MapUserObjectsAsync<RevenueReportTransactionRowDTO, MinApplicationUserDTO>(rows);
        return rows;
    }
}
