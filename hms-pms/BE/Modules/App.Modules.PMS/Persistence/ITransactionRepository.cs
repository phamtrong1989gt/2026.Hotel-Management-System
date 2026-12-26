using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Transaction"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-08; ở module Dịch vụ CHỈ ĐỌC để đếm <c>Transaction.ServiceId</c> (DC-12: xoá chặn, khoá <c>IsCash</c>, cảnh báo Ngừng sử dụng — R-02-10-26/35/37).
/// Không có dịch vụ / controller đi kèm ở đây; module Giao dịch dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface ITransactionRepository : IEntityBaseRepository<Transaction>, IRoutedRepository<ITransactionRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm giao dịch theo từng dịch vụ bằng MỘT câu GROUP BY (nền của đếm tham chiếu DC-12 của Dịch vụ — một dòng lẫn theo lô), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="serviceIds"/> — các Id dịch vụ cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ServiceId → số giao dịch» chỉ gồm dịch vụ CÓ giao dịch. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="serviceIds">Các Id dịch vụ cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số giao dịch theo từng Id dịch vụ có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm giao dịch theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12 của module Phòng — R-02-05-14), CHỈ trong phạm vi của repository (có phạm vi khách sạn khi entity theo khách sạn).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng (hàng <c>RoomId</c> NULL bị loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm giao dịch DOANH THU (<c>Nature</c> = 0) chưa ở trang 100 theo từng mức thuế suất bằng MỘT câu GROUP BY (khung «Mức thuế chưa ánh xạ» — R-09-05-16, module EInvoiceProvider #33), CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: từ điển «TaxRate → số giao dịch». Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số giao dịch theo mức thuế.</returns>
    Task<Dictionary<decimal, int>> CountRevenueByTaxRateAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tổng <c>Total</c> có dấu và số dòng THEO TỪNG BILL (Folio + trang) của MỘT đơn bằng MỘT câu đọc NĂM cột hẹp (Folio, Trang, Nature, PaymentKind, Tổng) rồi cộng theo bill ở bộ nhớ bằng <c>FolioRules.MoneyOf</c> (A-232: mỗi bill kèm tiền thật đã thu ròng và công nợ, cùng đọc dưới khoá) (SUM decimal không dịch được trên SQLite của bộ test; R-08-01-7; nền của số dư Folio, bill, đơn và của trần Refund / Receivable / đền bù); CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="reservationId"/> — Id đơn; <paramref name="ct"/> — token huỷ. Trả về: một dòng mỗi bill CÓ giao dịch (kể cả trang 100). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng theo bill.</returns>
    Task<List<FolioBillTotal>> SumByBillAsync(int reservationId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-04 cho chip «Còn nợ» của danh sách đơn MOD-06 — decisions #94.6; SỬA 2026-12-04 — Reservation decisions #106 mục 8: lọc ngưỡng TRONG SQL) Id các đơn có số dư Folio
    /// = Σ <c>Total</c> CÓ DẤU mọi giao dịch chưa huỷ (không trang 100) &gt; <paramref name="threshold"/>, gom và lọc ở CSDL bằng MỘT câu (GROUP BY … HAVING; tổng theo số thực — SQLite của test không cộng decimal).
    /// Tham số: ngưỡng; token huỷ. Trả về: Id đơn còn nợ (chỉ đơn có giao dịch). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="threshold">Ngưỡng số dư (đồng) — đơn có số dư LỚN HƠN mới được trả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id đơn còn nợ.</returns>
    Task<List<int>> OwingReservationIdsAsync(double threshold, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một trang dòng thu HOẶC hoàn tiền mặt của MỘT ca kèm mã đơn, tên người đặt, số phòng; lọc theo cột, sắp và phân trang ở CSDL, kèm số dòng + tổng tiền khớp lọc và của cả khoản (MOD-10; decisions #52).
    /// Tham số: <paramref name="shiftId"/> — mã ca; <paramref name="receipts"/> — true = thu, false = hoàn; <paramref name="filter"/> — lời đọc đã chuẩn hoá; <paramref name="ct"/>. Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <param name="receipts">true = thu của khách; false = hoàn cho khách.</param>
    /// <param name="filter">Ô lọc, cột sắp, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang dòng chi tiết.</returns>
    Task<ShiftCashLinesPageDTO> SearchCashLinesAsync(int shiftId, bool receipts, ShiftCashLineFilter filter, CancellationToken ct = default);
}
