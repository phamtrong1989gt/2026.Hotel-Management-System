using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đối tác (MOD-03 · F-03-02) — entity THEO KHÁCH SẠN của module khác (#19 sẽ sở hữu: controller / dịch vụ / DTO). Ở module <see cref="PartnerGroup"/> (#18) CHỈ ĐỌC để ĐẾM <c>PartnerGroupId</c> khi xoá nhóm (R-03-01-13, DC-12; luật B1–B2):
/// model + EF + repository tối thiểu, ĐỦ cột theo DDL để module #19 dùng nguyên. <c>HotelId</c> do máy chủ gán từ vai trò (A-83); KHÔNG <c>[CategorySql]</c> / cache danh mục (A-84 mục 4).
/// Nguồn DDL: <c>_architecture/sql-table/Partner.sql</c>.
/// </summary>
public class Partner : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10); bất biến sau khi tạo (BR-M03-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Nhóm đối tác CÙNG khách sạn (BR-M03-017, INV-37); không khoá ngoại vật lý — module #18 đếm cột này khi xoá nhóm.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Mã đối tác (≤ 50; duy nhất theo khách sạn).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đối tác (≤ 200).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế (≤ 20, tuỳ chọn).</summary>
    [MaxLength(20)]
    public string? TaxCode { get; set; }

    /// <summary>Điện thoại (≤ 20, tuỳ chọn).</summary>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Email (≤ 100, tuỳ chọn).</summary>
    [MaxLength(100)]
    public string? Email { get; set; }

    /// <summary>Địa chỉ (≤ 200, tuỳ chọn).</summary>
    [MaxLength(200)]
    public string? Address { get; set; }

    /// <summary>true = đối tác mặc định «Khách lẻ» của khách sạn (tối đa một — BR-M03-035).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Sử dụng (true, mặc định) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
