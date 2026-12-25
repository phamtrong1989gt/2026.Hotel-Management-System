using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC CHUNG của <see cref="GuestReportService"/>: ReadMark + đọc lặp ngày D (R-15-15-25, R-15-17-31), phòng-đơn (VW-03), dòng khách (VW-21), giao dịch (VW-05) — mọi lần đọc qua repository CÓ PHẠM VI,
/// CHIẾU CỘT (<c>SearchAsync&lt;TResult&gt;</c>), lọc trạng thái / Nature / trang trong PREDICATE CSDL, ĐẾM trước khi đọc và dừng ở trần cứng (A-131 mục 2; bài học review #47).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Trần cứng phòng-đơn (= <see cref="GuestReportRules.MaxScanStays"/>; test hạ được qua InternalsVisibleTo).</summary>
    internal int ScanLimitStays { get; set; } = GuestReportRules.MaxScanStays;

    /// <summary>Trần cứng dòng khách (= <see cref="GuestReportRules.MaxScanGuests"/>).</summary>
    internal int ScanLimitGuests { get; set; } = GuestReportRules.MaxScanGuests;

    /// <summary>Trần cứng giao dịch (= <see cref="GuestReportRules.MaxScanTransactions"/>).</summary>
    internal int ScanLimitTransactions { get; set; } = GuestReportRules.MaxScanTransactions;

    /// <summary>Chiếu cột đơn KHÔNG có dữ liệu cá nhân (mã đặt phòng, trạng thái, đối tác, nhóm).</summary>
    private static readonly Expression<Func<Reservation, Reservation>> OrderSelect = x => new Reservation
    {
        Id = x.Id, BookingReference = x.BookingReference, Status = x.Status, PartnerId = x.PartnerId, PartnerGroupId = x.PartnerGroupId,
    };

    /// <summary>Chiếu cột đơn + họ tên người đặt (cột Khách của F-15-17 / 18 / 19).</summary>
    private static readonly Expression<Func<Reservation, Reservation>> OrderWithOrdererSelect = x => new Reservation
    {
        Id = x.Id, BookingReference = x.BookingReference, Status = x.Status, PartnerId = x.PartnerId, PartnerGroupId = x.PartnerGroupId, OrdererFullName = x.OrdererFullName,
    };

    /// <summary>Chiếu cột phòng-đơn.</summary>
    private static readonly Expression<Func<ReservationRoom, GuestReportStayRow>> StaySelect = x => new GuestReportStayRow
    {
        Id = x.Id, ReservationId = x.ReservationId, RoomTypeId = x.RoomTypeId, RoomId = x.RoomId, Status = x.Status, RentalType = x.RentalType, CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime,
    };

    /// <summary>Chiếu cột dòng khách (KHÔNG đọc NoIdDocument / dữ liệu cá nhân).</summary>
    private static readonly Expression<Func<ReservationRoomCustomer, GuestReportGuestLine>> GuestSelect = x => new GuestReportGuestLine
    {
        ReservationRoomId = x.ReservationRoomId, CustomerId = x.CustomerId, CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime,
    };

    /// <summary>Chiếu cột giao dịch cho các bảng nhóm.</summary>
    private static readonly Expression<Func<Transaction, GuestReportTxRow>> TxSelect = x => new GuestReportTxRow
    {
        Id = x.Id, ReservationId = x.ReservationId, UseReservationRoomId = x.UseReservationRoomId, FolioReservationRoomId = x.FolioReservationRoomId, ServiceId = x.ServiceId, BindingCode = x.BindingCode,
        IsDiscountTrans = x.IsDiscountTrans, Nature = x.Nature, PaymentKind = x.PaymentKind, IsCash = x.IsCash, HasRealCash = x.HasRealCash, Page = x.Page, ShiftId = x.ShiftId, ReferentType = x.ReferentType, DateSystem = x.DateSystem, Total = x.Total,
    };

    /// <summary>Hàm làm gì: ReadMark = <c>Id</c> lớn nhất của <c>Transaction</c> khách sạn lúc đọc (khuôn #46); chưa có giao dịch ⇒ 0. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mốc đọc.</returns>
    private async Task<int> ReadMarkAsync(CancellationToken ct)
    {
        var top = await _transactions.SearchTopAsync(1, predicate: null, orderBy: q => q.OrderByDescending(x => x.Id), select: x => new Transaction { Id = x.Id }, cancellationToken: ct);
        return top.Count == 0 ? 0 : top[0].Id;
    }

    /// <summary>Hàm làm gì: kiểm ReadMark client gửi lại khi lật trang (0 ≤ mốc ≤ mốc hiện tại — 0 = khách sạn chưa có giao dịch lúc Xem; mốc lạ ⇒ PARAM_INVALID). Trống ⇒ mốc hiện tại. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="readMark">Mốc client gửi.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mốc dùng để lọc.</returns>
    private async Task<int> ResolveReadMarkAsync(int? readMark, CancellationToken ct)
    {
        var current = await ReadMarkAsync(ct);
        if (readMark is null)
            return current;
        if (readMark < 0 || readMark > current)
            throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, "ReadMark");
        return readMark.Value;
    }

    /// <summary>Hàm làm gì: lỗi «kỳ quá dài» khi số dòng phải đọc vượt trần cứng (A-131 mục 2) — dừng cả lần chạy, không trả nửa vời. Tác dụng phụ: không.</summary>
    /// <returns>Ngoại lệ nghiệp vụ.</returns>
    private static GuestReportException TooHeavy() => new(GuestReportRules.CodeRangeTooHeavy, GuestReportRules.MsgRangeTooHeavy, "ToDate");

    /// <summary>Hàm làm gì: chia danh sách mã thành lô ≤ 100 (VW-04 / VW-09 / VW-22 không nhận lô rỗng hay quá 100 — R-15-14-25). Tác dụng phụ: không.</summary>
    /// <param name="ids">Mã.</param>
    /// <returns>Các lô.</returns>
    private static IEnumerable<List<int>> Batches(IEnumerable<int> ids) => ids.Distinct().Chunk(GuestReportRules.Batch).Select(x => x.ToList());

    /// <summary>Hàm làm gì: phòng-đơn khớp điều kiện — ĐẾM trước (vượt trần ⇒ RANGE_TOO_HEAVY), rồi đọc phép chiếu cột. Tác dụng phụ: hai lần đọc.</summary>
    /// <param name="predicate">Điều kiện (lọc ở CSDL).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn.</returns>
    private async Task<List<GuestReportStayRow>> ReadStaysAsync(Expression<Func<ReservationRoom, bool>> predicate, CancellationToken ct)
    {
        if (await _reservationRooms.CountAsync(predicate, ct) > ScanLimitStays)
            throw TooHeavy();
        return await _reservationRooms.SearchAsync(predicate: predicate, orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
    }

    /// <summary>
    /// Hàm làm gì: phòng-đơn của các ĐƠN cho trước (lô ≤ 100 mã đơn mỗi lần đọc — R-15-15-22, R-15-19-31), lọc thêm <paramref name="extra"/> ở CSDL; tổng số dòng vượt trần ⇒ RANGE_TOO_HEAVY. Tác dụng phụ: một lần đọc mỗi lô.
    /// </summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="extra">Điều kiện thêm (null = không).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn.</returns>
    private async Task<List<GuestReportStayRow>> ReadStaysOfAsync(IEnumerable<int> reservationIds, Expression<Func<ReservationRoom, bool>>? extra, CancellationToken ct)
    {
        var result = new List<GuestReportStayRow>();
        foreach (var batch in Batches(reservationIds))
        {
            ct.ThrowIfCancellationRequested();
            Expression<Func<ReservationRoom, bool>> byOrder = x => batch.Contains(x.ReservationId);
            var predicate = extra is null ? byOrder : SearchBuilder.Combine(byOrder, extra);
            if (result.Count + await _reservationRooms.CountAsync(predicate, ct) > ScanLimitStays)   // ĐẾM trước khi đọc (review #48 minor 5)
                throw TooHeavy();
            result.AddRange(await _reservationRooms.SearchAsync(predicate: predicate, orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct));
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: dòng khách (VW-21) của các phòng-đơn cho trước, lọc thêm <paramref name="extra"/> ở CSDL; đọc theo lô 1.000 phòng-đơn, đếm cộng dồn, vượt <see cref="ScanLimitGuests"/> ⇒ RANGE_TOO_HEAVY.
    /// Tác dụng phụ: một lần đọc mỗi lô.
    /// </summary>
    /// <param name="stayIds">Mã phòng-đơn.</param>
    /// <param name="extra">Điều kiện thêm (null = không).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng khách.</returns>
    private async Task<List<GuestReportGuestLine>> ReadGuestLinesAsync(IEnumerable<int> stayIds, Expression<Func<ReservationRoomCustomer, bool>>? extra, CancellationToken ct)
    {
        var result = new List<GuestReportGuestLine>();
        foreach (var chunk in stayIds.Distinct().Chunk(1_000))
        {
            ct.ThrowIfCancellationRequested();
            var batch = chunk.ToList();
            Expression<Func<ReservationRoomCustomer, bool>> byStay = x => batch.Contains(x.ReservationRoomId);
            var predicate = extra is null ? byStay : SearchBuilder.Combine(byStay, extra);
            if (result.Count + await _roomCustomers.CountAsync(predicate, ct) > ScanLimitGuests)
                throw TooHeavy();
            result.AddRange(await _roomCustomers.SearchAsync(predicate: predicate, orderBy: q => q.OrderBy(x => x.CheckInTime).ThenBy(x => x.Id), select: GuestSelect, cancellationToken: ct));
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: giao dịch có <c>DateSystem</c> trong [<paramref name="from"/>, <paramref name="to"/>] và khớp <paramref name="filter"/> (lọc ở CSDL): phần ngày &lt; D lọc <c>Id ≤ mốc</c>, phần ngày D (khi kỳ chứa D)
    /// đọc LẶP tới khi hai lượt liền nhau cùng chữ ký, tối đa 5 lượt (R-15-15-25, R-15-18-34; OQ-M15-056). Đếm TRƯỚC khi đọc, vượt trần ⇒ RANGE_TOO_HEAVY. Tác dụng phụ: 2–7 lần đọc; D không ổn định ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="filter">Điều kiện giao dịch (Nature, mã gán, dịch vụ…).</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="mark">Mốc đọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Giao dịch (phép chiếu).</returns>
    private Task<List<GuestReportTxRow>> ReadTransactionsAsync(Expression<Func<Transaction, bool>> filter, DateTime from, DateTime to, DateTime systemDate, int mark, CancellationToken ct)
        => ReadLedgerAsync(filter, from, to, systemDate, mark, TxSelect, x => x.Id, x => x.Total, ScanLimitTransactions, TooHeavy, ct);

    /// <summary>
    /// Hàm làm gì: đọc giao dịch theo khoảng <c>DateSystem</c> với ReadMark + đọc lặp ngày D (khung chung của các bảng nhóm, Xuất và In — R-15-17-31, R-15-18-34). ĐẾM trước mỗi phần; tổng vượt <paramref name="cap"/>
    /// ⇒ ném <paramref name="overflow"/> (RANGE_TOO_HEAVY hoặc EXPORT_LIMIT / PRINT_LIMIT). Chữ ký lượt đọc ngày D = số dòng + Σ Total + Id lớn nhất. Tác dụng phụ: 2–7 lần đọc; D không ổn định ⇒ REPORT_FAILED.
    /// </summary>
    /// <typeparam name="TRow">Kiểu phép chiếu.</typeparam>
    /// <param name="filter">Điều kiện giao dịch.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="mark">Mốc đọc.</param>
    /// <param name="select">Phép chiếu cột.</param>
    /// <param name="idOf">Mã của dòng.</param>
    /// <param name="totalOf">Tổng cộng của dòng.</param>
    /// <param name="cap">Trần số dòng.</param>
    /// <param name="overflow">Lỗi khi vượt trần.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng (phần ngày đã qua rồi ngày D).</returns>
    private async Task<List<TRow>> ReadLedgerAsync<TRow>(Expression<Func<Transaction, bool>> filter, DateTime from, DateTime to, DateTime systemDate, int mark,
        Expression<Func<Transaction, TRow>> select, Func<TRow, int> idOf, Func<TRow, decimal> totalOf, int cap, Func<GuestReportException> overflow, CancellationToken ct)
    {
        var rows = new List<TRow>();
        var pastEnd = to < systemDate ? to : systemDate.AddDays(-1);
        if (from <= pastEnd)
        {
            var start = from;
            var endExclusive = pastEnd.AddDays(1);
            var past = SearchBuilder.Combine(filter, x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark);
            if (await _transactions.CountAsync(past, ct) > cap)
                throw overflow();
            rows.AddRange(await _transactions.SearchAsync(predicate: past, orderBy: q => q.OrderBy(x => x.Id), select: select, cancellationToken: ct));
        }

        if (from <= systemDate && systemDate <= to)
        {
            var day = systemDate.Date;
            var next = day.AddDays(1);
            var today = SearchBuilder.Combine(filter, x => x.DateSystem >= day && x.DateSystem < next);
            if (rows.Count + await _transactions.CountAsync(today, ct) > cap)
                throw overflow();
            string? previous = null;
            List<TRow>? stable = null;
            for (var round = 0; round < GuestReportRules.MaxStableReads && stable is null; round++)
            {
                ct.ThrowIfCancellationRequested();
                var read = await _transactions.SearchAsync(predicate: today, orderBy: q => q.OrderBy(x => x.Id), select: select, cancellationToken: ct);
                var signature = GuestReportMath.Signature([read.Count, read.Sum(totalOf), read.Count == 0 ? 0 : read.Max(idOf)]);
                if (signature == previous)
                    stable = read;
                previous = signature;
            }

            rows.AddRange(stable ?? throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "StableReadDayD"));
        }

        return rows;
    }

    /// <summary>Hàm làm gì: điều kiện «phần ngày đã qua ≤ mốc, phần ngày D không mốc» trong [from, to] — dùng cho trang đọc ở CSDL khi lật trang (R-15-17-31). Tác dụng phụ: không.</summary>
    /// <param name="filter">Điều kiện giao dịch.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="mark">Mốc đọc.</param>
    /// <returns>Điều kiện.</returns>
    private static Expression<Func<Transaction, bool>> InRangeWithMark(Expression<Func<Transaction, bool>> filter, DateTime from, DateTime to, DateTime systemDate, int mark)
    {
        var start = from;
        var endExclusive = to.AddDays(1);
        var day = systemDate.Date;
        return SearchBuilder.Combine(filter, x => x.DateSystem >= start && x.DateSystem < endExclusive && (x.DateSystem >= day || x.Id <= mark));
    }

    /// <summary>
    /// Hàm làm gì: mọi mã loại phòng trong yêu cầu phải thuộc khách sạn đang chọn — đọc THEO ĐIỀU KIỆN (lọc, không 403) rồi so số; thiếu ⇒ «Không tìm thấy dữ liệu.» cho CẢ yêu cầu (R-15-15-4, R-15-16-4).
    /// Trả về: loại phòng của khách sạn (mọi loại khi rỗng). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="ids">Mã trong yêu cầu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Loại phòng.</returns>
    private async Task<List<RoomType>> RoomTypesAsync(IReadOnlyCollection<int>? ids, CancellationToken ct)
    {
        var wanted = (ids ?? []).Distinct().ToList();
        var types = wanted.Count == 0 ? await _roomTypes.GetAllAsync(ct) : await _roomTypes.GetAllAsync(x => wanted.Contains(x.Id), ct);
        if (wanted.Count > 0 && types.Count != wanted.Count)
            throw new GuestReportException(GuestReportRules.CodeNotFound, GuestReportRules.MsgNotFound, "RoomTypeIds");
        return types;
    }

    /// <summary>
    /// Hàm làm gì: tra ô Mã đơn hoặc số phòng (R-15-17-9, R-15-18-12): mã đơn khớp ĐÚNG <c>BookingReference</c> (CSDL, collation CI) + phòng khớp ĐÚNG <c>Room.Code</c> (gấp hoa thường + dấu, danh mục phòng nhỏ).
    /// Không khớp gì ⇒ hai danh sách rỗng (kết quả rỗng, không lỗi). Tham số: chuỗi đã chuẩn hoá. Trả về: (mã đơn, mã phòng). Tác dụng phụ: hai lần đọc.
    /// </summary>
    /// <param name="keyword">Chuỗi tìm.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã đơn và mã phòng khớp.</returns>
    private async Task<(List<int> ReservationIds, List<int> RoomIds)> MatchKeywordAsync(string keyword, CancellationToken ct)
    {
        var orders = await _reservations.SearchAsync(predicate: x => x.BookingReference == keyword, orderBy: null, select: x => x.Id, cancellationToken: ct);
        var folded = GuestReportMath.Fold(keyword);
        var rooms = (await _rooms.SearchAsync(predicate: null, orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: ct))
            .Where(x => GuestReportMath.Fold(x.Code) == folded).Select(x => x.Id).ToList();
        return (orders, rooms);
    }

    /// <summary>
    /// Hàm làm gì: tên khách đại diện của phòng-đơn (VW-03 <c>RepresentativeGuestName</c>): khách CHƯA gỡ có giờ vào sớm nhất (rồi Id) — họ tên qua VW-09 (người đọc Mod15, CHỈ cột FullName), lô ≤ 100.
    /// Tác dụng phụ: đọc dòng khách + VW-09 theo lô; VW-09 từ chối ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="stayIds">Mã phòng-đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã phòng-đơn ⇒ họ tên.</returns>
    private async Task<Dictionary<int, string>> RepresentativeNamesAsync(IEnumerable<int> stayIds, CancellationToken ct)
    {
        var ids = stayIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var lines = await ReadGuestLinesAsync(ids, x => x.CheckOutTime == null, ct);
        var first = lines.GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.CheckInTime).First().CustomerId);
        var names = await CustomerColumnsAsync(first.Values, ["FullName"], ct);
        return first.Where(x => names.ContainsKey(x.Value)).ToDictionary(x => x.Key, x => names[x.Value].GetValueOrDefault("FullName")?.ToString() ?? string.Empty);
    }

    /// <summary>
    /// Hàm làm gì: đọc cột của hồ sơ khách qua VW-09 (<see cref="ICustomerDirectory.GetByIdsAsync"/>, người đọc Mod15, ĐÚNG các cột xin — DEV CHỐT 4), lô 1…100 mã, luôn mang HotelId của ngữ cảnh (R-15-14-4, 26).
    /// Thông điệp riêng của khung nhìn KHÔNG chuyển cho người dùng ⇒ REPORT_FAILED. Tác dụng phụ: một lần đọc mỗi lô.
    /// </summary>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="columns">Cột xin.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã khách ⇒ cột.</returns>
    private async Task<Dictionary<int, Dictionary<string, object?>>> CustomerColumnsAsync(IEnumerable<int> customerIds, List<string> columns, CancellationToken ct)
    {
        var result = new Dictionary<int, Dictionary<string, object?>>();
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        foreach (var batch in Batches(customerIds))
        {
            ct.ThrowIfCancellationRequested();
            var response = await _customers.GetByIdsAsync(new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod15, Columns = columns }, batch, ct);
            if (!response.Status || response.Data is null)
                throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "VW-09");
            foreach (var row in response.Data)
                result[row.Id] = row.Columns;
        }

        return result;
    }

    /// <summary>Hàm làm gì: mã phòng theo Id (VW-07; kể cả phòng Ngừng sử dụng). Tác dụng phụ: một lần đọc (không đọc khi rỗng).</summary>
    /// <param name="roomIds">Mã phòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id ⇒ mã phòng.</returns>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _rooms.SearchAsync(predicate: x => ids.Contains(x.Id), orderBy: null, select: x => new Room { Id = x.Id, Code = x.Code }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Code);
    }

    /// <summary>Hàm làm gì: đơn theo lô ≤ 100 mã (VW-04: mã đặt phòng, trạng thái, đối tác, nhóm, người đặt). Tác dụng phụ: một lần đọc mỗi lô.</summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id ⇒ đơn (phép chiếu).</returns>
    private async Task<Dictionary<int, Reservation>> ReservationsAsync(IEnumerable<int> reservationIds, CancellationToken ct) => await ReservationsAsync(reservationIds, true, ct);

    /// <summary>
    /// Hàm làm gì: đơn theo lô ≤ 100 mã; <paramref name="withOrderer"/> = false ⇒ phép chiếu KHÔNG có họ tên người đặt (F-15-15 nhóm của đơn, F-15-19 lọc tập đơn — không cần dữ liệu cá nhân, review #48 minor 9).
    /// Tác dụng phụ: một lần đọc mỗi lô.
    /// </summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="withOrderer">Có đọc họ tên người đặt không.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id ⇒ đơn (phép chiếu).</returns>
    private async Task<Dictionary<int, Reservation>> ReservationsAsync(IEnumerable<int> reservationIds, bool withOrderer, CancellationToken ct)
    {
        var result = new Dictionary<int, Reservation>();
        foreach (var batch in Batches(reservationIds))
        {
            ct.ThrowIfCancellationRequested();
            foreach (var r in await _reservations.SearchAsync(predicate: x => batch.Contains(x.Id), orderBy: null, select: withOrderer ? OrderWithOrdererSelect : OrderSelect, cancellationToken: ct))
                result[r.Id] = r;
        }

        return result;
    }

    /// <summary>Hàm làm gì: chuỗi bộ lọc chung cho đầu báo cáo / nhật ký: khoảng ngày (KHÔNG dữ liệu cá nhân — R-15-14-35). Tác dụng phụ: không.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <returns>Chuỗi.</returns>
    private static string RangeText(GuestReportRangeQuery query, DateTime from, DateTime to) => $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Xem theo {query.ViewMode}";

    /// <summary>Hàm làm gì: chuỗi danh sách mã cho bộ lọc («-» khi rỗng). Tác dụng phụ: không.</summary>
    /// <param name="ids">Mã.</param>
    /// <returns>Chuỗi.</returns>
    private static string Ids(IEnumerable<int>? ids) => ids?.Any() == true ? string.Join(",", ids.Order()) : "-";
}
