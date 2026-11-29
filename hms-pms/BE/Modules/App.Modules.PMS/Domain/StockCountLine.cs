using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng phiếu kiểm kê (MOD-12 · F04, F06) — mỗi dòng một sản phẩm của phiếu <see cref="StockCount"/>. Bảng DO MODULE KHÁC SỞ HỮU (MOD-12, sinh sau); ở module Sản phẩm chỉ là mô hình CHỈ ĐỌC
/// để đếm tham chiếu <c>StockCountLine.ProductId</c> (R-02-11-6 / 19 / 20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-12). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M12-001): cài <see cref="IHotelScoped"/>,
/// repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/StockCountLine.sql</c>; kiểu <c>tinyint</c> có enum thì dùng <see cref="EStockCountLineResult"/> (enums.md). Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class StockCountLine : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Phiếu kiểm kê cha (<see cref="StockCount.Id"/>).</summary>
    public int StockCountId { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bằng khách sạn của phiếu và của sản phẩm (BR-M12-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Sản phẩm của dòng (<see cref="Product.Id"/>); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Sản phẩm (chỉ mục <c>IX_StockCountLine_ProductId</c>).</summary>
    public int ProductId { get; set; }

    /// <summary>Tồn dự kiến lúc thêm dòng / lấy lại tồn; có thể âm (BR-M12-052).</summary>
    [Precision(15, 3)]
    public decimal ExpectedStock { get; set; }

    /// <summary>Số đếm; trống tới khi người dùng nhập (BR-M12-031).</summary>
    [Precision(10, 3)]
    public decimal? CountedQuantity { get; set; }

    /// <summary>Giá bán sản phẩm chép vào dòng lúc thêm dòng (BR-M12-081).</summary>
    [Precision(15, 2)]
    public decimal UnitPrice { get; set; }

    /// <summary>Kết quả ghi của dòng; mặc định Chưa ghi.</summary>
    public EStockCountLineResult Result { get; set; } = EStockCountLineResult.NotPosted;

    /// <summary>Tồn đọc dưới khoá ở lần ghi gần nhất (BR-M12-054).</summary>
    [Precision(15, 3)]
    public decimal? StockAtPosting { get; set; }

    /// <summary>Lệch = số đếm trừ tồn lúc ghi (BR-M12-054).</summary>
    [Precision(15, 3)]
    public decimal? Difference { get; set; }

    /// <summary>Dòng sổ kho Điều chỉnh đã ghi — chỉ có khi <see cref="Result"/> là Đã ghi (BR-M12-035).</summary>
    public int? StockMovementId { get; set; }

    /// <summary>Thông điệp của lần ghi gần nhất, ≤ 500.</summary>
    [MaxLength(500)]
    public string? ResultMessage { get; set; }

    /// <summary>Ghi chú của dòng, ≤ 400 (BR-M12-033).</summary>
    [MaxLength(400)]
    public string? Note { get; set; }

    /// <summary>Thời điểm thêm dòng (AUD4), giờ Việt Nam.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người thêm dòng — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
