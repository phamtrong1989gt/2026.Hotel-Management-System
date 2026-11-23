using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Kho của một khách sạn (MOD-02 · F-02-16, module <c>Warehouse</c> #14 — chủ chức năng: dịch vụ <c>WarehouseService</c>, controller, DTO, hàng loạt). Model + repository do module <c>Hotel</c> (#7) tạo trước (luật B1–B2) để K77 tạo đúng MỘT Kho chính
/// (<c>Code</c> <c>KHO_CHINH</c>, <c>Name</c> «Kho chính», <c>IsActive</c> true — R-02-01-32) cho khách sạn MỚI bằng <c>AddForNewHotelAsync</c> (H1b) và DC-12 đếm tham chiếu; module #14 dùng NGUYÊN, không đổi thành viên nào của entity.
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. Duy nhất <c>(HotelId, Code)</c> và <c>(HotelId, Name)</c> vĩnh viễn; dùng <c>IsActive</c> thay cho <c>Status</c> (tên cột theo hợp đồng).
/// Nguồn DDL: <c>_architecture/sql-table/Warehouse.sql</c>.
/// </summary>
public class Warehouse : IAggregateRoot, IHotelScoped
{
    /// <summary>Mã dành riêng của Kho chính (BR-M02-169) — mỗi khách sạn có đúng một.</summary>
    public const string MainWarehouseCode = "KHO_CHINH";

    /// <summary>Tên mặc định của Kho chính (R-02-01-32).</summary>
    public const string MainWarehouseName = "Kho chính";

    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; K77 đặt = Id khách sạn vừa thêm; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã kho — <see cref="MainWarehouseCode"/> cho Kho chính; duy nhất trong khách sạn.</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho — duy nhất trong khách sạn.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang dùng (true) / ngừng (false) — mặc định bật.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — K77: người đang đăng nhập; dữ liệu nạp 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}
