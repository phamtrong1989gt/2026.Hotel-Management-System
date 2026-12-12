using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng danh sách ca (M14 / M12; R-10-05-8). Đếm mù (R-10-05-9): ca chưa đóng của CHÍNH người xem KHÔNG mang <c>FirstCountedCash</c> (và ba số tiền kỳ vọng / đếm / chênh lệch vốn chỉ lưu lúc đóng nên trống ở ca chưa đóng).
/// <c>UserObject</c> do <c>IUserMappingService</c> điền từ <c>UserId</c>. KHÔNG có <c>HotelId</c>.
/// </summary>
public class ShiftDTO
{
    /// <summary>Mã ca.</summary>
    public int Id { get; set; }

    /// <summary>Chủ ca.</summary>
    public int UserId { get; set; }

    /// <summary>Chủ ca (tên theo lõi).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }

    /// <summary>Trạng thái ca.</summary>
    public EShiftStatus Status { get; set; }

    /// <summary>Giờ mở.</summary>
    public DateTime OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc Mở ca (hiển thị «ngày hệ thống + giờ»); trống với ca cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Giờ đóng (trống khi chưa đóng).</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>Ngày hệ thống lúc đóng ca; trống khi chưa đóng / ca cũ.</summary>
    public DateTime? ClosedBusinessDate { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal OpeningCash { get; set; }

    /// <summary>Tiền kỳ vọng (chỉ ca đã đóng).</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Tiền đếm (chỉ ca đã đóng).</summary>
    public decimal? CountedCash { get; set; }

    /// <summary>Chênh lệch (chỉ ca đã đóng).</summary>
    public decimal? Difference { get; set; }

    /// <summary>Số đếm lần đầu (ẩn với chủ ca của ca chưa đóng).</summary>
    public decimal? FirstCountedCash { get; set; }

    /// <summary>Số lần đếm lại.</summary>
    public int RecountCount { get; set; }

    /// <summary>Loại đóng (Thường / Cưỡng bức).</summary>
    public EShiftCloseKind? CloseKind { get; set; }

    /// <summary>Người duyệt (trống khi không cần duyệt).</summary>
    public int? ApprovedByUserId { get; set; }

    /// <summary>Tên người duyệt.</summary>
    public string? ApprovedByName { get; set; }

    /// <summary>Người bấm lệnh đóng.</summary>
    public int? ClosedByUserId { get; set; }

    /// <summary>Tên người đóng.</summary>
    public string? ClosedByName { get; set; }

    /// <summary>Ca chưa đóng mở quá <c>MaxShiftHours</c> giờ (R-10-05-11).</summary>
    public bool IsOverdue { get; set; }
}
