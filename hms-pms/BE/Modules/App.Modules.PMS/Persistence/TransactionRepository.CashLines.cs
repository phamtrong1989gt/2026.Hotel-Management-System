using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Đọc các dòng thu / hoàn tiền mặt của MỘT ca cho hộp «Chi tiết tiền mặt trong ca» (MOD-10; decisions #52): lọc theo cột, sắp, phân trang và cộng tiền đều Ở CSDL.</summary>
public partial class TransactionRepository
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Cùng điều kiện với tổng thu / hoàn của ca (<c>IsCash</c> + <c>HasRealCash</c>, bỏ cặp chết của lệnh chia; thu = <c>Total</c> âm, hoàn = <c>Total</c> dương). Xuất phát từ <c>ScopedQueryAsync</c>;
    /// đơn và phòng nối theo CẢ mã lẫn <c>HotelId</c> của giao dịch. Chữ lọc dùng <see cref="AccentInsensitiveFilter"/> của lõi (không phân biệt hoa thường và dấu trên SQL Server). [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<ShiftCashLinesPageDTO> SearchCashLinesAsync(int shiftId, bool receipts, ShiftCashLineFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var lines = (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.ReferentType != FolioRules.ReferentSplit && x.IsCash && x.HasRealCash && (receipts ? x.Total < 0 : x.Total > 0));

        var page = new ShiftCashLinesPageDTO
        {
            AllCount = await lines.CountAsync(ct),
            AllAmount = Math.Abs(await lines.SumAsync(x => x.Total, ct)),
        };

        // Ô «Số tiền» gõ số dương như trên màn ⇒ so với Total có dấu của loại đang xem.
        if (filter.Amount is { } amount)
        {
            var signed = receipts ? -amount : amount;
            lines = lines.Where(x => x.Total == signed);
        }

        var reservations = _context.Set<Reservation>().AsNoTracking();   // hotel-scope-ok: bộ lọc H1 của Reservation + nối theo HotelId của giao dịch đã lọc; chỉ đọc
        var rooms = _context.Set<Room>().AsNoTracking();   // hotel-scope-ok: bộ lọc H1 của Room + nối theo HotelId của giao dịch đã lọc; chỉ đọc
        var matched = MatchCashLines(CashLineRows(lines, reservations, rooms, receipts), filter);

        page.Total = filter.IsFiltered ? await matched.CountAsync(ct) : page.AllCount;
        page.Amount = filter.IsFiltered ? await matched.SumAsync(x => x.Amount, ct) : page.AllAmount;

        var ordered = filter.SortBy switch
        {
            ShiftCashLineFilter.SortWho => filter.Sort(matched, x => x.ReservationRef, x => x.Id),
            ShiftCashLineFilter.SortAmount => filter.Sort(matched, x => x.Amount, x => x.Id),
            _ => filter.Sort(matched, x => x.CreatedDate, x => x.Id),
        };
        page.Items = await ordered.Skip(filter.Skip).Take(filter.PageSize).ToListAsync(ct);
        return page;
    }

    /// <summary>
    /// Hàm làm gì: dựng truy vấn dòng tiền mặt từ giao dịch đã lọc: kèm mã đơn, tên người đặt (nối <c>Reservation</c>) và số phòng (nối <c>Room</c> theo <c>Transaction.RoomId</c>) — nối theo CẢ mã lẫn <c>HotelId</c>; số tiền đổi về số dương.
    /// Trả về: truy vấn chưa chạy. Tác dụng phụ: không. Tách tĩnh để bài thử đọc được câu SQL của SQL Server.
    /// </summary>
    /// <param name="lines">Giao dịch thu HOẶC hoàn của ca (đã lọc khách sạn).</param>
    /// <param name="reservations">Đơn đặt phòng.</param>
    /// <param name="rooms">Phòng.</param>
    /// <param name="receipts">true = thu (Total âm) — đổi dấu để được số dương.</param>
    /// <returns>Truy vấn dòng chi tiết.</returns>
    public static IQueryable<ShiftCashLineDTO> CashLineRows(IQueryable<Transaction> lines, IQueryable<Reservation> reservations, IQueryable<Room> rooms, bool receipts)
        => from t in lines
           join r in reservations on new { Id = t.ReservationId, t.HotelId } equals new { r.Id, r.HotelId } into foundReservations
           from r in foundReservations.DefaultIfEmpty()
           join m in rooms on new { Id = t.RoomId, t.HotelId } equals new { Id = (int?)m.Id, m.HotelId } into foundRooms
           from m in foundRooms.DefaultIfEmpty()
           select new ShiftCashLineDTO
           {
               Id = t.Id, CreatedDate = t.CreatedDate, DateSystem = t.DateSystem, Content = t.ServiceName, Note = t.PaymentRef, ReservationId = t.ReservationId,
               Amount = receipts ? -t.Total : t.Total,
               ReservationRef = r != null ? r.BookingReference : null, GuestName = r != null ? r.OrdererFullName : null, RoomCode = m != null ? m.Code : null,
           };

    /// <summary>
    /// Hàm làm gì: áp ba ô lọc CHỮ (các ô là «và»): «người / đơn» khớp mã đơn HOẶC tên người đặt HOẶC số phòng, «nội dung» khớp phương thức, «mã tham chiếu» khớp <c>PaymentRef</c>. So «chứa», không phân biệt hoa thường và dấu
    /// bằng <see cref="AccentInsensitiveFilter"/> của lõi (chỉ đúng nghĩa trên SQL Server). Trả về: truy vấn chưa chạy. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Truy vấn dòng chi tiết.</param>
    /// <param name="filter">Ô lọc.</param>
    /// <returns>Truy vấn đã lọc chữ.</returns>
    public static IQueryable<ShiftCashLineDTO> MatchCashLines(IQueryable<ShiftCashLineDTO> rows, ShiftCashLineFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (AccentInsensitiveFilter.Contains<ShiftCashLineDTO>(filter.Who, x => x.ReservationRef, x => x.GuestName, x => x.RoomCode) is { } who)
            rows = rows.Where(who);
        if (AccentInsensitiveFilter.Contains<ShiftCashLineDTO>(filter.Content, x => x.Content) is { } content)
            rows = rows.Where(content);
        if (AccentInsensitiveFilter.Contains<ShiftCashLineDTO>(filter.Ref, x => x.Note) is { } reference)
            rows = rows.Where(reference);
        return rows;
    }
}
