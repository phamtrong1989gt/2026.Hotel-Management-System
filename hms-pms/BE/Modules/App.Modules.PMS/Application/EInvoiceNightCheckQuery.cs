using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Điều kiện truy vấn CHUNG của ba phần NA-30 (F-09-06 R-09-06-47…49) — dùng cho kiểm <see cref="EInvoiceNightAuditCheck"/> (GATE-05) VÀ bộ lọc «Kiểm Đóng ngày» của danh sách tra cứu (R-09-06-10, 11),
/// để số hoá đơn khớp bằng tổng số vướng. CHỈ ĐỌC, dạng tập theo khách sạn (repository có phạm vi — H1); không gọi nhà cung cấp, không khoá, không phát sự kiện (R-09-06-52).
/// </summary>
public sealed class EInvoiceNightCheckQuery
{
    /// <summary>Ngưỡng «ký chưa phát hành» (R-09-06-48): lớn hơn 24 giờ (đúng 24 giờ chưa tính).</summary>
    public static readonly TimeSpan SignedHold = TimeSpan.FromHours(24);

    /// <summary>Số Id tối đa mỗi lần lọc <c>Contains</c> (trần 2100 tham số của SQL Server).</summary>
    public const int Chunk = 1000;

    private readonly IEInvoiceRepository _invoices;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IFolioBalanceView _balances;

    /// <summary>Hàm làm gì: dựng bộ truy vấn. Tham số: hoá đơn, bill của hoá đơn, phòng-đơn (VW-03), số dư Folio (DC-16) — đều chỉ đọc, có phạm vi khách sạn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="invoiceBills">Bill của hoá đơn.</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="balances">VW-06 / DC-16 của MOD-08.</param>
    public EInvoiceNightCheckQuery(IEInvoiceRepository invoices, IEInvoiceReservationRepository invoiceBills, IReservationRoomRepository reservationRooms, IFolioBalanceView balances)
    {
        _invoices = invoices;
        _invoiceBills = invoiceBills;
        _reservationRooms = reservationRooms;
        _balances = balances;
    }

    /// <summary>Hàm làm gì: phần (a) — lệch nguồn trong khoảng ký nửa mở (R-09-06-47). Tham số: hai mốc; token. Trả về: các hoá đơn lệch. Tác dụng phụ: chỉ đọc (tổng tại CSDL).</summary>
    /// <param name="signedAfter">Mốc đầu (không tính) — <c>DayStartAt</c>.</param>
    /// <param name="signedUpTo">Mốc cuối (tính) — <c>DayEndAt</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các hoá đơn lệch nguồn.</returns>
    public Task<List<EInvoiceSourceMismatchRow>> SourceMismatchesAsync(DateTime signedAfter, DateTime signedUpTo, CancellationToken ct)
        => _invoices.GetSourceMismatchesAsync(signedAfter, signedUpTo, ct);

    /// <summary>Hàm làm gì: mốc cắt của phần (b) — hoá đơn Signed có <c>SignedAt</c> TRƯỚC mốc này là đã ký quá 24 giờ (R-09-06-48). Tham số: giờ chạy. Trả về: mốc. Tác dụng phụ: không.</summary>
    /// <param name="now">Thời điểm chạy (UTC+7).</param>
    /// <returns>Mốc cắt.</returns>
    public static DateTime SignedCutoff(DateTime now) => now - SignedHold;

    /// <summary>Hàm làm gì: phần (b) — mọi hoá đơn Signed của khách sạn ký quá 24 giờ (R-09-06-48). Tham số: giờ chạy; token. Trả về: hoá đơn (Signed tăng dần). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="now">Thời điểm chạy (UTC+7).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các hoá đơn ký chưa phát hành quá 24 giờ.</returns>
    public async Task<List<EInvoice>> SignedTooLongAsync(DateTime now, CancellationToken ct)
    {
        var cutoff = SignedCutoff(now);
        return await _invoices.SearchAsync(x => x.Status == EInvoiceStatus.Signed && x.SignedAt != null && x.SignedAt < cutoff,
            q => q.OrderBy(x => x.SignedAt).ThenBy(x => x.Id), cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: nạp hoá đơn theo Id (một lô ≤ <see cref="Chunk"/>). Tham số: Id; token. Trả về: hoá đơn của khách sạn. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ids">Id hoá đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hoá đơn.</returns>
    public Task<List<EInvoice>> InvoicesAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var list = ids.ToList();
        return _invoices.GetAllAsync(x => list.Contains(x.Id), ct);
    }

    /// <summary>
    /// Hàm làm gì: phần (c) — hoá đơn Draft có ít nhất một bill thuộc đơn HOÀN TẤT (DC-16) mà ngày hoàn tất (<c>StatusDateSystem</c> lớn nhất của các phòng-đơn, VW-03) bằng ngày <paramref name="day"/> (R-09-06-49).
    /// Chỉ đơn có ngày lớn nhất = D mới hỏi DC-16 nên nhắc đúng MỘT lần ở ngày hoàn tất. Tham số: ngày D; token. Trả về: Id hoá đơn nháp → ngày hoàn tất. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="day">Ngày D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hoá đơn nháp tồn của ngày D.</returns>
    public async Task<Dictionary<int, DateOnly>> DraftsOfCompletedOrdersAsync(DateOnly day, CancellationToken ct)
    {
        var draftIds = await _invoices.SearchAsync(x => x.Status == EInvoiceStatus.Draft, select: x => x.Id, cancellationToken: ct);
        if (draftIds.Count == 0)
            return [];
        var pairs = new List<(int InvoiceId, int ReservationId)>();
        foreach (var chunk in draftIds.Chunk(Chunk))
        {
            var ids = chunk.ToList();
            pairs.AddRange((await _invoiceBills.SearchAsync(x => ids.Contains(x.EInvoiceId), select: x => new { x.EInvoiceId, x.ReservationId }, cancellationToken: ct))
                .Select(x => (x.EInvoiceId, x.ReservationId)));
        }

        var reservationIds = pairs.Select(x => x.ReservationId).Distinct().ToList();
        var lastDates = new Dictionary<int, DateOnly?>();
        foreach (var chunk in reservationIds.Chunk(Chunk))
        {
            var ids = chunk.ToList();
            foreach (var group in (await _reservationRooms.SearchAsync(x => ids.Contains(x.ReservationId), select: x => new { x.ReservationId, x.StatusDateSystem }, cancellationToken: ct)).GroupBy(x => x.ReservationId))
                lastDates[group.Key] = group.Max(x => x.StatusDateSystem);
        }

        var completed = new HashSet<int>();
        foreach (var reservationId in lastDates.Where(x => x.Value == day).Select(x => x.Key).Order())
        {
            if (await _balances.IsOrderCompletedAsync(reservationId, ct))
                completed.Add(reservationId);
        }

        return pairs.Where(x => completed.Contains(x.ReservationId)).Select(x => x.InvoiceId).Distinct().ToDictionary(x => x, _ => day);
    }
}
