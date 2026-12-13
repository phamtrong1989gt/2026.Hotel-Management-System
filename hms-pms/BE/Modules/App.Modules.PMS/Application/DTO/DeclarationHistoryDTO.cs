using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng lịch sử đổi trạng thái của hồ sơ (M2 — R-07-01-43); <see cref="Detail"/> chỉ chứa mã.</summary>
public class DeclarationHistoryDTO
{
    /// <summary>Mã dòng.</summary>
    public int Id { get; set; }

    /// <summary>Trạng thái trước (trống khi tạo mới / sự kiện không đổi trạng thái).</summary>
    public EStayDeclarationStatus? FromStatus { get; set; }

    /// <summary>Trạng thái sau.</summary>
    public EStayDeclarationStatus ToStatus { get; set; }

    /// <summary>Mã nguyên nhân.</summary>
    public string Trigger { get; set; } = string.Empty;

    /// <summary>Nhãn nguyên nhân.</summary>
    public string TriggerName { get; set; } = string.Empty;

    /// <summary>Lô xuất liên quan.</summary>
    public int? ExportId { get; set; }

    /// <summary>Chi tiết (mã).</summary>
    public string? Detail { get; set; }

    /// <summary>Thời điểm.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người thực hiện (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người thực hiện.</summary>
    public string? CreatedUserName { get; set; }
}
