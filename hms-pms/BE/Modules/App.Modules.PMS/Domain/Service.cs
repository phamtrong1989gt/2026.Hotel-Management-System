using System.ComponentModel.DataAnnotations;
using PTCore.Common;
using Microsoft.EntityFrameworkCore;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dịch vụ (MOD-02 · F-02-10, module Service #15) — danh mục dịch vụ CỤ THỂ của MỘT khách sạn (Revenue / Payment). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M02-002): cài <see cref="IHotelScoped"/>,
/// repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục (A-84 mục 4). Trước module #15 đây là mô hình CHỈ ĐỌC để các module khác đếm <c>Service.UnitId</c> / <c>ServiceTypeId</c> / <c>WarehouseId</c> (DC-12, luật B1–B2).
/// <para>Cột theo <c>_architecture/sql-table/Service.sql</c>; kiểu <c>tinyint</c> có enum thì dùng <see cref="EBillType"/> (enums.md). Bảng KHÔNG có khoá ngoại vật lý (A-60). <see cref="UnitId"/> cho phép NULL (dịch vụ Nature 1) — hàng NULL không tính vào số đếm tham chiếu.
/// Mã duy nhất theo <c>(HotelId, Code)</c> và Tên duy nhất theo <c>(HotelId, Name)</c> (R-02-10-3).</para>
/// </summary>
public class Service : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Loại dịch vụ cùng khách sạn — không đổi khi sửa.</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Mã dịch vụ — duy nhất trong khách sạn.</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ — duy nhất trong khách sạn.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính (MOD-01 — <see cref="Unit.Id"/>); NULL ở dịch vụ Nature 1 (BR-M02-154); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 (chỉ mục <c>IX_Service_UnitId</c>).</summary>
    public int? UnitId { get; set; }

    /// <summary>Giá niêm yết 0..9,999,999,999,999.</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Thuế suất (%) — tự do 0..100, tối đa 2 chữ số thập phân (A-87, dev 2026-11-22; thay luật «chỉ 0, 5, 8, 10» CHO RIÊNG Service); DDL <c>CK_Service_TaxRate</c>.</summary>
    [Precision(5, 2)]
    public decimal TaxRate { get; set; }

    /// <summary>Phí dịch vụ 0..100.</summary>
    [Precision(5, 2)]
    public decimal ServiceCharge { get; set; }

    /// <summary>true = giá nhập đã gồm thuế và phí.</summary>
    public bool IsNET { get; set; }

    /// <summary>Cách ghi bill: mặc định / theo từng sản phẩm (BR-M02-062).</summary>
    public EBillType BillType { get; set; }

    /// <summary>Cho phép sửa giá khi bán.</summary>
    public bool IsAllowEditPrice { get; set; }

    /// <summary>Dịch vụ giảm giá toàn đơn.</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>Tiền mặt (gắn ca, INV-18); KHÔNG có mặc định (D92, BR-M02-162).</summary>
    public bool IsCash { get; set; }

    /// <summary>Bắt buộc PaymentRef khi MOD-08 ghi (D88, BR-M02-143).</summary>
    public bool RequirePaymentRef { get; set; }

    /// <summary>Kho (tham chiếu Warehouse) — chỉ khi <see cref="BillType"/> = BillItems; NULL = Kho chính (BR-M02-166).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Hiệu lực từ ngày — chỉ cho dịch vụ giảm giá (BR-M02-165).</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Hiệu lực đến ngày — chỉ cho dịch vụ giảm giá; không nhỏ hơn <see cref="ValidFrom"/>.</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false); mặc định bật.</summary>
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

/// <summary>Cách ghi bill của dịch vụ (<c>tinyint</c>; MOD-02, BR-M02-062, enums.md ◐ tên giá trị do AI đặt).</summary>
public enum EBillType : byte
{
    /// <summary>Ghi một dòng theo dịch vụ.</summary>
    [Display(Name = "Mặc định")]
    Default = 0,

    /// <summary>Ghi theo từng sản phẩm gắn dịch vụ (<c>ProductsService</c>).</summary>
    [Display(Name = "Theo từng sản phẩm")]
    BillItems = 1,
}
