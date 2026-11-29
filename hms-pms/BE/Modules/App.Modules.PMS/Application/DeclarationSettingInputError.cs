namespace App.Modules.PMS.Application;

/// <summary>Lỗi giá trị đầu vào của lệnh Lưu cấu hình khai báo (bảng «Ngoại lệ &amp; mã lỗi» của F-07-05): tên ô gây lỗi (để giao diện đặt lỗi dưới đúng ô) và câu. KHÔNG được lưu theo <c>RequestId</c>.</summary>
/// <param name="Field">Tên trường của lệnh.</param>
/// <param name="Message">Câu lỗi.</param>
public sealed record DeclarationSettingInputError(string Field, string Message);
