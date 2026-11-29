namespace App.Modules.PMS.Persistence;

/// <summary>Số đếm gom của các mốc CÙNG loại trong một tiêu đề phụ phí: số mốc và số giờ nhỏ nhất (nền của số đếm trên tab và cảnh báo thiếu mốc — R-04-03-27/31).</summary>
/// <param name="Count">Số mốc.</param>
/// <param name="MinHour">Số giờ nhỏ nhất.</param>
public readonly record struct TicketPriceEALItemTypeSummary(int Count, int MinHour);
