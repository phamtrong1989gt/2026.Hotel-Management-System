using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc bảng «Giao dịch của ca» (GET SearchTransactions; R-10-05-28): chỉ đọc, sắp giờ ghi tăng dần, phân trang ở máy chủ (50 / tối đa 100).</summary>
public class ShiftTransactionSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Mã ca.</summary>
    public int? ShiftId { get; set; }
}
