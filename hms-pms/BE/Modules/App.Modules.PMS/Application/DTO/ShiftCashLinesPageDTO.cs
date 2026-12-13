namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một trang «Chi tiết tiền mặt trong ca» (GET GetCashLines; decisions #52): các dòng của trang, số dòng + tổng tiền KHỚP ô lọc và số dòng + tổng tiền của CẢ khoản (= số trên phiếu đóng ca).
/// </summary>
public class ShiftCashLinesPageDTO
{
    // R88-OK: MỘT trang dòng đã phân trang ở máy chủ (tối đa 50), không phải con 1-N nạp hết
    /// <summary>Các dòng của trang.</summary>
    public List<ShiftCashLineDTO> Items { get; set; } = [];

    /// <summary>Số dòng khớp ô lọc.</summary>
    public int Total { get; set; }

    /// <summary>Tổng tiền của MỌI dòng khớp ô lọc (không chỉ trang đang xem).</summary>
    public decimal Amount { get; set; }

    /// <summary>Số dòng của cả khoản (không lọc).</summary>
    public int AllCount { get; set; }

    /// <summary>Tổng tiền của cả khoản (không lọc).</summary>
    public decimal AllAmount { get; set; }
}
