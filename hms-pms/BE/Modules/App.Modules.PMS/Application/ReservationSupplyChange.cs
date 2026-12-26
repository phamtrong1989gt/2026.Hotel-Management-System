using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Thay đổi làm GIẢM số phòng bán sắp ghi (đề bài «tồn phòng» 2026-12-26; F-02-05 R-02-05-10, F-02-06 R-02-06-13, F-06-03 R-06-03-18 mục d) — đầu vào của <see cref="ReservationStockTimeline.SupplyCut"/>
/// và <see cref="IReservationAvailability.CheckSupplyCutAsync"/>. Ba nhóm, mỗi nhóm một cách làm phòng rời / bị khoá khỏi tập bán.
/// </summary>
/// <param name="RemovedRoomIds">Phòng sắp NGỪNG SỬ DỤNG hoặc XOÁ: rời tập bán; phòng-đơn đã xếp vào phòng đó tính về loại ĐÃ ĐẶT (<see cref="ReservationStockTimeline.StockTypeOf"/> tự rơi về <c>RoomTypeId</c>).</param>
/// <param name="RetypedRoomIds">Phòng sắp ĐỔI LOẠI: rời loại CŨ cùng các phòng-đơn đã xếp vào nó (đơn đi theo phòng); loại đích không cần biết (chỉ làm tăng chỗ của loại đích).</param>
/// <param name="AddedBlocks">Khoá sắp ghi (CHƯA lưu: chỉ cần <c>RoomId</c>, <c>StartDate</c>, <c>PlannedEndDate</c>; <c>ActualEndDate</c> để trống).</param>
public sealed record ReservationSupplyChange(
    IReadOnlyCollection<int> RemovedRoomIds,
    IReadOnlyCollection<int> RetypedRoomIds,
    IReadOnlyCollection<RoomBlock> AddedBlocks);
