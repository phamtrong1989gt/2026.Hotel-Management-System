namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Phiếu đóng ca của CHỦ CA (đọc, quyền Close; dev 2026-12-11 bỏ bước «Xem chênh lệch»): các số cộng thành tiền mặt phải có trong két của ca đang mở và ngưỡng chênh lệch cần người thứ hai duyệt.
/// </summary>
public class ShiftCloseSheetDTO
{
    /// <summary>Mã ca.</summary>
    public int ShiftId { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal OpeningCash { get; set; }

    /// <summary>Thu tiền mặt của khách.</summary>
    public decimal TotalCashIn { get; set; }

    /// <summary>Hoàn / chi tiền mặt cho khách.</summary>
    public decimal TotalCashOut { get; set; }

    /// <summary>Nộp két trong ca.</summary>
    public decimal TotalDrop { get; set; }

    /// <summary>Chi tiền mặt trong ca.</summary>
    public decimal TotalPayout { get; set; }

    /// <summary>Số giao dịch thu tiền mặt của khách (cùng điều kiện lọc với <see cref="TotalCashIn"/>; decisions #52).</summary>
    public int CashInCount { get; set; }

    /// <summary>Số giao dịch hoàn tiền cho khách (cùng điều kiện lọc với <see cref="TotalCashOut"/>).</summary>
    public int CashOutCount { get; set; }

    /// <summary>Số khoản nộp két (cùng điều kiện lọc với <see cref="TotalDrop"/>).</summary>
    public int DropCount { get; set; }

    /// <summary>Số khoản chi tiền mặt (cùng điều kiện lọc với <see cref="TotalPayout"/>).</summary>
    public int PayoutCount { get; set; }

    /// <summary>Tiền mặt phải có trong két; gửi lại ở <c>ExpectedCashSeen</c> khi đóng ca.</summary>
    public decimal ExpectedCash { get; set; }

    /// <summary>Ngưỡng chênh lệch (CF-05); trống = khách sạn không đặt ngưỡng.</summary>
    public decimal? DifferenceThreshold { get; set; }
}
