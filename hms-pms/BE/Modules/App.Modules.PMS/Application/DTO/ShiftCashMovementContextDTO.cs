using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ngữ cảnh của «Nộp quỹ và chi tiền mặt» (GET GetContext; hộp ghi khoản và nút «Chi chờ xác nhận» ở «Ca làm việc»): ca chưa đóng của CHÍNH người dùng, số khoản Chi Chờ xác nhận của khách sạn và hạn mức chi.
/// Không có số tiền nào CỦA CA (tiền đầu ca, tổng nộp / chi, tiền kỳ vọng): hộp ghi đọc các số đó từ phiếu đóng ca, theo quyền Shift/Close (A-181).
/// </summary>
public class ShiftCashMovementContextDTO
{
    /// <summary>Người dùng có ca chưa đóng ở khách sạn này.</summary>
    public bool HasShift { get; set; }

    /// <summary>Mã ca chưa đóng (null khi chưa có).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Trạng thái ca (Open / PendingClose; null khi chưa có).</summary>
    public EShiftStatus? ShiftStatus { get; set; }

    /// <summary>Giờ mở ca.</summary>
    public DateTime? OpenedAt { get; set; }

    /// <summary>Ngày hệ thống lúc Mở ca (hiển thị «ngày hệ thống + giờ»); trống với ca cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Mốc đếm lần đầu (dấu «Ghi / Huỷ sau lần đếm đầu» — R-10-08-27); chỉ là mốc giờ, không số tiền.</summary>
    public DateTime? FirstCountedAt { get; set; }

    /// <summary>Số khoản Chi Chờ xác nhận chưa huỷ của mọi ca chưa đóng trong khách sạn (R-10-08-25).</summary>
    public int PendingCount { get; set; }

    /// <summary>Hạn mức chi tiền mặt CF-19 của khách sạn (null = không đặt) — hộp ghi cảnh báo TRƯỚC khi ghi khoản Chi vượt hạn mức (R-10-08-10, A-181).</summary>
    public decimal? PayoutApprovalLimit { get; set; }
}
