namespace App.Modules.PMS.Application.DTO;

/// <summary>Người đã có dòng trong nhật ký (cho ô lọc); 0 = Tự động.</summary>
public class ChannelSyncLogUserDTO
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
