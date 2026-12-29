using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Khai báo lưu trú còn phải làm của một đơn.</summary>
/// <param name="Rows">Khách còn phải khai báo (bỏ diện miễn nhắc R-07-04-11).</param>
/// <param name="Now">Giờ nghiệp vụ dùng để so hạn: hạn nhỏ hơn giờ này là quá hạn (R-07-04-9).</param>
public sealed record StayDeclarationDue(IReadOnlyList<StayDeclarationDueRow> Rows, DateTime Now);
