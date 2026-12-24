namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill còn dư của đơn Checkin (Guest Ledger — R-15-05-19); hàng Tổng: Label + BillCount + Debit + Credit.</summary>
public class OperationsReportGuestLedgerRowDTO
{
    /// <summary>Nhãn hàng Tổng.</summary>
    public string? Label { get; set; }

    /// <summary>Id đơn (Mở Folio).</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Phòng-đơn của Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Folio: mã phòng hoặc «Sổ quỹ chung».</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Trang của bill.</summary>
    public int? Page { get; set; }

    /// <summary>Khách (≤ 3 tên rồi «và N khách khác»).</summary>
    public string Guests { get; set; } = string.Empty;

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Ngày nhận.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày trả.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Dư nợ (số dư > 0).</summary>
    public decimal Debit { get; set; }

    /// <summary>Dư có (số đối của số dư < 0).</summary>
    public decimal Credit { get; set; }

    /// <summary>Số bill (hàng Tổng).</summary>
    public int? BillCount { get; set; }
}
