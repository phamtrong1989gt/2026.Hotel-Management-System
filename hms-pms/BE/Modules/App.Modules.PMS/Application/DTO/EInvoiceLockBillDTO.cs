using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill (Folio, trang) của thẻ Bill đã lập hoá đơn (M5; F-09-06 R-09-06-28, 29): hoá đơn đang giữ khoá hoặc «Chưa lập hoá đơn còn hiệu lực».</summary>
public class EInvoiceLockBillDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Folio (null = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Tên Folio (mã phòng hoặc «Sổ quỹ chung»).</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Bill đang bị khoá bởi hoá đơn còn hiệu lực.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Hoá đơn giữ khoá (khi có).</summary>
    public int? InvoiceId { get; set; }

    /// <summary>Số hoá đơn hoặc «Nháp số [Id]».</summary>
    public string? InvoiceDisplayNumber { get; set; }

    /// <summary>Trạng thái hoá đơn giữ khoá.</summary>
    public EInvoiceStatus? InvoiceStatus { get; set; }

    /// <summary>Thời điểm khoá.</summary>
    public DateTime? LockedAt { get; set; }

}
