using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-15 Tỷ lệ huỷ và NoShow (M2) của <see cref="GuestReportService"/>: tập phòng-đơn theo Ngày nhận (VW-03 lọc ngày nhận) hoặc Ngày đặt (VW-04 lọc ngày tạo đơn → VW-03 theo lô đơn); đếm Đã đặt / Huỷ / Không đến;
/// Phí huỷ ghi trong kỳ theo NGÀY GHI SỔ (VW-05 CANCEL_FEE, ReadMark + đọc lặp D) — R-15-15-10…25.
/// </summary>
public partial class GuestReportService
{
    /// <inheritdoc />
    public Task<APIResponse<GuestReportCancelPageDTO>> GetCancelNoShow(GuestReportCancelQuery query, CancellationToken ct = default)
        => RunAsync($"GetCancelNoShow {query.FromDate:yyyy-MM-dd}…{query.ToDate:yyyy-MM-dd} v{query.ViewMode} b{query.BasisMode} t[{Ids(query.RoomTypeIds)}]", async token =>
        {
            GuestReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<GuestReportCancelPageDTO>.StatusOk(await BuildCancelAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính F-15-15 cho một bộ lọc (Xem, Xuất, In dùng chung). Tham số: bộ lọc, trang (≤ 0 ⇒ mọi dòng). Trả về: kết quả. Tác dụng phụ: chỉ đọc; mã loại phòng lạ ⇒ NOT_FOUND; vượt trần ⇒ RANGE_TOO_HEAVY.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    private async Task<GuestReportCancelPageDTO> BuildCancelAsync(GuestReportCancelQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        GuestReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        GuestReportRules.ValidateOption(query.BasisMode, 1, nameof(query.BasisMode));
        var selected = (query.RoomTypeIds ?? []).Distinct().ToList();
        var allTypes = await RoomTypesAsync(selected, ct);
        var typeNames = (selected.Count == 0 ? allTypes : await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id, x => x.Name);
        var dataAt = Now();
        var toExclusive = to.AddDays(1);

        // ── Tập phòng-đơn (R-15-15-10, 13): năm trạng thái 0…4 lọc ở CSDL (giá trị mới thêm theo CR-11 không đếm) ──
        Expression<Func<ReservationRoom, bool>> statusAndType = x => (byte)x.Status <= (byte)EReservationRoomStatus.Checkout && (selected.Count == 0 || selected.Contains(x.RoomTypeId));
        List<GuestReportStayRow> stays;
        Dictionary<int, int> groupOf = [];
        if (query.BasisMode == 0)
        {
            stays = await ReadStaysAsync(PTCore.Common.SearchBuilder.Combine(statusAndType, x => x.CheckInTime >= from && x.CheckInTime < toExclusive), ct);
        }
        else
        {
            if (await _reservations.CountAsync(x => x.CreatedDate >= from && x.CreatedDate < toExclusive, ct) > ScanLimitStays)
                throw TooHeavy();
            var orders = await _reservations.SearchAsync(predicate: x => x.CreatedDate >= from && x.CreatedDate < toExclusive, orderBy: q => q.OrderBy(x => x.Id),
                select: x => new Reservation { Id = x.Id, PartnerGroupId = x.PartnerGroupId }, cancellationToken: ct);
            groupOf = orders.ToDictionary(x => x.Id, x => x.PartnerGroupId);
            stays = await ReadStaysOfAsync(groupOf.Keys, statusAndType, ct);
        }

        // ── Phí huỷ ghi trong kỳ (R-15-15-18, 19, 23, 25): NGÀY GHI SỔ, không đổi theo Tính theo ──
        var mark = await ReadMarkAsync(ct);
        var fees = await ReadTransactionsAsync(x => x.Nature == GuestReportRules.NatureRevenue && x.BindingCode == GuestReportRules.CancelFee, from, to, systemDate, mark, ct);
        var feeStayIds = fees.Where(x => x.UseReservationRoomId is not null).Select(x => x.UseReservationRoomId!.Value).Distinct().ToList();
        var feeStays = new Dictionary<int, GuestReportStayRow>();
        foreach (var batch in Batches(feeStayIds))
            foreach (var s in await _reservationRooms.SearchAsync(predicate: x => batch.Contains(x.Id), orderBy: null, select: StaySelect, cancellationToken: ct))
                feeStays[s.Id] = s;
        if (selected.Count > 0)   // ô Loại phòng có chọn ⇒ chỉ phí của phòng-đơn thuộc loại đã chọn, ở CẢ hai cách xem (R-15-15-19)
            fees = fees.Where(x => x.UseReservationRoomId is { } id && feeStays.TryGetValue(id, out var s) && selected.Contains(s.RoomTypeId)).ToList();
        var feeNotConfigured = fees.Count == 0 && !await _bindings.AnyAsync(x => x.BindingCode == GuestReportRules.CancelFee, ct);

        // ── Gán dòng ──
        var rows = new Dictionary<int, GuestReportCancelRowDTO>();
        GuestReportCancelRowDTO RowOf(int key) => rows.TryGetValue(key, out var r) ? r : rows[key] = new GuestReportCancelRowDTO { Id = key == 0 ? null : key };
        if (query.ViewMode == 1)
        {
            var missing = stays.Select(x => x.ReservationId).Concat(fees.Select(x => x.ReservationId)).Where(id => !groupOf.ContainsKey(id)).Distinct().ToList();
            foreach (var r in (await ReservationsAsync(missing, false, ct)).Values)
                groupOf[r.Id] = r.PartnerGroupId;
        }

        var groupIds = groupOf.Values.Distinct().ToList();
        var groupNames = query.ViewMode == 1 && groupIds.Count > 0 ? (await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name) : [];
        int KeyOfOrder(int reservationId) => groupOf.TryGetValue(reservationId, out var g) && groupNames.ContainsKey(g) ? g : 0;   // nhóm không thuộc khách sạn / trống ⇒ «Chưa xếp nhóm»
        foreach (var stay in stays)
        {
            ct.ThrowIfCancellationRequested();
            GuestReportMath.CountStay(RowOf(query.ViewMode == 0 ? stay.RoomTypeId : KeyOfOrder(stay.ReservationId)), stay.Status);
        }

        foreach (var fee in fees)
        {
            ct.ThrowIfCancellationRequested();
            var key = query.ViewMode == 0
                ? fee.UseReservationRoomId is { } id && feeStays.TryGetValue(id, out var s) ? s.RoomTypeId : 0
                : KeyOfOrder(fee.ReservationId);
            var row = RowOf(key);
            row.CancelFee = (row.CancelFee ?? 0m) + fee.Total;
        }

        foreach (var row in rows.Values)
        {
            row.Label = row.Id is { } id ? (query.ViewMode == 0 ? typeNames.GetValueOrDefault(id) : groupNames.GetValueOrDefault(id)) ?? id.ToString(System.Globalization.CultureInfo.InvariantCulture) : GuestReportRules.LabelUngrouped;
            row.CancelFee = feeNotConfigured ? null : row.CancelFee ?? 0m;
            GuestReportMath.CancelRates(row);
        }

        var list = rows.Values.Where(x => x.Booked > 0 || (x.CancelFee ?? 0m) != 0m)   // dòng Đã đặt 0 và Phí huỷ 0 không hiện (R-15-15-21)
            .OrderBy(x => x.Id is null).ThenByDescending(x => x.Booked).ThenBy(x => x.Label, StringComparer.InvariantCultureIgnoreCase).ToList();
        var total = GuestReportMath.CancelTotal(list, feeNotConfigured);
        var countedStays = stays.Count(x => (byte)x.Status <= (byte)EReservationRoomStatus.Checkout);
        if (total.Booked != countedStays || (!feeNotConfigured && total.CancelFee != fees.Sum(x => x.Total)))
            throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "SumRows=Total");   // R-15-15-24

        var filter = $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Xem theo {query.ViewMode}; Tính theo {query.BasisMode}; Loại phòng {Ids(selected)}";
        var shown = $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Xem theo: {(query.ViewMode == 1 ? "Theo nhóm nguồn khách" : "Theo loại phòng")}; " +
                    $"Tính theo: {(query.BasisMode == 1 ? "Ngày đặt" : "Ngày nhận")}; Loại phòng: {ReportFilterText.Names(selected, typeNames)}";
        var header = await HeaderAsync(EGuestReportKind.CancelNoShow, filter, systemDate, dataAt, mark, ct, shown);
        header.Notes.Add(query.BasisMode == 0 ? "Tính theo: Ngày nhận" : "Tính theo: Ngày đặt");
        if (feeNotConfigured)
            header.Notes.Add(GuestReportRules.MsgCancelFeeNotConfigured);
        var hasD = from <= systemDate && systemDate <= to;
        if (hasD)
            header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
        return new GuestReportCancelPageDTO
        {
            Header = header, Rows = Slice(list, pageIndex, pageSize), Total = total, TotalRows = list.Count, PageIndex = pageIndex, PageSize = pageSize, HasSystemDay = hasD,
            BasisMode = query.BasisMode, CancelFeeNotConfigured = feeNotConfigured,
        };
    }
}
