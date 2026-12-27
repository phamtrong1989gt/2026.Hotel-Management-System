using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT chỗ quyết định «loại phòng Không lưu trú» (<see cref="RoomType.IsNonLodging"/>, A-186) đứng NGOÀI công suất của báo cáo (A-238): không vào phòng khả dụng, phòng-đêm bán, doanh thu phòng,
/// công suất, ADR, RevPAR. Đọc cờ HIỆN HÀNH của loại phòng — đổi cờ sau khi đã có dữ liệu thì báo cáo kỳ cũ tính theo cờ mới; số chốt đóng ngày trong CSDL không bị sửa.
/// </summary>
internal static class NonLodgingRooms
{
    /// <summary>Hàm làm gì: mã các loại phòng Không lưu trú của khách sạn (repository đã lọc khách sạn). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="roomTypes">Kho loại phòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã loại phòng (rỗng khi khách sạn không có loại này).</returns>
    public static async Task<HashSet<int>> TypeIdsAsync(IRoomTypeRepository roomTypes, CancellationToken ct)
        => (await roomTypes.GetAllAsync(x => x.IsNonLodging, ct)).Select(x => x.Id).ToHashSet();

    /// <summary>
    /// Hàm làm gì: trong các phòng-đơn PHÁT SINH dịch vụ đã cho, phòng-đơn nào thuộc loại Không lưu trú — để tiền phòng của chúng tách khỏi Doanh thu phòng. Giao dịch không gắn phòng-đơn không tách được,
    /// vẫn tính là Doanh thu phòng. Tác dụng phụ: khách sạn không có loại Không lưu trú ⇒ chỉ đọc loại phòng; có ⇒ thêm một lần đọc phòng-đơn.
    /// </summary>
    /// <param name="roomTypes">Kho loại phòng.</param>
    /// <param name="reservationRooms">Kho phòng-đơn.</param>
    /// <param name="reservationRoomIds">Phòng-đơn của các giao dịch tiền phòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã phòng-đơn Không lưu trú.</returns>
    public static async Task<HashSet<int>> StayIdsAsync(IRoomTypeRepository roomTypes, IReservationRoomRepository reservationRooms, IEnumerable<int?> reservationRoomIds, CancellationToken ct)
    {
        var ids = reservationRoomIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var types = await TypeIdsAsync(roomTypes, ct);
        if (types.Count == 0)
            return [];
        var rows = await reservationRooms.SearchAsync(predicate: x => ids.Contains(x.Id) && types.Contains(x.RoomTypeId), orderBy: null,
            select: x => new ReservationRoom { Id = x.Id }, cancellationToken: ct);
        return rows.Select(x => x.Id).ToHashSet();
    }
}
