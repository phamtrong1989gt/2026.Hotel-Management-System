using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Một ô giá bị đổi trong một lệnh ghi — giữ giá trị cũ / mới để ghi nhật ký và tính phạm vi sự kiện.</summary>
/// <param name="Cell">Bản ghi ô (Id của ô tạo mới có sau khi lưu).</param>
/// <param name="OldPrice">Giá cũ; trống = ô vừa tạo.</param>
/// <param name="OldIsNet">Cờ NET cũ.</param>
/// <param name="NewPrice">Giá mới; trống = ô bị xoá.</param>
/// <param name="NewIsNet">Cờ NET mới.</param>
public sealed record DayPriceChange(TicketPriceForDay Cell, decimal? OldPrice, bool? OldIsNet, decimal? NewPrice, bool? NewIsNet);
