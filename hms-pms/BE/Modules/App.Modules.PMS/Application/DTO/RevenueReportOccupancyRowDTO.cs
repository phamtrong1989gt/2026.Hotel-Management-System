namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Công suất phòng (F-15-01): theo ngày hoặc theo loại phòng (R-15-01-25); hàng Tổng cùng kiểu.</summary>
public class RevenueReportOccupancyRowDTO
{
    /// <summary>Ngày (dd/MM/yyyy), tên loại phòng, hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Ngày (Theo ngày).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Loại phòng (Theo loại phòng).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Phòng (-đêm) khả dụng.</summary>
    public int Available { get; set; }

    /// <summary>Phòng (-đêm) bán.</summary>
    public int Sold { get; set; }

    /// <summary>Đã đặt chưa đến (chỉ Theo ngày).</summary>
    public int? Booked { get; set; }

    /// <summary>Phòng (-đêm) chưa bán = khả dụng − bán (có thể âm).</summary>
    public int Unsold { get; set; }

    /// <summary>Công suất % (null ⇒ «-»).</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>Tạm tính.</summary>
    public bool Provisional { get; set; }

    /// <summary>Ngày đã mở lại chưa đóng lại.</summary>
    public bool Reopened { get; set; }
}
