namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill (Folio, trang) còn số dư khác 0 hiện ở hộp Check-out / Huỷ (R-06-07-4, R-06-08-5, -9) — đọc qua VW-22 của Folio, KHÔNG đọc bảng <c>Transaction</c>.</summary>
public class ReservationBillDTO
{
    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Tên Folio hiển thị (mã phòng hoặc «Sổ quỹ chung»).</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Số dư có dấu (dương: khách còn nợ; âm: khách thừa tiền).</summary>
    public decimal Balance { get; set; }

    /// <summary>Bill có giao dịch cọc hiệu lực (DC-17).</summary>
    public bool HasDeposit { get; set; }
}
