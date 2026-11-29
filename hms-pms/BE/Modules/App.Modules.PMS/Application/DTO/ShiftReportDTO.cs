using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Báo cáo bàn giao ca (M15, F-10-05; R-10-05-12…27): SÁU khối — (1) tiêu đề, (2) tiền mặt, (3) theo phương thức, (4) theo ngày kinh doanh kèm mốc đóng ngày, (5) bốn phần 5a Nộp két · 5b Chi tiền mặt · 5c Sửa tiền đầu ca · 5d đảo dấu, (6) chữ ký (giao diện).
/// Chỉ ĐỌC, không nhật ký. Ca Closed: số đã lưu, giống nhau ở mọi lần xem; ca chưa đóng: «Bản tạm» tính tại lúc xem, và với CHÍNH chủ ca sáu số tiền mặt kỳ vọng bị ẨN (<c>NumbersHidden</c> — đếm mù R-10-05-9 / 14).
/// </summary>
public class ShiftReportDTO
{
    /// <summary>Khối 1: ca (cùng dòng danh sách).</summary>
    public ShiftDTO Shift { get; set; } = new();

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Ca chưa đóng — dòng «Bản tạm, ca chưa đóng».</summary>
    public bool IsDraft { get; set; }

    /// <summary>Sáu số tiền mặt kỳ vọng bị ẩn (chủ ca của ca chưa đóng).</summary>
    public bool NumbersHidden { get; set; }

    /// <summary>Tiền đầu ca LÚC MỞ (số cũ của lần sửa đầu nếu có sửa — R-10-05-15).</summary>
    public decimal OpeningCashAtOpen { get; set; }

    /// <summary>Số bàn giao máy chủ tính lúc mở (trống = chưa có).</summary>
    public decimal? SuggestedOpeningCash { get; set; }

    /// <summary>Số lệch = tiền đầu ca lúc mở trừ số bàn giao (âm = thiếu).</summary>
    public decimal? OpeningDelta { get; set; }

    /// <summary>Lý do khi khác số bàn giao.</summary>
    public string? OpeningReason { get; set; }

    /// <summary>Tổng thu tiền mặt.</summary>
    public decimal? TotalCashIn { get; set; }

    /// <summary>Tổng chi tiền mặt.</summary>
    public decimal? TotalCashOut { get; set; }

    /// <summary>Tổng nộp két.</summary>
    public decimal? TotalDrop { get; set; }

    /// <summary>Tổng chi tiền mặt khoản.</summary>
    public decimal? TotalPayout { get; set; }

    /// <summary>Tiền kỳ vọng (ca Closed: đã lưu).</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Số đếm lần đầu.</summary>
    public decimal? FirstCountedCash { get; set; }

    /// <summary>Thời điểm đếm lần đầu.</summary>
    public DateTime? FirstCountedAt { get; set; }

    /// <summary>Số lần đếm lại.</summary>
    public int RecountCount { get; set; }

    /// <summary>Lý do chênh lệch.</summary>
    public string? DifferenceReason { get; set; }

    /// <summary>Người duyệt hoặc người đóng cưỡng bức (tên theo lõi).</summary>
    public string? ApproverName { get; set; }

    /// <summary>Ghi chú duyệt (ca đóng qua duyệt) hoặc lý do đóng cưỡng bức.</summary>
    public string? ApproverNote { get; set; }

    /// <summary>Khối 3: theo phương thức.</summary>
    public List<ShiftMethodRowDTO> Methods { get; set; } = [];

    /// <summary>Dòng «Sửa sổ (không có tiền mặt thật)».</summary>
    public List<ShiftSettleRowDTO> Settles { get; set; } = [];

    /// <summary>Khối 4: theo ngày kinh doanh.</summary>
    public List<ShiftDayRowDTO> Days { get; set; } = [];

    /// <summary>Mốc đóng ngày nằm trong ca.</summary>
    public List<ShiftDayCutDTO> DayCuts { get; set; } = [];

    /// <summary>5a Nộp két.</summary>
    public List<ShiftCashMovementDTO> Drops { get; set; } = [];

    /// <summary>5b Chi tiền mặt.</summary>
    public List<ShiftCashMovementDTO> Payouts { get; set; } = [];

    /// <summary>5c Sửa tiền đầu ca.</summary>
    public List<ShiftOpeningEditDTO> OpeningEdits { get; set; } = [];

    /// <summary>5d đảo dấu tiền mặt.</summary>
    public ShiftReversalDTO Reversals { get; set; } = new();

    /// <summary>Trạng thái hiện tại của ca (tiện cho giao diện).</summary>
    public EShiftStatus Status { get; set; }
}
