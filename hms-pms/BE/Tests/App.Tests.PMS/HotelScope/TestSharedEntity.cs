using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>Entity THỬ dạng <see cref="ISharedOrHotelScoped"/> (HotelId trống = mẫu chung, như MOD-14) — chỉ có trong dự án test.</summary>
public class TestSharedEntity : ISharedOrHotelScoped, IAggregateRoot
{
    /// <summary>Khoá chính (tự tăng).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu; <c>null</c> = mẫu chung.</summary>
    public int? HotelId { get; set; }

    /// <summary>Tên thử.</summary>
    public string Name { get; set; } = string.Empty;
}
