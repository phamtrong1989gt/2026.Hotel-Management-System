using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Entity THỬ đóng vai <c>Hotel</c> của module #7 (H1b): <see cref="IHotelRoot"/>, bảng KHÔNG có cột <c>HotelId</c> và KHÔNG phải <see cref="IHotelScoped"/> — nên không bị bộ lọc / kiểm lúc lưu theo khách sạn đụng tới
/// (đúng như entity <c>Hotel</c> thật). <see cref="Id"/> tự tăng; <see cref="HotelScopeRig"/> nạp sẵn hai khách sạn Id 1 và 2 (khớp <c>HotelId</c> 1 / 2 của các entity thử) nên khách sạn «mới» nhận Id ≥ 3.
/// </summary>
public class TestHotelRoot : IHotelRoot, IAggregateRoot
{
    /// <summary>Khoá chính (tự tăng) = HotelId của bản ghi con.</summary>
    public int Id { get; set; }

    /// <summary>Tên thử.</summary>
    public string Name { get; set; } = string.Empty;
}
