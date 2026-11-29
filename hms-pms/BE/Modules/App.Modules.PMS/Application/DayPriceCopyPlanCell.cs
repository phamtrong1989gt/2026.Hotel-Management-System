namespace App.Modules.PMS.Application;

/// <summary>Một ô của bảng sao chép giá đã tính (kết quả thuần của <see cref="DayPriceCopyPlanner"/>).</summary>
/// <param name="RoomTypeId">Loại phòng.</param>
/// <param name="SourceDate">Ngày nguồn.</param>
/// <param name="TargetDate">Ngày đích.</param>
/// <param name="SourcePrice">Giá nguồn; trống = nguồn chưa có bản ghi.</param>
/// <param name="TargetPrice">Giá đích hiện có; trống = đích chưa có bản ghi.</param>
/// <param name="NewPrice">Giá mới; trống khi bỏ qua trước bước tính giá.</param>
/// <param name="Status">Mã trạng thái (<see cref="DayPriceCopyStatus"/>).</param>
public sealed record DayPriceCopyPlanCell(int RoomTypeId, DateTime SourceDate, DateTime TargetDate, decimal? SourcePrice, decimal? TargetPrice, decimal? NewPrice, string Status);
