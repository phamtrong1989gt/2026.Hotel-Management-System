using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Bill (một trang của một Folio) nằm trong hoá đơn (MOD-09; DDL <c>sql-table/EInvoiceReservation.sql</c>). Entity THEO KHÁCH SẠN; KHÔNG cột kiểm toán (DDL).
/// <see cref="IsLocked"/> = khoá bill INV-13: true khi hoá đơn Signed / Issued / Adjusted; chỉ mục lọc <c>UX_EInvoiceReservation_…_Locked</c> là chốt cuối (R-09-02-40).
/// </summary>
public class EInvoiceReservation : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Hoá đơn chứa bill.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Đơn đặt phòng (cùng khách sạn, đơn hoàn tất).</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn chịu ghi nợ (Folio); trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) 1…99.</summary>
    public int Page { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Đang khoá bill.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Thời điểm gần nhất khoá (UTC+7).</summary>
    public DateTime? LockedAt { get; set; }
}
