namespace App.Modules.PMS.Application;

/// <summary>Lỗi giá trị đầu vào của lệnh Lưu tham số gửi thông báo (bảng «Ngoại lệ &amp; mã lỗi» của F-14-03): tên ô gây lỗi (để giao diện đặt lỗi dưới đúng ô) và câu.</summary>
/// <param name="Field">Tên trường của lệnh.</param>
/// <param name="Message">Câu lỗi.</param>
public sealed record NotificationSettingInputError(string Field, string Message);
