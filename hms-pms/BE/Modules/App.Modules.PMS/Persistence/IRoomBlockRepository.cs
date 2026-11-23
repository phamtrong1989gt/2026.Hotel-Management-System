using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="RoomBlock"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của module #12 RoomBlock, ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; module sở hữu dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IRoomBlockRepository : IEntityBaseRepository<RoomBlock>, IRoutedRepository<IRoomBlockRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng RoomBlock theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (THÊM ở #12 RoomBlock): lấy các khoá ĐANG HIỆU LỰC (<c>ActualEndDate</c> trống) của một tập phòng bằng MỘT truy vấn — nền của kiểm «phòng đã có khoá loại này đang hiệu lực» (R-02-06-9) trước khi ghi.
    /// Tham số: <paramref name="roomIds"/> — các Id phòng; <paramref name="ct"/> — token huỷ. Trả về: các khoá chưa đóng của những phòng đó (không theo dõi). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần kiểm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khoá chưa đóng của những phòng đó.</returns>
    Task<List<RoomBlock>> GetOpenByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (THÊM ở #12 RoomBlock): đếm khoá theo «đã đóng hay chưa» bằng MỘT câu GROUP BY trong phạm vi bộ lọc đang bật — nền của hàng chip Tất cả · Đang hiệu lực · Đã đóng (R-02-06-28).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc (đã BỎ lọc trạng thái); <paramref name="ct"/> — token huỷ. Trả về: từ điển «đã đóng? → số dòng» chỉ gồm nhóm CÓ dòng (<c>true</c> = đã đóng). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh rỗng ⇒ fail-closed.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khoá theo trạng thái đóng.</returns>
    Task<Dictionary<bool, int>> CountByClosedAsync(Expression<Func<RoomBlock, bool>> predicate, CancellationToken ct = default);
}
