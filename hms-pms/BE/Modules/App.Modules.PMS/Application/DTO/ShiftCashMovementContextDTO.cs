using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ngữ cảnh trang «Nộp két và chi tiền mặt» (GET GetContext; M1 / M2): ca chưa đóng của CHÍNH người dùng và số khoản Chi Chờ xác nhận của khách sạn (nhãn tab).
/// ĐẾM MÙ (R-10-08-9, A-108): KHÔNG có số tiền nào (không tiền đầu ca, tổng nộp / chi, tiền kỳ vọng).
/// </summary>
public class ShiftCashMovementContextDTO
{
    /// <summary>Người dùng có ca chưa đóng ở khách sạn này.</summary>
    public bool HasShift { get; set; }

    /// <summary>Mã ca chưa đóng (null khi chưa có).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Trạng thái ca (Open / PendingClose; null khi chưa có).</summary>
    public EShiftStatus? ShiftStatus { get; set; }

    /// <summary>Giờ mở ca (dải «Ca của bạn mở lúc …» của M2).</summary>
    public DateTime? OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc Mở ca (hiển thị «ngày hệ thống + giờ»); trống với ca cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Mốc đếm lần đầu (dấu «Ghi / Huỷ sau lần đếm đầu» — R-10-08-27); chỉ là mốc giờ, không số tiền.</summary>
    public DateTime? FirstCountedAt { get; set; }

    /// <summary>Số khoản Chi Chờ xác nhận chưa huỷ của mọi ca chưa đóng trong khách sạn (R-10-08-25).</summary>
    public int PendingCount { get; set; }
}
