using App.Modules.PMS.Application;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Tổng một bill (Folio + trang) tính ra bằng MỘT câu đọc (R-08-01-7): <see cref="Money"/> là tiền của MỌI giao dịch cùng Folio và trang, kể cả trang 100 (cặp huỷ tự triệt tiêu), tính bằng MỘT hàm <see cref="FolioRules.MoneyOf"/>
/// (A-232: tiền DV · tiền thật đã thu ròng · công nợ · số dư · trần hoàn); <c>Total</c> = <c>Money.Balance</c>; <c>Count</c> = số dòng.
/// </summary>
/// <param name="FolioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
/// <param name="Page">Trang (bill), 100 = đã huỷ.</param>
/// <param name="Money">Tiền của bill (số dư, tiền thật đã thu ròng, công nợ…).</param>
/// <param name="Count">Số giao dịch.</param>
public sealed record FolioBillTotal(int? FolioReservationRoomId, int Page, FolioMoney Money, int Count)
{
    /// <summary>Chỉ biết số dư (khoản dự kiến của cổng huỷ, bản dựng của test): tiền thật đã thu và công nợ để 0.</summary>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
    /// <param name="page">Trang (bill).</param>
    /// <param name="total">Số dư.</param>
    /// <param name="count">Số giao dịch.</param>
    public FolioBillTotal(int? folioReservationRoomId, int page, decimal total, int count)
        : this(folioReservationRoomId, page, FolioMoney.Zero with { Balance = total }, count)
    {
    }

    /// <summary>Số dư của bill = tổng <c>Total</c> có dấu.</summary>
    public decimal Total => Money.Balance;
}
