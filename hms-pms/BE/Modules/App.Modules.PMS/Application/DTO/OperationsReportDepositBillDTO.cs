namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill có cọc của đơn (hộp M2 — R-15-05-26).</summary>
public class OperationsReportDepositBillDTO
{
    /// <summary>Phòng-đơn của Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Folio: mã phòng hoặc «Sổ quỹ chung».</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Tiền cọc = |số dư bill|.</summary>
    public decimal Deposit { get; set; }
}
