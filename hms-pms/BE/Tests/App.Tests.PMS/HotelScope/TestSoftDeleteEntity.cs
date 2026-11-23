using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>Entity THỬ theo khách sạn CÓ THÊM bộ lọc xoá mềm tên «SoftDelete» — chứng minh bộ lọc phạm vi khách sạn (có tên «HotelScope») KHÔNG ghi đè bộ lọc sẵn có (A-84 vòng ba mục 2).</summary>
public class TestSoftDeleteEntity : IHotelScoped, IAggregateRoot
{
    /// <summary>Khoá chính (tự tăng).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên thử.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đã xoá mềm — bị bộ lọc «SoftDelete» ẩn.</summary>
    public bool IsDeleted { get; set; }
}
