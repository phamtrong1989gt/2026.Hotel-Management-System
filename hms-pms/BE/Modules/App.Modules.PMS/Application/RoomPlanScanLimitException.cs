using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phạm vi đọc của Sơ đồ phòng vượt trần (một tầng &gt; <see cref="RoomPlanRules.MaxGroupScan"/> · cả khách sạn &gt; <see cref="RoomPlanRules.MaxSummaryScan"/>) — review #29, A-131(2):
/// trả lỗi rõ (<see cref="RoomPlanRules.CodeScanLimit"/>) thay vì cắt im lặng làm sai ô đếm / trang. Chỉ ném trong <c>RoomPlanService</c>, bắt ngay ở action đọc.
/// </summary>
public sealed class RoomPlanScanLimitException : Exception
{
    /// <summary>Hàm làm gì: dựng lỗi với câu <see cref="RoomPlanRules.MsgScanLimit"/>. Tham số: <paramref name="cap"/> — trần đã vượt. Tác dụng phụ: không.</summary>
    /// <param name="cap">Trần số phòng.</param>
    public RoomPlanScanLimitException(int cap)
        : base(string.Format(CultureInfo.InvariantCulture, RoomPlanRules.MsgScanLimit, cap)) => Cap = cap;

    /// <summary>Trần số phòng đã vượt.</summary>
    public int Cap { get; }

    /// <summary>Mã lỗi cho FE / log.</summary>
    public string Code => RoomPlanRules.CodeScanLimit;
}
