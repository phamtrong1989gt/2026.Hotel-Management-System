namespace App.Modules.PMS.Application;

/// <summary>Kết quả VW-22: một trang bill, hoặc từ chối cả lời gọi («Danh sách đơn không được rỗng» / «Danh sách đơn tối đa 100 mã»).</summary>
public sealed record FolioBillPageResult
{
    /// <summary>Lời gọi được nhận; sai ⇒ xem <see cref="ErrorMessage"/>.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>Thông điệp từ chối.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Các bill của trang.</summary>
    public IReadOnlyList<FolioBillBalance> Items { get; init; } = [];

    /// <summary>Tổng số bill khớp (trước phân trang).</summary>
    public int Total { get; init; }
}
