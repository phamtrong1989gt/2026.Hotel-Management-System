namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả đặt ngưỡng CF-21 (<see cref="ICommandRequestResult"/>; R-12-06-26…30).</summary>
public class StockCountSettingResultDTO : ICommandRequestResult
{
    /// <summary>Ngưỡng sau khi lưu (null = không dùng ngưỡng).</summary>
    public decimal? Threshold { get; set; }

    /// <summary>Câu nhắc người thứ hai khi ngưỡng khác trống (R-12-06-29); null khi tắt.</summary>
    public string? Reminder { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
