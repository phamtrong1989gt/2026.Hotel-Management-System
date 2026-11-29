using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ngày hệ thống (business date) của khách sạn (MOD-11; DDL <c>sql-table/TimeSystem.sql</c>) — bảng của module <c>NightAudit</c> (F-11-01): dòng được tạo khi nhận EV-18, không có thao tác sửa / xoá ở đợt này (R-11-01-13, 23); module Dịch vụ và Khoá phòng chỉ ĐỌC (R-02-10-33).
/// Entity THEO KHÁCH SẠN, đúng MỘT dòng mỗi khách sạn (<c>UX_TimeSystem_HotelId</c>): cài <see cref="IHotelScoped"/>.
/// </summary>
public class TimeSystem : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh.</summary>
    public int HotelId { get; set; }

    /// <summary>Ngày hệ thống: ngày thuần, giờ luôn 00:00:00 (CHECK <c>CK_TimeSystem_Date</c>, BR-M11-003).</summary>
    public DateTime Date { get; set; }
}
