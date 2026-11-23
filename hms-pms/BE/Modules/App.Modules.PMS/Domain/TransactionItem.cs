using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng chi tiết sản phẩm của một giao dịch dịch vụ BillType 1 (MOD-08 · F01, F02, F04, F08; đổi tên từ BillItem của bản cũ); CHỈ GHI THÊM (INV-01, BR-M08-002). Bảng DO MODULE KHÁC SỞ HỮU (MOD-08, sinh sau); ở module <see cref="Warehouse"/>
/// chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>TransactionItem.WarehouseId</c> (R-02-16-12/14, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-08). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M08-001):
/// cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/TransactionItem.sql</c> (bảng nhật ký AUD2: chỉ <c>CreatedDate</c> / <c>CreatedUser</c>). Bảng KHÔNG có khoá ngoại vật lý (A-60). <see cref="WarehouseId"/> cho phép NULL (MOD-12 đọc trống là Kho chính) —
/// hàng NULL không tính vào số đếm tham chiếu.</para>
/// </summary>
public class TransactionItem : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến, cùng khách sạn với giao dịch cha (BR-M08-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Giao dịch cha.</summary>
    public int TransactionId { get; set; }

    /// <summary>Sản phẩm (MOD-02) cùng khách sạn.</summary>
    public int ProductId { get; set; }

    /// <summary>Snapshot tên sản phẩm lúc bán (DC-05) — không rỗng, đã bỏ khoảng trắng đầu / cuối.</summary>
    [MaxLength(200)]
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Snapshot kho của dòng bán (<see cref="Warehouse.Id"/>): chép từ kho của dịch vụ; NULL = Kho chính (BR-M08-225); bất biến; không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Kho (chỉ mục <c>IX_TransactionItem_WarehouseId</c>); hàng NULL không tính.</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Số lượng — khác 0; âm khi đối trừ hoặc điều chỉnh (BR-M08-049, BR-M08-062).</summary>
    [Precision(10, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Giá tại thời điểm bán; dòng đối trừ giữ giá của dòng gốc.</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Thành tiền = Giá × Số lượng làm tròn về đồng nguyên (BR-M08-044).</summary>
    [Precision(15, 2)]
    public decimal Total { get; set; }

    /// <summary>Thời điểm ghi (AUD2).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (AUD2) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }
}
