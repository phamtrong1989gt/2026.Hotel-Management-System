using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng biến động kho (hộp M8 — R-15-09-22).</summary>
public class OperationsReportStockMovementRowDTO
{
    /// <summary>Id dòng.</summary>
    public int Id { get; set; }

    /// <summary>Ngày.</summary>
    public DateTime Date { get; set; }

    /// <summary>Loại.</summary>
    public EStockMovementType Type { get; set; }

    /// <summary>Nhãn loại (Nhập / Xuất / Điều chỉnh).</summary>
    public string TypeLabel { get; set; } = string.Empty;

    /// <summary>Kho.</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Ghi chú (chỉ màn — không xuất / in).</summary>
    public string? Note { get; set; }

    /// <summary>Giao dịch liên kết («-» khi không có).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi (lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }
}
