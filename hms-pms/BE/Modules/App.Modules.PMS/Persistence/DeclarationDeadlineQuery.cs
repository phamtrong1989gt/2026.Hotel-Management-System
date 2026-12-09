namespace App.Modules.PMS.Persistence;

/// <summary>
/// Tham số tính hạn khai báo TẠI CSDL (A-130 mục 5; F-07-04 R-07-04-4…11): hai danh sách quốc tịch (nội tệ ⇒ Việt Nam, còn lại ⇒ nước ngoài; Id ngoài cả hai ⇒ chưa xác định), giờ hạn trong nước,
/// giờ hạn sáng hôm sau, số giờ của khách nước ngoài và giờ hiện tại (UTC+7).
/// </summary>
public sealed record DeclarationDeadlineQuery
{
    /// <summary>Quốc tịch nội tệ (khách Việt Nam).</summary>
    public IReadOnlyCollection<int> DomesticIds { get; init; } = [];

    /// <summary>Quốc tịch còn lại tra được (khách nước ngoài).</summary>
    public IReadOnlyCollection<int> ForeignIds { get; init; } = [];

    /// <summary>Giờ hạn trong ngày tính bằng phút từ 0 giờ.</summary>
    public int CutoffMinutes { get; init; }

    /// <summary>Giờ hạn sáng hôm sau tính bằng phút từ 0 giờ.</summary>
    public int NextDayMinutes { get; init; }

    /// <summary>Số giờ hạn của khách nước ngoài.</summary>
    public int ForeignHours { get; init; }

    /// <summary>Giờ hiện tại (UTC+7).</summary>
    public DateTime Now { get; init; }
}
