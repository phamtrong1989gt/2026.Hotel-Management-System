namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Xem trước sao chép giá (không ghi — R-04-01-35): tham số sao chép + trang cần xem (phân trang máy chủ 50 dòng, tối đa 100).</summary>
public class CopyDayPricePreviewCommand : CopyDayPriceCommand
{
    /// <summary>Trang cần xem, bắt đầu từ 1 (≤ 0 coi như 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Số dòng mỗi trang (≤ 0 = 50; trần 100).</summary>
    public int PageSize { get; set; }
}
