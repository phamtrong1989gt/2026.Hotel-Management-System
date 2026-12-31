using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tìm nhật ký Hotel Link phân trang (R-16-08-5). <c>[SearchIgnore]</c> = tên ô khác tên cột, dịch vụ ghép thêm; tên khớp <c>param</c> của ô lọc ở cột.</summary>
public class ChannelSyncLogSearchPagedCommand : BaseSearchPagedCommand
{
    [SearchIgnore]
    public DateTime? AtFrom { get; set; }

    [SearchIgnore]
    public DateTime? AtTo { get; set; }

    [SearchIgnore]
    public EChannelSyncOp? Op { get; set; }

    /// <summary>Id người chạy; 0 = Tự động.</summary>
    [SearchIgnore]
    public int? User { get; set; }

    public EChannelSyncResult? Result { get; set; }

    [SearchIgnore]
    public string? Range { get; set; }

    public string? Message { get; set; }
}
