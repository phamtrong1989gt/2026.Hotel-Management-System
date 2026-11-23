namespace App.Modules.PMS.Persistence;

/// <summary>
/// Một dòng kết quả của câu đếm tham chiếu DC-12 (<c>SELECT '{bảng}' AS TableName, COUNT(*) AS Count …</c>) — kiểu KHÔNG khoá, KHÔNG ánh xạ bảng, chỉ nằm trong mô hình của <see cref="HotelLookupDbContext"/> để EF đọc được kết quả câu SQL.
/// </summary>
public sealed class HotelReferenceCountRow
{
    /// <summary>Tên bảng được đếm (lấy từ <see cref="HotelReferenceTables"/>, không từ đầu vào của người dùng).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó có <c>HotelId</c> = khách sạn đang xét.</summary>
    public int Count { get; set; }
}
