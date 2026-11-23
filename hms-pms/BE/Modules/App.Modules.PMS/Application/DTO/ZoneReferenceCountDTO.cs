namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một khu vực theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và g-note CHILD_ACTIVE của hộp sửa (R-02-02-11/13/14, DC-12).
/// Hai bảng: <c>Floor</c> (<c>Floor.ZoneId</c>) và <c>Room</c> (<c>Room.ZoneId</c>), đếm TRONG khách sạn của vai trò; chỉ bảng có <see cref="Count"/> &gt; 0 mới có mặt.
/// </summary>
public class ZoneReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Floor</c> hoặc <c>Room</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi của bảng đó đang trỏ tới khu vực (mọi trạng thái) — cộng các bảng ra N của IN_USE.</summary>
    public int Count { get; set; }

    /// <summary>Số bản ghi đang Sử dụng trong <see cref="Count"/> — &gt; 0 nghĩa là Ngừng sử dụng sẽ bị chặn CHILD_ACTIVE (R-02-02-11).</summary>
    public int ActiveCount { get; set; }
}
