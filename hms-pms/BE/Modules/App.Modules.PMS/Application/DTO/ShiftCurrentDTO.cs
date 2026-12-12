using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// «Ca của tôi» (M1 Mở ca, M4 / M5 Đóng ca; R-10-01-29 / 30, R-10-02 Xem ca): ca chưa đóng của người đang đăng nhập ở khách sạn đang mở. KHÔNG có tiền mặt phải có trong két, tổng thu / chi / nộp / chi tiền mặt, <c>Difference</c>: các số đó chỉ đọc qua <c>GetCloseSheet</c> (quyền Close).
/// Ca PendingClose mang NỘI DUNG yêu cầu của chính chủ ca (số đếm, lý do, ghi chú) nhưng KHÔNG mang tiền kỳ vọng / chênh lệch.
/// </summary>
public class ShiftCurrentDTO
{
    /// <summary>Có ca chưa đóng không (không ⇒ «Bạn chưa mở ca»).</summary>
    public bool HasShift { get; set; }

    /// <summary>Mã ca.</summary>
    public int ShiftId { get; set; }

    /// <summary>Trạng thái ca.</summary>
    public EShiftStatus Status { get; set; }

    /// <summary>Giờ mở.</summary>
    public DateTime OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc Mở ca (hiển thị «ngày hệ thống + giờ»); trống với ca cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Thời gian đã mở (phút).</summary>
    public int OpenMinutes { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal OpeningCash { get; set; }

    /// <summary>Ca định nghĩa đã chọn lúc mở (trống = «Không chọn ca»).</summary>
    public int? ShiftDefinitionId { get; set; }

    /// <summary>Tên ca định nghĩa.</summary>
    public string? ShiftDefinitionName { get; set; }

    /// <summary>Ca mở quá <c>MaxShiftHours</c> giờ — chỉ cảnh báo (R-10-01-30).</summary>
    public bool IsOverdue { get; set; }

    /// <summary>Số giờ tối đa của ca hiện hành (CF-45).</summary>
    public int MaxShiftHours { get; set; }

    /// <summary>Số lần đếm lại đã dùng.</summary>
    public int RecountCount { get; set; }

    /// <summary>Số lần đếm lại tối đa (CF-20; trống = không giới hạn).</summary>
    public int? MaxRecountCount { get; set; }

    /// <summary>Đã Xem chênh lệch ít nhất một lần (không lộ số).</summary>
    public bool HasViewedDifference { get; set; }

    /// <summary>Số khoản chi tiền mặt chờ xác nhận (F-10-08; luôn 0 tới khi #27 nối vào).</summary>
    public int PendingPayoutCount { get; set; }

    /// <summary>Yêu cầu đóng ca đang chờ (ca PendingClose).</summary>
    public int? CloseRequestId { get; set; }

    /// <summary>Số đếm trong yêu cầu đang chờ.</summary>
    public decimal? RequestCountedCash { get; set; }

    /// <summary>Lý do chênh lệch trong yêu cầu.</summary>
    public string? RequestDifferenceReason { get; set; }

    /// <summary>Ghi chú đóng ca trong yêu cầu.</summary>
    public string? RequestCloseNote { get; set; }

    /// <summary>Giờ gửi yêu cầu.</summary>
    public DateTime? RequestCreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc gửi yêu cầu (hiển thị); trống với yêu cầu cũ.</summary>
    public DateTime? RequestBusinessDate { get; set; }
}
