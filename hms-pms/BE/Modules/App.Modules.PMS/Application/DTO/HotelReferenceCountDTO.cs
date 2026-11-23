namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số bản ghi tham chiếu một khách sạn theo TỪNG bảng (GET CountReferences) — cho hộp cảnh báo Ngừng sử dụng M5 «bảng — số bản ghi tham chiếu» (R-02-01-37, DC-12). CHỈ bảng có số đếm &gt; 0; không lộ dữ liệu của bảng.
/// </summary>
public class HotelReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (vd <c>Reservation</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó có <c>HotelId</c> = khách sạn.</summary>
    public int Count { get; set; }
}
