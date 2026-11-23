namespace App.Modules.PMS.Persistence;

/// <summary>Số bản ghi một bảng đang tham chiếu một khách sạn (kết quả của <see cref="IHotelReferenceCounter"/> — chỉ bảng có số đếm &gt; 0). <paramref name="TableName"/> — tên bảng; <paramref name="Count"/> — số bản ghi có <c>HotelId</c> = khách sạn.</summary>
/// <param name="TableName">Tên bảng (không schema).</param>
/// <param name="Count">Số bản ghi tham chiếu (&gt; 0).</param>
public sealed record HotelReferenceCount(string TableName, int Count);
