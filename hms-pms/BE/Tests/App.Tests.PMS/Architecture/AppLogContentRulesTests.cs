using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Nhật ký kỹ thuật (<c>ILogger</c>) của PHẦN MỀM PMS (R70): mẫu thông điệp là chuỗi TĨNH (không <c>$""</c>, không nối chuỗi) và không mang tên trường bí mật — luật ở <see cref="LogContentRulesBase"/> (lõi).
/// <para>Bộ quét chỉ đếm lời gọi <c>.LogInformation|Warning|Error(…)</c> trực tiếp (KHÔNG đếm <c>_logger.LogErrorAndReturn&lt;T&gt;(ex)</c> của lõi). Hiện có 2 lời gọi: <c>GuestClassService.Edit</c> / <c>Delete</c> ghi
/// sự kiện "hạng khách đã bị xoá bởi người khác giữa chừng" khi bắt <c>DbUpdateConcurrencyException</c>.</para>
/// </summary>
public sealed class AppLogContentRulesTests : LogContentRulesBase
{
    /// <summary>Vùng quét (từ <c>src/</c>): <c>Apps/PMS/BE</c>.</summary>
    protected override string[] KhuVuc { get; } = [RepoPaths.BeArea];

    /// <summary>Sàn số lời gọi quét được (chống gate mù — phải thấy NHIỀU HƠN sàn): 1 khi hiện có 2 lời gọi. Nâng lên khi thêm lời gọi.</summary>
    protected override int MinCalls => 1;
}
