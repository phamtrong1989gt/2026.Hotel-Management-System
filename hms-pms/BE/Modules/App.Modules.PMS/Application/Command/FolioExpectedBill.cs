namespace App.Modules.PMS.Application.Command;

/// <summary>Cặp (bill, số dư người dùng đang thấy lúc mở hộp) của lệnh thanh toán các bill còn số dư (R-08-03-29). Bill = (Folio, trang); <see cref="FolioReservationRoomId"/> trống = sổ quỹ chung.</summary>
public class FolioExpectedBill
{
    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung (MAIN).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) 1..CF-08.</summary>
    public int Page { get; set; }

    /// <summary>Số dư có dấu người dùng thấy (khác 0): dương = khách còn nợ, âm = khách thừa tiền.</summary>
    public decimal Balance { get; set; }
}
