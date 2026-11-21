namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một hạng khách theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3) và cảnh báo ngừng sử dụng (M4) (R-01-02-8, R-01-02-9, DC-12).
/// Hiện chỉ có bảng <c>Customer</c>; thêm bảng tham chiếu khác về sau không đổi giao diện (PRD 5.7).
/// </summary>
public class GuestClassReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (vd <c>Customer</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới hạng khách.</summary>
    public int Count { get; set; }
}
