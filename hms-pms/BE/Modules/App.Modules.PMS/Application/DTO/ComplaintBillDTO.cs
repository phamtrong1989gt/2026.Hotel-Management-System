namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill của đơn (VW-22) cho hộp ghi đền bù (R-13-02-10).</summary>
public class ComplaintBillDTO
{
    /// <summary>Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Số dư (dương = khách còn nợ).</summary>
    public decimal Balance { get; set; }
}
