namespace App.Modules.PMS.Application;

/// <summary>
/// Một loại phòng bị THIẾU chỗ sau thay đổi làm giảm phòng bán (kết quả của <see cref="ReservationStockTimeline.SupplyCut"/> / <see cref="IReservationAvailability.CheckSupplyCutAsync"/>):
/// từ <paramref name="FirstShortAt"/> trở đi có lúc số phòng còn bán được nhỏ hơn số phòng đang được giữ chỗ, và tệ hơn so với trước thay đổi.
/// </summary>
/// <param name="RoomTypeId">Loại phòng thiếu.</param>
/// <param name="RoomTypeName">Tên loại phòng (cho câu báo).</param>
/// <param name="FirstShortAt">Mốc thiếu SỚM nhất.</param>
/// <param name="ShortBy">Số phòng thiếu lớn nhất trên các mốc thiếu.</param>
public sealed record ReservationSupplyShortage(int RoomTypeId, string RoomTypeName, DateTime FirstShortAt, int ShortBy);
