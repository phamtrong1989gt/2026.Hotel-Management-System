using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// "Nhật ký ghi ĐÚNG Id đối tượng" (R69, LOG-01 / LOG-02) cho mã của PHẦN MỀM PMS — luật ở <see cref="LogObjectIdRulesBase"/> (lõi). Mọi lời gọi <c>AddLogAsync(…)</c> hiện đều ghi Id của CHÍNH bản ghi
/// (<c>data.Id</c> / <c>existing.Id</c> / <c>entity.Id</c> của <c>GuestClassService</c>) nên chưa cần dòng <c>Allow</c> nào; dịch vụ CON ghi theo CHA (<c>AddLogAsync("{Cha}", x.{Cha}Id, …)</c>) khi có sẽ phải khai ở đây
/// kèm lý do (wiring #5 mục 3 của bộ sinh).
/// </summary>
public sealed class AppLogObjectIdRulesTests : LogObjectIdRulesBase
{
    /// <summary>Vùng quét (từ <c>src/</c>): <c>Apps/PMS/BE</c>.</summary>
    protected override string[] KhuVuc { get; } = [RepoPaths.BeArea];

    /// <summary>Sàn số lời gọi <c>AddLogAsync</c> (chống gate gác mù — phải thấy NHIỀU HƠN sàn): 2 khi hiện có 3 lời gọi (Create, Edit, Delete của <c>GuestClassService</c>). Nâng lên khi có thêm dịch vụ.</summary>
    protected override int MinCalls => 2;
}
