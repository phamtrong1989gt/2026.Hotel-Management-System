using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc chi tiết một khoản của «Tiền trong ca» (GET GetCashLines; decisions #41): chỉ đọc, ca đang mở của CHÍNH người gọi (không nhận mã ca), mới nhất trước, phân trang ở máy chủ (50 / tối đa 100).</summary>
public class ShiftCashLinesCommand : BaseSearchPagedCommand
{
    /// <summary>Loại khoản: 0 = thu tiền mặt của khách · 1 = hoàn tiền cho khách · 2 = nộp két · 3 = chi tiền mặt.</summary>
    public int Kind { get; set; }
}
