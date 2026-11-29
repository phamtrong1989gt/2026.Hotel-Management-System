using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Sản phẩm (MOD-02 · F-02-11, module Product) — hàng hoá bán kèm của MỘT khách sạn, gắn dịch vụ <c>BillType</c> 1 qua <see cref="ProductsService"/>. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M02-002):
/// cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục (A-84). Module MeasureUnit đếm <c>UnitId</c> (R-01-03-10, DC-12) qua cùng repository.
/// <para>Cột theo <c>_architecture/sql-table/Product.sql</c>; bảng KHÔNG có khoá ngoại vật lý (A-60). Xoá thật khi không còn tham chiếu (R-02-11-19); nếu còn thì chỉ Ngừng sử dụng.</para>
/// </summary>
public class Product : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã sản phẩm — duy nhất trong khách sạn; thứ tự mặc định của danh sách (R-02-11-24).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm — duy nhất trong khách sạn.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính (MOD-01 — <see cref="Unit.Id"/>); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 (chỉ mục <c>IX_Product_UnitId</c>); khoá khi sản phẩm còn tham chiếu (R-02-11-6).</summary>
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

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false); mặc định bật (R-02-11-15).</summary>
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
