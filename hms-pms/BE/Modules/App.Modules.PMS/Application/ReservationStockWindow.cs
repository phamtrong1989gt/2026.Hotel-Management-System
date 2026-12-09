namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả quét Tồn theo THỜI ĐIỂM trên MỘT cửa sổ (Reservation decisions #104): thời điểm ít phòng trống nhất (Tồn có thể ÂM), số phòng dùng được / bị giữ tại thời điểm đó,
/// nhu cầu lớn nhất và có thiếu phòng không (nhu cầu &gt; phòng trống ở một thời điểm nào đó).
/// </summary>
/// <param name="Evaluated">Cửa sổ có ít nhất một thời điểm được xét (khi có nhu cầu: thời điểm có nhu cầu &gt; 0).</param>
/// <param name="TotalRooms">Phòng dùng được (trừ khoá) tại thời điểm ít trống nhất.</param>
/// <param name="HeldRooms">Phòng-đơn thuê ngày đang giữ tại thời điểm đó.</param>
/// <param name="Available">Phòng trống nhỏ nhất = TotalRooms − HeldRooms (có thể âm).</param>
/// <param name="Requested">Nhu cầu lớn nhất ở một thời điểm (0 khi không có nhu cầu).</param>
/// <param name="Short">Có thời điểm nhu cầu &gt; phòng trống.</param>
/// <param name="ShortAt">Thời điểm thiếu ĐẦU TIÊN (null khi đủ).</param>
public sealed record ReservationStockWindow(bool Evaluated, int TotalRooms, int HeldRooms, int Available, int Requested, bool Short, DateTime? ShortAt);
