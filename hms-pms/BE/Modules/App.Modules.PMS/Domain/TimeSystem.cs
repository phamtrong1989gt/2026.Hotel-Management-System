using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ngày hệ thống (business date) của khách sạn (MOD-11; DDL <c>sql-table/TimeSystem.sql</c>) — bảng DO MODULE KHÁC SỞ HỮU; ở module Dịch vụ chỉ ĐỌC để gắn nhãn «Chưa hiệu lực» / «Hết hiệu lực» (R-02-10-33). KHÔNG controller, dịch vụ, DTO.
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
