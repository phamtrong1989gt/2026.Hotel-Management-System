namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Giá trị Thứ tự điền sẵn khi mở hộp THÊM (GET GetNextOrder — R-10-09-9): <see cref="Order"/> lớn nhất của MỌI ca cùng khách sạn (kể cả Ngừng dùng) + 1; chưa có ca nào ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền 0..9999).
/// Chỉ ĐỌC — lưu KHÔNG tự tăng. Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (cùng khuôn <c>RoomTypeNextOrderDTO</c>).
/// </summary>
public class ShiftDefinitionNextOrderDTO
{
    /// <summary>Thứ tự điền sẵn (0..9999).</summary>
    public int Order { get; set; }
}
