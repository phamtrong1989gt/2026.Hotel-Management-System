namespace App.Modules.PMS.Application.DTO;

/// <summary>Chi tiết một hồ sơ khai báo (M2 — R-07-01-43): mọi cột trừ Id khách sạn + lô xuất gần nhất (MỘT đối tượng). Lịch sử đọc qua <c>SearchHistory</c> (R88 — không nhúng danh sách con).</summary>
public class DeclarationDetailDTO : DeclarationItemDTO
{
    /// <summary>Người xác nhận Đã khai báo.</summary>
    public int? DeclaredBy { get; set; }

    /// <summary>Phiên bản nội dung lúc xác nhận.</summary>
    public int? DeclaredContentVersion { get; set; }

    /// <summary>Mốc tính hạn.</summary>
    public DateTime? DeadlineBasisAt { get; set; }

    /// <summary>Thời điểm Check-in bị hoàn tác.</summary>
    public DateTime? CheckinRevertedAt { get; set; }

    /// <summary>Thời điểm dọn dữ liệu cá nhân.</summary>
    public DateTime? PersonalDataClearedAt { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Tên người xác nhận Đã khai báo.</summary>
    public string? DeclaredByName { get; set; }

    /// <summary>Tên người tạo.</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Tên người sửa gần nhất.</summary>
    public string? UpdatedUserName { get; set; }

    /// <summary>Lô xuất gần nhất (trống khi chưa xuất).</summary>
    public DeclarationExportBatchDTO? LastExport { get; set; }
}
