namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Giá trị Thứ tự điền sẵn khi mở hộp THÊM (GET GetNextOrder — R-02-04-9, M2): <see cref="Order"/> lớn nhất của MỌI loại phòng cùng khách sạn (kể cả Ngừng sử dụng) + 1; chưa có loại phòng nào ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền 0..9999).
/// Chỉ ĐỌC — lưu KHÔNG tự tăng, KHÔNG điền lại khi người dùng xoá trắng ô. Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (module.yaml notes.nextOrder).
/// </summary>
public class RoomTypeNextOrderDTO
{
    /// <summary>Thứ tự điền sẵn (0..9999).</summary>
    public int Order { get; set; }
}
