using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Sổ biến động kho (MOD-12 · F01…F07) — dòng Nhập kho / Xuất kho / Điều chỉnh kiểm kê theo (kho, sản phẩm); CHỈ GHI THÊM (INV-01, BR-M12-002). Bảng DO MODULE KHÁC SỞ HỮU (MOD-12, sinh sau); ở module <see cref="Warehouse"/> chỉ là mô hình CHỈ ĐỌC
/// để đếm tham chiếu <c>StockMovement.WarehouseId</c> (R-02-16-12/14, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-12). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M12-001): cài <see cref="IHotelScoped"/>,
/// repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/StockMovement.sql</c> (bảng nhật ký AUD2: chỉ <c>CreatedDate</c> / <c>CreatedUser</c>, không có <c>UpdatedDate</c> / <c>UpdatedUser</c> / <c>Status</c>); kiểu <c>tinyint</c> có enum thì dùng <see cref="EStockMovementType"/> (enums.md).
/// Bảng KHÔNG có khoá ngoại vật lý (A-60). Tồn kho KHÔNG lưu — luôn tính ra từ bảng này (BR-M12-003).</para>
/// </summary>
public class StockMovement : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến, bằng khách sạn của sản phẩm và của kho (BR-M12-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Sản phẩm (MOD-02) cùng khách sạn có UseWarehouse true lúc ghi (BR-M12-005).</summary>
    public int ProductId { get; set; }

    /// <summary>Kho mà dòng làm đổi tồn (<see cref="Warehouse.Id"/>), cùng khách sạn (BR-M12-080); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Kho (chỉ mục <c>IX_StockMovement_WarehouseId</c>).</summary>
    public int WarehouseId { get; set; }

    /// <summary>Loại dòng sổ kho (BR-M12-004).</summary>
    public EStockMovementType Type { get; set; }

    /// <summary>Số lượng — Nhập / Xuất lớn hơn 0; Điều chỉnh khác 0 (âm giảm tồn, dương tăng tồn); tối đa 9,999,999.999.</summary>
    [Precision(10, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Ngày ghi (ngày thuần, giờ 00:00:00 — BR-M12-006).</summary>
    public DateTime Date { get; set; }

    /// <summary>Dòng chi tiết giao dịch nguồn — chỉ có với dòng Xuất / Nhập tự sinh (BR-M12-010); NULL với dòng thủ công.</summary>
    public int? ReferenceTransactionItemId { get; set; }

    /// <summary>Phiếu chuyển kho — chỉ có với hai dòng (Xuất + Nhập) của một phiếu chuyển kho (BR-M12-010, BR-M12-087); NULL ở dòng khác.</summary>
    public int? TransferId { get; set; }

    /// <summary>
    /// Phiếu nhập kho (F-12-03, A-197) — có với dòng <c>Import</c> khi lập phiếu và dòng <c>Export</c> đối ứng khi huỷ phiếu; NULL ở mọi dòng khác (<c>CK_StockMovement_Receipt</c>: chỉ đi với Import / Export không có <c>TransferId</c> và <c>ReferenceTransactionItemId</c>).
    /// Chỉ mục duy nhất lọc <c>UX_StockMovement_StockReceiptId_ProductId_Type</c>: mỗi (phiếu, sản phẩm) tối đa một Import và một Export.
    /// </summary>
    public int? StockReceiptId { get; set; }

    /// <summary>Ghi chú — bắt buộc với Điều chỉnh (BR-M12-033), ≤ 500.</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Thời điểm ghi (AUD2) — giờ Việt Nam (BR-M12-007).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (AUD2) — 0 = Hệ thống (A-59, BR-M12-079).</summary>
    public int CreatedUser { get; set; }
}

/// <summary>Loại dòng sổ kho (<c>tinyint</c>; MOD-12, BR-M12-004, enums.md; giá trị mới chỉ thêm ở cuối, không đổi số — CR-02).</summary>
public enum EStockMovementType : byte
{
    /// <summary>Nhập kho — số lượng lớn hơn 0, cộng vào tồn.</summary>
    [Display(Name = "Nhập kho")]
    Import = 0,

    /// <summary>Xuất kho — số lượng lưu số dương, trừ khi tính tồn.</summary>
    [Display(Name = "Xuất kho")]
    Export = 1,

    /// <summary>Điều chỉnh kiểm kê — số lượng khác 0, có dấu.</summary>
    [Display(Name = "Điều chỉnh")]
    Adjustment = 2,
}
