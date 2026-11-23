using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Bảng «đơn vị → khách sạn» thử mà <c>DbBackedHotelResolver</c> đọc (đóng vai <c>Hotel.DepartmentMappingId</c> của module Hotel). KHÔNG cài <c>IHotelScoped</c> dù có cột <c>HotelId</c> — bảng tra không có phạm vi (đúng ràng buộc
/// của <c>IHotelResolver</c>: không được đọc entity có phạm vi).
/// </summary>
public class TestHotelMapEntity : IAggregateRoot
{
    /// <summary>Khoá chính (tự tăng).</summary>
    public int Id { get; set; }

    /// <summary>Đơn vị (<c>DepartmentId</c>).</summary>
    public int DepartmentId { get; set; }

    /// <summary>Khách sạn ứng với đơn vị.</summary>
    public int HotelId { get; set; }
}
