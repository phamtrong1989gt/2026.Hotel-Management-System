namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một đơn vị tính theo TỪNG bảng (GET CountReferences) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và cảnh báo đổi tên (M5) (R-01-03-8, R-01-03-9, R-01-03-11, DC-12).
/// Hiện có hai bảng: <c>Service</c> (<c>UnitId</c>, hàng NULL không tính) và <c>Product</c>; thêm bảng tham chiếu khác về sau không đổi giao diện.
/// </summary>
public class UnitReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Service</c> hoặc <c>Product</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới đơn vị tính.</summary>
    public int Count { get; set; }
}
