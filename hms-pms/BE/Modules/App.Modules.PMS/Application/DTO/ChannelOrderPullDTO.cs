namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả «Kéo ngay».</summary>
public class ChannelOrderPullDTO
{
    public int NewOrders { get; set; }

    /// <summary>Đang có lượt kéo khác — không chạy thêm.</summary>
    public bool Busy { get; set; }
}
