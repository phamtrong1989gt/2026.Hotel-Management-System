using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh phân trang bảng «Chi chờ xác nhận» (GET SearchPending; M1 tab 2; R-10-08-25 / 26): chỉ trang / cỡ trang, không lọc — máy chủ luôn sắp <c>CreatedDate</c> tăng dần (cũ nhất trước).</summary>
public class ShiftCashMovementPendingSearchPagedCommand : BaseSearchPagedCommand
{
}
