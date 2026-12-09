using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm lịch sử của MỘT hồ sơ (con 1-N — R88, R-07-01-43).</summary>
public class DeclarationHistorySearchCommand : BaseSearchPagedCommand
{
    /// <summary>Hồ sơ cha (bắt buộc).</summary>
    public int StayDeclarationId { get; set; }
}
