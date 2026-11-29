using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khách hàng (MOD-03 · F-03-03, module Customer #20) — hồ sơ của MỘT khách sạn (<see cref="HotelId"/>, D75, BR-M03-136), chứa DỮ LIỆU CÁ NHÂN (R-03-03-61: bảy cột FullName, IdentificationCard, Birthday, Phone, Email, Address, Note không bao giờ vào nhật ký / câu lỗi / log kỹ thuật).
/// Entity THEO KHÁCH SẠN (H1, A-84): repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. Mô hình do module GuestClass (#1) tạo trước (đếm <c>GuestClassId</c>), module Customer dùng nguyên cột.
/// <para>Cột theo <c>_architecture/sql-table/Customer.sql</c>; kiểu <c>tinyint</c> có enum thì dùng enum <see cref="ESex"/> / <see cref="EIdentificationType"/> (enums.md — tên giá trị do AI đặt, ◐).</para>
/// </summary>
public class Customer : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M03-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Họ tên — cắt và gộp khoảng trắng khi lưu (BR-M03-164); sau ẩn danh hoá / gộp là "ĐÃ ẨN DANH" (BR-M03-088).</summary>
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Giới tính (BR-M03-041).</summary>
    public ESex Sex { get; set; }

    /// <summary>Quốc tịch — bảng lõi Nationality do SSO đồng bộ (A-58); không khoá ngoại.</summary>
    public int NationalityId { get; set; }

    /// <summary>Số giấy tờ đã chuẩn hoá (BR-M03-043, BR-M03-161); NULL = không có số.</summary>
    [MaxLength(50)]
    public string? IdentificationCard { get; set; }

    /// <summary>Loại giấy tờ (BR-M03-150); có số thì phải có loại (BR-M03-151); NULL = chưa có.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Điện thoại — lưu đúng như nhập (BR-M03-162).</summary>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Email (BR-M03-046).</summary>
    [MaxLength(100)]
    public string? Email { get; set; }

    /// <summary>Địa chỉ.</summary>
    [MaxLength(200)]
    public string? Address { get; set; }

    /// <summary>Ngày sinh — chỉ dùng phần ngày (BR-M03-163).</summary>
    public DateTime? Birthday { get; set; }

    /// <summary>Hạng khách (MOD-01 — <see cref="GuestClass.Id"/>), chỉ là nhãn CRM (BR-M03-047); không khoá ngoại; PHẢI là hạng của CÙNG khách sạn (A-97, R-03-03-16). Cột được đếm bởi hàm tham chiếu DC-12 (chỉ mục <c>IX_Customer_GuestClassId</c>).</summary>
    public int? GuestClassId { get; set; }

    /// <summary>Nhân viên chăm sóc — mã người dùng của lõi (BR-M03-048).</summary>
    public int? CareStaffId { get; set; }

    /// <summary>Ghi chú nội bộ — bị che khi ẩn danh hoá và gộp (BR-M03-088).</summary>
    [MaxLength(2000)]
    public string? Note { get; set; }

    /// <summary>Đã ẩn danh hoá — chỉ M03-F05 và M03-F07 đặt true; true thì hồ sơ chỉ đọc (BR-M03-061, BR-M03-064).</summary>
    public bool IsAnonymized { get; set; }

    /// <summary>Số lần đổi giấy tờ / họ tên / quốc tịch / ngày sinh (BR-M03-109).</summary>
    public int IdDocRevision { get; set; }

    /// <summary>Hồ sơ giữ cùng HotelId khi hồ sơ này đã bị gộp; chỉ M03-F07 ghi (BR-M03-129).</summary>
    public int? MergedIntoId { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa — cũng là mốc chống sửa đồng thời của form sửa (BR-M03-166).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>Giới tính khách (<c>tinyint</c>; MOD-03, BR-M03-041, enums.md ◐ tên giá trị do AI đặt). Gói <c>categoryData</c> nuôi cột / ô chọn ở giao diện.</summary>
[CategoryEnum]
public enum ESex : byte
{
    /// <summary>Nam.</summary>
    [Display(Name = "Nam")]
    Male = 0,

    /// <summary>Nữ.</summary>
    [Display(Name = "Nữ")]
    Female = 1,

    /// <summary>Khác.</summary>
    [Display(Name = "Khác")]
    Other = 2,
}

/// <summary>Loại giấy tờ của khách (<c>tinyint</c>, cột cho phép trống; MOD-03, BR-M03-150, D88, enums.md ◐ tên do AI đặt; giá trị mới chỉ thêm ở cuối, không đổi số — CR-02).</summary>
[CategoryEnum]
public enum EIdentificationType : byte
{
    /// <summary>Căn cước công dân (dùng cho cả căn cước).</summary>
    [Display(Name = "Căn cước công dân")]
    CitizenId = 0,

    /// <summary>Chứng minh nhân dân.</summary>
    [Display(Name = "Chứng minh nhân dân")]
    IdentityCard = 1,

    /// <summary>Hộ chiếu.</summary>
    [Display(Name = "Hộ chiếu")]
    Passport = 2,

    /// <summary>Giấy phép lái xe.</summary>
    [Display(Name = "Giấy phép lái xe")]
    DrivingLicense = 3,

    /// <summary>Khác.</summary>
    [Display(Name = "Khác")]
    Other = 9,
}
