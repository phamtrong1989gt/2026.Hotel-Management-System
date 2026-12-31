using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>VW-06 theo ĐƠN (F-08-09 R-08-09-4…8, 16, 17, 20): <c>Balance</c> của đơn và từng Folio, đơn đã hoàn tất theo DC-16 chưa, và công nợ đối tác treo. Số dư luôn tính ra, KHÔNG có cột lưu.</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="Balance">Tổng <c>Total</c> mọi Folio của đơn (kể cả trang 100, sổ quỹ chung); có <c>AsOfDate</c> thì chỉ giao dịch có <c>DateSystem</c> không sau ngày đó.</param>
/// <param name="Folios">Số dư từng Folio có giao dịch hoặc có phòng-đơn (sổ quỹ chung luôn có).</param>
/// <param name="IsCompleted">Đơn hoàn tất theo DC-16 (mọi phòng-đơn nhóm Cuối và mọi bill bằng 0).</param>
/// <param name="ReceivableOutstanding">Tổng <c>Total</c> CÓ DẤU của Receivable hiệu lực (khác 0 nghĩa là còn công nợ đối tác treo).</param>
/// <param name="EverHadReceivable">Đơn từng có bất kỳ giao dịch Receivable nào, kể cả đã đảo dấu hoặc huỷ.</param>
public sealed record FolioOrderBalance(int ReservationId, decimal Balance, IReadOnlyList<FolioFolioBalance> Folios, bool IsCompleted, decimal ReceivableOutstanding, bool EverHadReceivable)
{
    /// <summary>
    /// (THÊM 2026-12-05 — Reservation decisions #113, cột «Tiền DV» / «Tiền thanh toán» của lưới Phòng &amp; giá) Khối tiền của TỪNG phòng-đơn, tính từ CÙNG lần đọc giao dịch của <see cref="Balance"/>
    /// (không thêm truy vấn). ĐỔI #145 · #147: gom theo <c>UseReservationRoomId</c> (phòng đính vào dịch vụ và khoản thu), KHÔNG theo Folio chịu ghi; giao dịch không đính phòng của đơn không thuộc phòng nào.
    /// CÙNG quy ước <see cref="FolioListMoney"/> của danh sách đơn (decisions #94.6 — không trang 100, giữ dấu sổ). Phòng-đơn chưa có giao dịch KHÔNG có khoá (người đọc coi là 0). KHÔNG áp <c>AsOfDate</c>.
    /// «Phí − thu» của một phòng KHÔNG nhất thiết bằng số dư Folio của phòng đó.
    /// </summary>
    public IReadOnlyDictionary<int, FolioListMoney> RoomMoney { get; init; } = new Dictionary<int, FolioListMoney>();

    /// <summary>Folio chứa phần lớn nhất của chênh lệch tiền đính phòng (khoá: phòng-đơn như <see cref="RoomMoney"/>; giá trị trống = sổ quỹ chung): nơi mở ra khi phòng lệch tiền (<see cref="FolioListMoney.Due"/> khác 0).</summary>
    public IReadOnlyDictionary<int, int?> RoomMoneyFolios { get; init; } = new Dictionary<int, int?>();

    /// <summary>Số dư từng bill (Folio, trang) của đơn, từ CÙNG lần đọc của <see cref="Balance"/>: đúng số GATE-03 xét khi trả phòng (R-08-09-34: không bù trừ giữa các bill, không tính trang 100). KHÔNG áp <c>AsOfDate</c>.</summary>
    public IReadOnlyList<FolioBillTotal> Bills { get; init; } = [];
}
