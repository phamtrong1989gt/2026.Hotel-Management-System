using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng kho TỰ SINH của màn đối soát M5 / hộp M6 (F-12-05 R-12-05-21, 22): dòng kho + giao dịch nguồn (đọc một lượt mỗi trang); mã dòng chi tiết không tìm thấy ⇒ các ô nguồn null, <see cref="SourceKind"/> null («-»).
/// </summary>
public class StockReconciliationDTO
{
    /// <summary>Id dòng kho.</summary>
    public int Id { get; set; }

    /// <summary>Ngày.</summary>
    public DateTime Date { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Kho.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tên kho.</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng.</summary>
    public bool WarehouseActive { get; set; } = true;

    /// <summary>Loại (Import / Export).</summary>
    public EStockMovementType Type { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Nguồn dòng (tính ra).</summary>
    public EStockSourceKind? SourceKind { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Mã dòng chi tiết giao dịch.</summary>
    public int? ReferenceTransactionItemId { get; set; }

    /// <summary>Mã giao dịch nguồn.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Ngày hệ thống của giao dịch.</summary>
    public DateTime? TransactionDate { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Số lượng dòng chi tiết (có dấu).</summary>
    public decimal? ItemQuantity { get; set; }

    /// <summary>Trang của giao dịch (100 = đã huỷ).</summary>
    public int? Page { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người ghi (tên).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
}
