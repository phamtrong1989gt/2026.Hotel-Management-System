namespace App.Modules.PMS.Application;

/// <summary>
/// Một khoảng THỜI ĐIỂM nửa mở [<see cref="From"/>, <see cref="To"/>) kèm số phòng cần (<see cref="Count"/>) — nhu cầu giữ chỗ của một dòng lệnh khi kiểm Tồn theo khoảng thời gian
/// (ĐỔI 2026-12-04 theo dev, Reservation decisions #104). <see cref="To"/> đã gồm đệm dọn CF-17.
/// </summary>
/// <param name="From">Từ (gồm).</param>
/// <param name="To">Đến (không gồm).</param>
/// <param name="Count">Số phòng cần trong khoảng.</param>
public readonly record struct ReservationStockSpan(DateTime From, DateTime To, int Count = 1);
