using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Thông tin khách nhập tay của MỘT bill (Folio + trang) để in Phiếu thanh toán (MOD-08 · F-08-01; DDL <c>sql-table/FolioPageInfo.sql</c>, D37). KHÔNG thuộc sổ cái: sửa được tới khi Folio đóng sổ, xoá bằng lệnh Xoá thông tin khách của đơn.
/// Mỗi bill tối đa một dòng (<c>UX_FolioPageInfo_…</c>); <see cref="FolioReservationRoomId"/> trống = sổ quỹ chung. Là bản sao dữ liệu cá nhân không có khoá khách: nhật ký chỉ ghi «tên trường: đã đổi» (R-08-01-29). THEO KHÁCH SẠN.
/// </summary>
public class FolioPageInfo : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Đơn đặt phòng cùng khách sạn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) 1..99 (CK_FolioPageInfo_Page).</summary>
    public int Page { get; set; }

    /// <summary>Tên người nhận bill (≤ 200).</summary>
    [MaxLength(200)]
    public string? ReceiverName { get; set; }

    /// <summary>Địa chỉ (≤ 500).</summary>
    [MaxLength(500)]
    public string? ReceiverAddress { get; set; }

    /// <summary>Mã số thuế (≤ 20; chỉ cảnh báo mềm khi không đủ 10 / 13 chữ số).</summary>
    [MaxLength(20)]
    public string? ReceiverTaxCode { get; set; }

    /// <summary>Điện thoại (≤ 20).</summary>
    [MaxLength(20)]
    public string? ReceiverPhone { get; set; }

    /// <summary>Email (≤ 100).</summary>
    [MaxLength(100)]
    public string? ReceiverEmail { get; set; }

    /// <summary>Ghi chú của bill (≤ 500).</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Thời điểm tạo (AUD4).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Lần sửa gần nhất; trống tới lần sửa đầu — phiên bản so sánh là <c>UpdatedDate ?? CreatedDate</c> (R-08-01-25).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
