using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Sản phẩm (MOD-02 · F11) — bảng DO MODULE KHÁC SỞ HỮU; ở module MeasureUnit chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>Product.UnitId</c> (R-01-03-10, DC-12, luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-02). Bảng vật lý do script cài đặt của MOD-02 tạo; hồ sơ tách theo khách sạn (<see cref="HotelId"/>, A-10, BR-M02-002).
/// <para>Cột theo <c>_architecture/sql-table/Product.sql</c>; bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class Product : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã sản phẩm — duy nhất trong khách sạn.</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm — duy nhất trong khách sạn.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính (MOD-01 — <see cref="Unit.Id"/>); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 (chỉ mục <c>IX_Product_UnitId</c>); khoá khi còn StockMovement / TransactionItem (BR-M02-157).</summary>
    public int UnitId { get; set; }

    /// <summary>Giá bán 0..9,999,999,999,999 (0 được phép: hàng tặng).</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Giá nhập tham khảo.</summary>
    [Precision(15, 2)]
    public decimal ImportPrice { get; set; }

    /// <summary>Ngưỡng cảnh báo tồn tối thiểu; NULL = không đặt.</summary>
    [Precision(10, 2)]
    public decimal? MinimumInventory { get; set; }

    /// <summary>Ngưỡng tồn tối đa; NULL = không đặt.</summary>
    [Precision(10, 2)]
    public decimal? MaximumInventory { get; set; }

    /// <summary>true = MOD-12 theo dõi tồn kho; KHÔNG có mặc định (D92, BR-M02-164).</summary>
    public bool UseWarehouse { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false); mặc định bật (xoá chỉ là Ngừng sử dụng — OQ-M02-001).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
