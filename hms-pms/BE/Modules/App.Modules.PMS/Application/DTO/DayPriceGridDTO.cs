namespace App.Modules.PMS.Application.DTO;

/// <summary>Lưới giá loại phòng × ngày, trả trọn một lần (R-04-01-17). Ngày ở dạng <c>yyyy-MM-dd</c>.</summary>
public class DayPriceGridDTO
{
    /// <summary>Từ ngày của ngữ cảnh.</summary>
    public string FromDate { get; set; } = string.Empty;

    /// <summary>Đến ngày của ngữ cảnh.</summary>
    public string ToDate { get; set; } = string.Empty;

    /// <summary>Nhóm nguồn khách của ngữ cảnh.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Các cột ngày, tăng dần.</summary>
    public List<string> Dates { get; set; } = [];

    /// <summary>Các hàng loại phòng, sắp theo Thứ tự rồi Mã.</summary>
    public List<DayPriceGridRowDTO> Rows { get; set; } = [];

    /// <summary>Có ít nhất một ô có bản ghi; sai ⇒ giao diện hiện cảnh báo nhóm chưa có giá (R-04-01-39b).</summary>
    public bool HasAnyPrice { get; set; }
}
