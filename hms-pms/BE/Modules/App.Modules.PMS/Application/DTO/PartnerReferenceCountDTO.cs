namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi của MỘT bảng đang tham chiếu một đối tác (<c>CountReferences</c> — hộp xoá M3).</summary>
public class PartnerReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi tham chiếu.</summary>
    public int Count { get; set; }
}
