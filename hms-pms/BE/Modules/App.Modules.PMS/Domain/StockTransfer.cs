using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phiếu chuyển kho — một sản phẩm từ kho nguồn sang kho đích (MOD-12 · F07); CHỈ GHI THÊM (BR-M12-088). Bảng DO MODULE KHÁC SỞ HỮU (MOD-12, sinh sau); ở module <see cref="Warehouse"/> chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>StockTransfer.FromWarehouseId</c> + <c>StockTransfer.ToWarehouseId</c> (HAI cột kho — R-02-16-12/14, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-12). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M12-001):
/// cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/StockTransfer.sql</c> (bảng nhật ký AUD2: chỉ <c>CreatedDate</c> / <c>CreatedUser</c>). Bảng KHÔNG có khoá ngoại vật lý (A-60); ràng buộc <c>CK_StockTransfer_Warehouses</c> đảm bảo kho nguồn khác kho đích
/// nên một phiếu không bao giờ tính hai lần cho cùng một kho.</para>
/// </summary>
public class StockTransfer : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY) — số phiếu, bằng <c>TransferId</c> của hai dòng kho (BR-M12-087).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến (BR-M12-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Kho nguồn (<see cref="Warehouse.Id"/>), đang Sử dụng hoặc đã Ngừng sử dụng lúc ghi (BR-M12-086); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Kho (chỉ mục <c>IX_StockTransfer_FromWarehouseId</c>).</summary>
    public int FromWarehouseId { get; set; }

    /// <summary>Kho đích (<see cref="Warehouse.Id"/>), đang Sử dụng lúc ghi, khác kho nguồn (BR-M12-086); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Kho (chỉ mục <c>IX_StockTransfer_ToWarehouseId</c>).</summary>
    public int ToWarehouseId { get; set; }

    /// <summary>Sản phẩm (MOD-02) cùng khách sạn (BR-M12-086).</summary>
    public int ProductId { get; set; }

    /// <summary>Số lượng chuyển — lớn hơn 0, tối đa 9,999,999.999.</summary>
    [Precision(10, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Ngày chuyển (ngày thuần, giờ 00:00:00 — BR-M12-006, BR-M12-087).</summary>
    public DateTime Date { get; set; }

    /// <summary>Ghi chú — ≤ 500 (BR-M12-087).</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Thời điểm ghi (AUD2) — giờ Việt Nam (BR-M12-007).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm Lưu (AUD2) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }
}
