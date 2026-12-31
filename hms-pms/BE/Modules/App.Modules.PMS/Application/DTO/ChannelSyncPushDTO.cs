namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncPushDTO
{
    public bool Test { get; set; }

    public int Pushed { get; set; }

    public int Matched { get; set; }

    public int Rejected { get; set; }

    public int NotSent { get; set; }

    public int Tested { get; set; }

    /// <summary>Câu chung của lượt đẩy không trọn; trống = lý do nằm ở từng ô. Không dùng <c>message</c> của phản hồi: lõi tự điền câu thành công ở đó.</summary>
    public string? Warning { get; set; }

    public List<ChannelSyncPushCellDTO> Cells { get; set; } = [];
}
