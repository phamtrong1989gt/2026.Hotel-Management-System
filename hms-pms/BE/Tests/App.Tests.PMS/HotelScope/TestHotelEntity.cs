using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>Entity THỬ dạng <see cref="IHotelScoped"/> (HotelId bắt buộc) — chỉ có trong dự án test, dựng bảng SQLite in-memory để kiểm hành vi của <c>HotelScopedRepository</c> (H1).</summary>
public class TestHotelEntity : IHotelScoped, IAggregateRoot
{
    /// <summary>Khoá chính (tự tăng).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên thử.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số thử cho <c>SumAsync</c>.</summary>
    public decimal Amount { get; set; }
}
