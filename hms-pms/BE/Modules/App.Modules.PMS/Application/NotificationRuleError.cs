namespace App.Modules.PMS.Application;

/// <summary>
/// Một lỗi kiểm của quy tắc thông báo (bảng "Ngoại lệ &amp; mã lỗi" của F-14-02).
/// </summary>
/// <param name="Field">Ô gây lỗi (tên thuộc tính của lệnh) để giao diện đặt lỗi dưới đúng ô.</param>
/// <param name="Code">Mã lỗi kỹ thuật (vd <c>TEMPLATE_MISMATCH</c>) — dùng làm mã dòng ở thao tác hàng loạt.</param>
/// <param name="Message">Câu cho người dùng.</param>
public sealed record NotificationRuleError(string Field, string Code, string Message);
