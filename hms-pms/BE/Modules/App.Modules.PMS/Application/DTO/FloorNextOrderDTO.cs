namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Giá trị Thứ tự điền sẵn khi mở hộp THÊM / đổi khu vực trong hộp thêm (GET GetNextOrder — R-02-03-9, M2): <see cref="Order"/> lớn nhất của MỌI tầng CÙNG KHU VỰC (kể cả Ngừng sử dụng) + 1; khu vực chưa có tầng ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền 0..9999).
/// Chỉ ĐỌC — lưu KHÔNG tự tăng, KHÔNG điền lại khi người dùng xoá trắng ô. Hình dạng [AI-PROPOSED] — prep-prompt nêu hành vi chứ không nêu hàm (api.yaml dtoVariants).
/// </summary>
public class FloorNextOrderDTO
{
    /// <summary>Thứ tự điền sẵn (0..9999).</summary>
    public int Order { get; set; }
}
