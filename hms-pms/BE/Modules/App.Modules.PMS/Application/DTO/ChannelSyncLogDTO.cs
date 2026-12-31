using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng nhật ký — KHÔNG có dữ liệu gửi nhận (R-16-08-4).</summary>
public class ChannelSyncLogDTO
{
    public int Id { get; set; }

    public DateTime At { get; set; }

    public EChannelSyncOp Op { get; set; }

    public string User { get; set; } = string.Empty;

    public string Range { get; set; } = string.Empty;

    public int Cells { get; set; }

    public EChannelSyncResult Result { get; set; }

    public string? Message { get; set; }
}
