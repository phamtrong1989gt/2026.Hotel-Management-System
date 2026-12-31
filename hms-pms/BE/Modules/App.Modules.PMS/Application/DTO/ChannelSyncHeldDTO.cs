namespace App.Modules.PMS.Application.DTO;

/// <summary>Số Hotel Link đang giữ của một ô; <see cref="Channel"/> trống = Hotel Link không trả ngày đó (chưa biết, khác 0).</summary>
public class ChannelSyncHeldDTO
{
    public int RoomTypeId { get; set; }

    public DateTime Date { get; set; }

    public int? Channel { get; set; }

    public string? Error { get; set; }
}
