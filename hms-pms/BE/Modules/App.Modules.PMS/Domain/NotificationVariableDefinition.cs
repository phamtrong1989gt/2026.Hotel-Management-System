namespace App.Modules.PMS.Domain;

/// <summary>
/// Một biến <c>{{Name}}</c> của mẫu thông báo: nghĩa (hiện khi rê chuột) và GIÁ TRỊ XEM TRƯỚC cố định (SRS MOD-14 <c>01_quy-tac-chung.md</c>, bảng "Nguồn dữ liệu và giá trị xem trước"; R-14-01-18).
/// </summary>
/// <param name="Name">Tên biến, không kèm ngoặc, phân biệt hoa thường.</param>
/// <param name="Meaning">Nghĩa.</param>
/// <param name="PreviewValue">Giá trị xem trước cố định.</param>
/// <param name="OnlyChannel">Chỉ được dùng ở kênh này (null = mọi kênh của loại).</param>
/// <param name="BodyOnly">Chỉ được dùng trong nội dung (không dùng ở tiêu đề).</param>
public sealed record NotificationVariableDefinition(string Name, string Meaning, string PreviewValue, ENotificationChannel? OnlyChannel = null, bool BodyOnly = false);
