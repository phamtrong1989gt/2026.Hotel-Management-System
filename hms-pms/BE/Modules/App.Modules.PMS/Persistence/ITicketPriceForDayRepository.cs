using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceForDay"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-04, ở module Loại phòng CHỈ ĐỌC để đếm <c>TicketPriceForDay.RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// module Bảng giá dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm gom nhóm theo loại phòng.
/// </summary>
public interface ITicketPriceForDayRepository : IEntityBaseRepository<TicketPriceForDay>, IRoutedRepository<ITicketPriceForDayRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng giá theo ngày theo từng loại phòng bằng MỘT câu GROUP BY trên <c>RoomTypeId</c> (nền của đếm tham chiếu — R-02-04-13/20, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → số dòng giá» chỉ gồm loại phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng giá theo từng Id loại phòng có tham chiếu.</returns>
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
    /// Hàm làm gì: các cặp (loại phòng, nhóm nguồn khách) ĐÃ có ít nhất một giá ngày trong khách sạn đang mở, giới hạn trong tập Id truyền vào — MỘT truy vấn <c>DISTINCT</c> thay vì một <c>AnyAsync</c> mỗi cặp
    /// (cảnh báo sau lưu tham số giá giờ R-04-02-33; sửa N+1 — A-142, Dev chốt theo đề xuất reviewer 2026-12-03). Tham số: hai tập Id. Trả về: tập cặp có giá. Tác dụng phụ: không.
    /// </summary>
    /// <param name="roomTypeIds">Id loại phòng cần xét.</param>
    /// <param name="partnerGroupIds">Id nhóm nguồn khách cần xét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tập cặp (RoomTypeId, PartnerGroupId) đã có giá ngày.</returns>
    Task<HashSet<(int RoomTypeId, int PartnerGroupId)>> PricedPairsAsync(IReadOnlyCollection<int> roomTypeIds, IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default);
}
