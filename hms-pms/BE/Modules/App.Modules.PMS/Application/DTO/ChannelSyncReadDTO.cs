namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncReadDTO
{
    public DateTime ReadAt { get; set; }

    /// <summary>Câu cảnh báo khi chỉ đọc được một phần; trống = đọc đủ. Không dùng <c>message</c> của phản hồi: lõi tự điền câu thành công ở đó.</summary>
    public string? Warning { get; set; }

    public List<ChannelSyncHeldDTO> Cells { get; set; } = [];
}
