using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một yêu cầu đóng ca (M8 danh sách, M11 xem; R-10-03-19). Người khác chủ ca thấy mọi cột; với dòng mà người xem CHÍNH là chủ ca, máy chủ KHÔNG trả <c>ExpectedCash</c> và <c>Difference</c> (đếm mù).
/// <c>CreatedUserObject</c> = chủ ca (người gửi); <c>UpdatedUserObject</c> = người quyết định.
/// </summary>
public class ShiftCloseRequestDTO
{
    /// <summary>Mã yêu cầu.</summary>
    public int Id { get; set; }

    /// <summary>Mã ca.</summary>
    public int ShiftId { get; set; }

    /// <summary>Trạng thái yêu cầu.</summary>
    public EShiftCloseRequestStatus Status { get; set; }

    /// <summary>Giờ gửi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc gửi (hiển thị «ngày hệ thống + giờ trong ngày»); trống với yêu cầu cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Chủ ca (người gửi).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Chủ ca (tên theo lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Giờ mở ca.</summary>
    public DateTime OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc mở ca (chép từ ca); trống với ca cũ.</summary>
    public DateTime? OpenedBusinessDate { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal OpeningCash { get; set; }

    /// <summary>Số đếm lúc gửi.</summary>
    public decimal CountedCash { get; set; }

    /// <summary>Tiền kỳ vọng lúc gửi (ẩn với chính chủ ca).</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Chênh lệch lúc gửi (ẩn với chính chủ ca).</summary>
    public decimal? Difference { get; set; }

    /// <summary>Ngưỡng CF-05 lúc gửi.</summary>
    public decimal ThresholdAtRequest { get; set; }

    /// <summary>Lý do chênh lệch của chủ ca.</summary>
    public string DifferenceReason { get; set; } = string.Empty;

    /// <summary>Ghi chú đóng ca.</summary>
    public string? CloseNote { get; set; }

    /// <summary>Ghi chú duyệt / lý do từ chối / lý do rút.</summary>
    public string? DecisionNote { get; set; }

    /// <summary>Giờ quyết định.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc quyết định; trống khi chưa quyết định hoặc yêu cầu cũ.</summary>
    public DateTime? DecidedBusinessDate { get; set; }

    /// <summary>Người quyết định.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người quyết định (tên theo lõi).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }

    /// <summary>Người xem là chủ ca của yêu cầu ⇒ nút Duyệt / Từ chối khoá (R-10-03-4).</summary>
    public bool IsMine { get; set; }
}
