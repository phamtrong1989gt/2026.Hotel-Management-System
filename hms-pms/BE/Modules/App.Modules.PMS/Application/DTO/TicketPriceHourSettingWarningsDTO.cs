namespace App.Modules.PMS.Application.DTO;

/// <summary>Cảnh báo mềm (không chặn) sau khi lưu tham số giá giờ (R-04-02-33).</summary>
public class TicketPriceHourSettingWarningsDTO
{
    /// <summary>Có ít nhất một cảnh báo.</summary>
    public bool HasWarnings => MissingDayPricePairCount > 0 || HourHeaderNames.Count > 0 || EalHeaderNames.Count > 0;

    /// <summary>(a) Số cặp (loại phòng, nhóm) đang bật giá giờ mà chưa có ô giá ngày nào.</summary>
    public int MissingDayPricePairCount { get; set; }

    /// <summary>(a) Tối đa 10 cặp đầu.</summary>
    public List<TicketPriceHourSettingPairDTO> MissingDayPricePairs { get; set; } = [];

    /// <summary>(a) Câu cảnh báo; trống khi không có cặp nào.</summary>
    public string? MissingDayPriceMessage { get; set; }

    /// <summary>(b) Tên các tiêu đề giá giờ đang bật có mốc nhỏ nhất lớn hơn 1 (chỉ ở chế độ 1).</summary>
    public List<string> HourHeaderNames { get; set; } = [];

    /// <summary>(b) Tên các tiêu đề phụ phí đang bật có một loại mốc mà mốc nhỏ nhất lớn hơn 1 (chỉ ở chế độ 1).</summary>
    public List<string> EalHeaderNames { get; set; } = [];
}
