namespace App.Modules.PMS.Application.DTO;

/// <summary>Thứ tự điền sẵn khi mở hộp THÊM / đổi tầng (R-02-05-8): <c>Order</c> lớn nhất của tầng + 1 (tối đa 9999; 1 khi tầng chưa có phòng).</summary>
public class RoomNextOrderDTO
{
    /// <summary>Giá trị Thứ tự gợi ý.</summary>
    public int Order { get; set; }
}
