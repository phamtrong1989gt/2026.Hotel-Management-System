using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Persistence;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cổng đọc số tiền mặt của ca (A-104 mục 2; R-10-02-17 / 20, R-10-05-17…20 / 24 / 28): MOD-10 KHÔNG ghi, sửa hay gỡ <c>Transaction.ShiftId</c> (R-10-01-32) — chỉ ĐỌC qua giao diện này.
/// Hiện thực đợt 1 <see cref="TransactionCashReader"/> đọc THẲNG bảng <c>Transaction</c> (bằng 0 tới khi có #31 Folio ghi <c>ShiftId</c>); #31 thay hiện thực mà không đổi dịch vụ ca.
/// </summary>
public interface ITransactionCashReader
{
    /// <summary>
    /// Hàm làm gì: gom giao dịch của MỘT ca (cùng khách sạn) thành tổng thu / chi tiền mặt, bảng theo phương thức, theo ngày kinh doanh, dòng sửa sổ và phần đảo dấu.
    /// Tham số: <paramref name="shiftId"/> — mã ca; <paramref name="ct"/> — token huỷ. Trả về: số liệu (mọi số bằng 0 khi ca không có giao dịch). Tác dụng phụ: chỉ đọc; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số liệu giao dịch của ca.</returns>
    Task<ShiftCashAggregateDTO> AggregateAsync(int shiftId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một trang giao dịch của ca, sắp <c>CreatedDate</c> tăng dần rồi <c>Id</c> (R-10-05-28).
    /// Tham số: <paramref name="shiftId"/> — mã ca; <paramref name="pageIndex"/> — trang (từ 1); <paramref name="pageSize"/> — cỡ trang đã chuẩn hoá; <paramref name="ct"/>. Trả về: trang kèm tổng số dòng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang giao dịch.</returns>
    Task<APIResponse<List<ShiftTransactionDTO>>> ListAsync(int shiftId, int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một trang dòng thu HOẶC hoàn tiền mặt của ca (decisions #41, #52) — CÙNG điều kiện với <see cref="AggregateAsync"/> (tiền mặt thật, bỏ cặp chết của lệnh chia) nên tổng cả khoản = <c>CashIn</c> / <c>CashOut</c>.
    /// Tham số: <paramref name="shiftId"/> — mã ca; <paramref name="receipts"/> — true = thu (Total âm), false = hoàn (Total dương); <paramref name="filter"/> — ô lọc, cột sắp, trang đã chuẩn hoá. Trả về: trang kèm số dòng + tổng khớp lọc và của cả khoản; số tiền dương. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <param name="receipts">true = thu của khách; false = hoàn cho khách.</param>
    /// <param name="filter">Ô lọc, cột sắp, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang dòng chi tiết.</returns>
    Task<ShiftCashLinesPageDTO> ListCashLinesAsync(int shiftId, bool receipts, ShiftCashLineFilter filter, CancellationToken ct = default);
}
