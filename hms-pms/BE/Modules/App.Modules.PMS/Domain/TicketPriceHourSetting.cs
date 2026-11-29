using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tham số giá theo giờ của khách sạn (MOD-04 · F-04-02, CF-18): cách chọn mốc <see cref="HourTierMode"/> và số giờ chuyển sang giá ngày. Mỗi khách sạn tối đa MỘT dòng (chỉ mục duy nhất <c>HotelId</c>); chưa có dòng nghĩa là dùng mặc định (<see cref="EHourTierMode.SmallestNotBelow"/>, không chuyển giá ngày).
/// Chủ sở hữu bảng là module giá theo giờ (#22 TicketPriceForHour: dịch vụ đọc / lưu một dòng, cảnh báo mềm — R-04-02-30…33); model + repository được tạo ở module phụ phí (#23) theo luật bảng dùng chung (rules.md B2), module đó CHỈ ĐỌC <see cref="HourTierMode"/> (R-04-03-32).
/// Entity THEO KHÁCH SẠN (A-10, A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG cache danh mục. Nguồn DDL: <c>_architecture/sql-table/TicketPriceHourSetting.sql</c>.
/// </summary>
public class TicketPriceHourSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo; duy nhất trong bảng (BR-M04-068).</summary>
    public int HotelId { get; set; }

    /// <summary>Cách chọn mốc giờ khi tra giá giờ và phụ phí; mặc định mốc nhỏ nhất không nhỏ hơn số giờ tính (CF-18).</summary>
    public EHourTierMode HourTierMode { get; set; }

    /// <summary>Số giờ (1..24) chuyển sang giá ngày; trống = không chuyển; chỉ áp cho giá giờ (BR-M04-069), phụ phí không dùng.</summary>
    public int? HourToDayAfterHours { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>
/// Cách chọn mốc giờ khi tra giá giờ và phụ phí (<c>tinyint</c>; MOD-04, BR-M04-039, BR-M04-068, CF-18, enums.md ◐ tên do AI đặt); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02).
/// </summary>
[CategoryEnum]
public enum EHourTierMode : byte
{
    /// <summary>Chọn mốc có số giờ nhỏ nhất không nhỏ hơn số giờ tính (mặc định).</summary>
    [Display(Name = "Mốc nhỏ nhất không nhỏ hơn số giờ tính")]
    SmallestNotBelow = 0,

    /// <summary>Chọn mốc có số giờ lớn nhất không vượt quá số giờ tính.</summary>
    [Display(Name = "Mốc lớn nhất không vượt quá số giờ tính")]
    LargestNotAbove = 1,
}
