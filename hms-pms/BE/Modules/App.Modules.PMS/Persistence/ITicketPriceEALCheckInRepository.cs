using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceEALCheckIn"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; MOD-04 · F-04-03). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request).
/// Hàm riêng: đếm tham chiếu theo loại phòng / nhóm đối tác (module #10, #18), đếm theo cờ Hoạt động và điều kiện tìm Tên (module phụ phí #23).
/// </summary>
public interface ITicketPriceEALCheckInRepository : IEntityBaseRepository<TicketPriceEALCheckIn>, IRoutedRepository<ITicketPriceEALCheckInRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm tiêu đề phụ phí đến sớm / về muộn (kể cả đã tắt) theo từng loại phòng bằng MỘT câu GROUP BY trên <c>RoomTypeId</c> (nền của đếm tham chiếu — R-02-04-13/20, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → số tiêu đề» chỉ gồm loại phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tiêu đề phụ phí theo từng Id loại phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm bản ghi theo từng nhóm đối tác bằng MỘT câu GROUP BY trên <c>PartnerGroupId</c> (nền của đếm tham chiếu khi xoá nhóm — R-03-01-13, DC-12; module PartnerGroup #18, CHỈ THÊM).
    /// Tham số: <paramref name="partnerGroupIds"/> — các Id nhóm đối tác cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PartnerGroupId → số dòng» chỉ gồm nhóm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id nhóm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm tiêu đề phụ phí CỦA KHÁCH SẠN đang mở theo cờ <see cref="TicketPriceEALCheckIn.IsActive"/> bằng MỘT câu GROUP BY (nền của hàng chip trạng thái — module #23, CHỈ THÊM).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (KHÔNG chứa cột chip); <paramref name="ct"/> — token huỷ.
    /// Trả về: «IsActive → số dòng» chỉ gồm nhóm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tiêu đề theo cờ Hoạt động.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<TicketPriceEALCheckIn, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: dựng điều kiện «Tên chứa từ khoá» không phân biệt hoa thường VÀ dấu tiếng Việt, ký tự đặc biệt là ký tự thường (R-04-03-26 — module #23, CHỈ THÊM).
    /// Tham số: <paramref name="keyword"/> — từ khoá đã cắt khoảng trắng, khác rỗng. Trả về: biểu thức lọc dịch được sang SQL. Tác dụng phụ: không (chưa truy vấn).
    /// </summary>
    /// <param name="keyword">Từ khoá đã cắt khoảng trắng đầu / cuối.</param>
    /// <returns>Điều kiện lọc theo Tên.</returns>
    Expression<Func<TicketPriceEALCheckIn, bool>> NameContains(string keyword);
}
