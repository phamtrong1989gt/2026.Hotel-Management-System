using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật số nhắc trước của MỘT loại thông báo (R-14-02-7).
/// </summary>
/// <param name="Unit">Đơn vị; <see cref="ENotificationLeadUnit.None"/> ⇒ phải để trống.</param>
/// <param name="Min">Giá trị nhỏ nhất (0 khi không dùng).</param>
/// <param name="Max">Giá trị lớn nhất (0 khi không dùng).</param>
/// <param name="Default">Giá trị điền sẵn khi chọn loại; null khi không dùng.</param>
/// <param name="RangeMessage">Câu báo thiếu / ngoài khoảng; null khi không dùng.</param>
public sealed record NotificationRuleLeadSpec(ENotificationLeadUnit Unit, int Min, int Max, int? Default, string? RangeMessage);
