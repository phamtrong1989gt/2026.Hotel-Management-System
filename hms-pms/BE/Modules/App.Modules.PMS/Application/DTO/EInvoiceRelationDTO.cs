using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mắt của chuỗi quan hệ (R-09-03-19, M11).</summary>
public class EInvoiceRelationDTO
{
    /// <summary>Mã hoá đơn.</summary>
    public int Id { get; set; }

    /// <summary>Số hoá đơn / nháp.</summary>
    public string DisplayNumber { get; set; } = string.Empty;

    /// <summary>Hoá đơn gốc của chuỗi.</summary>
    public bool IsOriginal { get; set; }

    /// <summary>Loại quan hệ.</summary>
    public EInvoiceRelationType? RelationType { get; set; }

    /// <summary>Tên loại.</summary>
    public string RelationTypeName { get; set; } = string.Empty;

    /// <summary>Trạng thái.</summary>
    public EInvoiceStatus Status { get; set; }

    /// <summary>Ngày ký.</summary>
    public DateTime? SignedAt { get; set; }

    /// <summary>Lý do.</summary>
    public string? RelationReason { get; set; }
}
