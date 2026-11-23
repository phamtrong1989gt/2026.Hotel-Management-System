namespace App.Modules.PMS.Application;

/// <summary>Lỗi giá trị đầu vào của khoá phòng (R-02-06-2…5, 18): tên trường gây lỗi (để giao diện đặt lỗi dưới đúng ô) và thông điệp của F-02-06. Trả bởi <see cref="RoomBlockRules"/>; KHÔNG được lưu theo <c>RequestId</c> (chỉ <c>ERR-STATE</c> mới lưu).</summary>
/// <param name="Field">Tên trường gây lỗi.</param>
/// <param name="Message">Thông điệp hiển thị.</param>
public readonly record struct RoomBlockInputError(string Field, string Message);
