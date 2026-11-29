using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="RoomAdvancedNote"/> (bảng nối thuần KHÔNG <c>HotelId</c>, KHÔNG <c>Id</c> ⇒ repository thường) — bảng của MOD-02, ở module AdvancedNote CHỈ ĐỌC để đếm <c>RoomAdvancedNote.AdvancedNoteId</c> (R-01-05-11, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; MOD-02 dùng NGUYÊN repository này (không ghi đè). Khoá chính GHÉP <c>(RoomId, AdvancedNoteId)</c> (không có <c>Id</c>) nên các hàm theo <c>Id</c> của <see cref="IEntityBaseRepository{T}"/> KHÔNG dùng được cho bảng này;
/// <c>CountAsync</c> chuẩn dùng cho đếm một ghi chú, thêm MỘT hàm gom nhóm cho thao tác hàng loạt (M6 / BatchDelete — R-01-05-22/23).
/// </summary>
public interface IRoomAdvancedNoteRepository : IEntityBaseRepository<RoomAdvancedNote>, IRoutedRepository<IRoomAdvancedNoteRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm hàng nối ghi chú — phòng theo từng ghi chú nâng cao bằng MỘT câu GROUP BY trên <c>AdvancedNoteId</c> (nền của đếm tham chiếu theo lô — R-01-05-22/23, DC-12).
    /// Bảng nối KHÔNG có <c>HotelId</c>: phạm vi khách sạn đi theo ghi chú — bên gọi chỉ truyền Id ghi chú đã nạp qua repository CÓ PHẠM VI (ghi chú theo khách sạn — A-97, R-01-05-11).
    /// Tham số: <paramref name="advancedNoteIds"/> — các Id ghi chú cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «AdvancedNoteId → số hàng nối» chỉ gồm ghi chú CÓ tham chiếu (cột <c>AdvancedNoteId</c> là int NOT NULL nên không có hàng NULL cần loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="advancedNoteIds">Các Id ghi chú nâng cao cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hàng nối theo từng Id ghi chú có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByAdvancedNoteAsync(IReadOnlyCollection<int> advancedNoteIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đọc các hàng nối ghi chú của MỘT phòng (không theo dõi thay đổi) — nền của danh sách «Ghi chú nâng cao» trong hộp Sửa phòng (F-02-08 M8).
    /// Tham số: <paramref name="roomId"/> — Id phòng; <paramref name="ct"/> — token huỷ. Trả về: các hàng nối của phòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomId">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các hàng nối của phòng.</returns>
    Task<List<RoomAdvancedNote>> GetByRoomAsync(int roomId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: trong số các phòng cho trước, trả Id những phòng ĐÃ gắn ghi chú <paramref name="advancedNoteId"/> bằng MỘT câu SELECT — nền của «Đã gắn ghi chú này» ở gán hàng loạt (R-02-05-38).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng; <paramref name="advancedNoteId"/> — Id ghi chú; <paramref name="ct"/> — token huỷ. Trả về: tập Id phòng đã gắn. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng.</param>
    /// <param name="advancedNoteId">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id các phòng đã gắn ghi chú này.</returns>
    Task<HashSet<int>> GetRoomIdsWithNoteAsync(IReadOnlyCollection<int> roomIds, int advancedNoteId, CancellationToken ct = default);
}
