namespace App.Modules.PMS.Application;

/// <summary>
/// Một lỗi kiểm của mẫu thông báo (bảng "Ngoại lệ &amp; mã lỗi" của F-14-01).
/// </summary>
/// <param name="Field">Ô gây lỗi (tên thuộc tính của lệnh) để giao diện đặt lỗi dưới đúng ô.</param>
/// <param name="Code">Mã lỗi kỹ thuật (vd <c>VARIABLE_INVALID</c>).</param>
/// <param name="Message">Câu cho người dùng.</param>
public sealed record NotificationTemplateError(string Field, string Code, string Message);
