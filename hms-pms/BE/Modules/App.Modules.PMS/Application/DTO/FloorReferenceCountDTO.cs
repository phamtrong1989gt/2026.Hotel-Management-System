namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một tầng (GET CountReferences) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và g-note CHILD_ACTIVE của hộp sửa (R-02-03-12/13/14, DC-12).
/// Theo DDL chỉ MỘT bảng mang <c>FloorId</c>: <c>Room</c> (<c>Room.FloorId</c>), đếm TRONG khách sạn của vai trò; chỉ có mặt khi <see cref="Count"/> &gt; 0.
/// </summary>
public class FloorReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Room</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Tổng số phòng đang trỏ tới tầng (mọi trạng thái) — là N của IN_USE.</summary>
    public int Count { get; set; }

    /// <summary>Số phòng đang Sử dụng trong <see cref="Count"/> — &gt; 0 nghĩa là Ngừng sử dụng sẽ bị chặn CHILD_ACTIVE (R-02-03-12).</summary>
    public int ActiveCount { get; set; }
}
