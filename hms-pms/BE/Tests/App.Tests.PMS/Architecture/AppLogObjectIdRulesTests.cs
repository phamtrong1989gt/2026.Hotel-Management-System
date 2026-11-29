using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// "Nhật ký ghi ĐÚNG Id đối tượng" (R69, LOG-01 / LOG-02) cho mã của PHẦN MỀM PMS — luật ở <see cref="LogObjectIdRulesBase"/> (lõi). Mọi lời gọi <c>AddLogAsync(…)</c> hiện đều ghi Id của CHÍNH bản ghi
/// (<c>data.Id</c> / <c>existing.Id</c> / <c>entity.Id</c> của <c>GuestClassService</c>) không cần <c>Allow</c>; dịch vụ CON ghi theo CHA (<c>AddLogAsync("{Cha}", x.{Cha}Id, …)</c>) phải khai ở <see cref="Allow"/>
/// kèm lý do (wiring #5 mục 3 của bộ sinh).
/// </summary>
public sealed class AppLogObjectIdRulesTests : LogObjectIdRulesBase
{
    /// <summary>Vùng quét (từ <c>src/</c>): <c>Apps/PMS/BE</c>.</summary>
    protected override string[] KhuVuc { get; } = [RepoPaths.BeArea];

    /// <summary>Sàn số lời gọi <c>AddLogAsync</c> (chống gate gác mù — phải thấy NHIỀU HƠN sàn): 2 khi hiện có 3 lời gọi (Create, Edit, Delete của <c>GuestClassService</c>). Nâng lên khi có thêm dịch vụ.</summary>
    protected override int MinCalls => 2;

    /// <summary>Lời gọi ghi nhật ký bằng Id KHÔNG phải của chính bản ghi (đã rà, kèm lý do). Khoá = tệp tính từ <c>src/</c> + biểu thức Id đúng như trong mã.</summary>
    protected override IReadOnlyDictionary<(string File, string Id), string> Allow => new Dictionary<(string File, string Id), string>
    {
        [(RepoPaths.ModulesArea + "/App.Modules.PMS/Application/TicketPriceEALCheckInItemService.cs", "item.TicketPriceEALCheckInId")] =
            "Mốc phụ phí ghi nhật ký DƯỚI TIÊU ĐỀ CHA (R-04-03-41, R-04-03-21): tên đối tượng truyền tường minh = tên controller TicketPriceEarlyLate, Id = tiêu đề đã kiểm thuộc khách sạn đang mở.",
        [(RepoPaths.ModulesArea + "/App.Modules.PMS/Application/TicketPriceForHourItemService.cs", "item.TicketPriceForHourId")] =
            "Mốc giá giờ ghi nhật ký DƯỚI TIÊU ĐỀ CHA (R-04-02-42, R-04-02-20): tên đối tượng truyền tường minh = tên controller TicketPriceForHour, Id = tiêu đề đã kiểm thuộc khách sạn đang mở.",
        [(RepoPaths.ModulesArea + "/App.Modules.PMS/Application/ReservationService.Helpers.cs", "reservationId")] =
            "Nhật ký thao tác của phòng-đơn / khách trong phòng (xếp phòng, Check-in, gán / gỡ khách, xuất) ghi DƯỚI ĐƠN CHA (A-67, R-06-03-21, R-06-05-29, R-06-09-39): tên đối tượng truyền tường minh = Reservation, Id = đơn đã nạp qua repository có phạm vi.",
        [(RepoPaths.ModulesArea + "/App.Modules.PMS/Application/TicketPriceForDayService.Helpers.cs", "objectId")] =
            "Ghi gộp nhật ký đổi giá ngày (R-04-01-46): objectId = Id của CHÍNH ô giá đã đổi (change.Cell.Id đổi sang chuỗi); tên đối tượng để trống ⇒ lõi lấy theo controller TicketPriceForDay đang chạy.",
    };
}
