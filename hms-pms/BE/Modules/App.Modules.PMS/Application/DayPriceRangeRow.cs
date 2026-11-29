namespace App.Modules.PMS.Application;

/// <summary>Một dòng kết quả tra giá theo khoảng: đúng một dòng cho mỗi cặp (loại phòng, ngày), không có thông điệp (R-04-01-44).</summary>
/// <param name="RoomTypeId">Loại phòng.</param>
/// <param name="Date">Ngày.</param>
/// <param name="Price">Giá (kể cả 0); trống khi thiếu giá.</param>
/// <param name="IsNET">Cờ NET của ô.</param>
/// <param name="Reason">Lý do thiếu giá; trống khi có giá.</param>
public sealed record DayPriceRangeRow(int RoomTypeId, DateTime Date, decimal? Price, bool? IsNET, string? Reason);
