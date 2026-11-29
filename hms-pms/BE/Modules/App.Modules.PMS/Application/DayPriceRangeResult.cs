namespace App.Modules.PMS.Application;

/// <summary>Kết quả tra giá theo khoảng (R-04-01-42…44): hoặc từ chối cả lời gọi (không dòng nào), hoặc đủ mọi cặp (loại phòng, ngày).</summary>
public sealed record DayPriceRangeResult
{
    /// <summary>Lời gọi được nhận.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>Mã từ chối cả lời gọi.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Thông điệp từ chối.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Các dòng, sắp theo loại phòng rồi ngày tăng dần.</summary>
    public IReadOnlyList<DayPriceRangeRow> Rows { get; init; } = [];
}
