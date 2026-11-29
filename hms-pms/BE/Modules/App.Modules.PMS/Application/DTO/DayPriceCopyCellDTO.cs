namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ô của bảng xem trước sao chép giá (R-04-01-35). Ngày ở dạng <c>yyyy-MM-dd</c>.</summary>
public class DayPriceCopyCellDTO
{
    /// <summary>Số thứ tự trên TOÀN bảng (bắt đầu 1).</summary>
    public int No { get; set; }

    /// <summary>Id loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string RoomTypeCode { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Ngày nguồn.</summary>
    public string SourceDate { get; set; } = string.Empty;

    /// <summary>Ngày đích.</summary>
    public string TargetDate { get; set; } = string.Empty;

    /// <summary>Giá nguồn; trống = nguồn chưa có bản ghi.</summary>
    public decimal? SourcePrice { get; set; }

    /// <summary>Giá đích hiện có; trống = đích chưa có bản ghi.</summary>
    public decimal? TargetPrice { get; set; }

    /// <summary>Giá mới; trống khi ô bị bỏ qua trước bước tính giá (R-04-01-34).</summary>
    public decimal? NewPrice { get; set; }

    /// <summary>Mã trạng thái (xem <c>DayPriceCopyStatus</c>).</summary>
    public string Status { get; set; } = string.Empty;
}
