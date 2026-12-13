using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Hàm đọc phụ DÙNG CHUNG của các kiểm MOD-06 đăng ký vào GATE-05 / GATE-06 (mã đơn, mã phòng, chữ trạng thái) — một truy vấn theo danh sách Id, CHỈ ĐỌC. Lớp MỚI (A-114 mục 2), không đổi logic đặt phòng.</summary>
public static class ReservationNightAuditText
{
    /// <summary>Hàm làm gì: mã đơn (<c>BookingReference</c>) theo Id. Tham số: repository đơn, các Id, token huỷ. Trả về: từ điển Id → mã. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="ids">Các Id đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id → mã đơn.</returns>
    public static async Task<Dictionary<int, string>> BookingReferencesAsync(IReservationRepository reservations, IEnumerable<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var rows = await reservations.SearchAsync(predicate: x => list.Contains(x.Id), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => x.BookingReference);
    }

    /// <summary>Hàm làm gì: mã phòng theo Id. Tham số: repository phòng, các Id, token huỷ. Trả về: từ điển Id → mã phòng. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="ids">Các Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id → mã phòng.</returns>
    public static async Task<Dictionary<int, string>> RoomCodesAsync(IRoomRepository rooms, IEnumerable<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var rows = await rooms.SearchAsync(predicate: x => list.Contains(x.Id), select: x => new { x.Id, x.Code }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => x.Code);
    }

    /// <summary>Nhãn phòng-đơn chưa xếp phòng (hoặc không đọc được phòng) trong thông điệp kiểm.</summary>
    public const string NoRoom = "Phòng chưa xếp";

    /// <summary>Hàm làm gì: nhãn phòng của một phòng-đơn trong thông điệp kiểm — không hiện Id nội bộ. Tham số: phòng đã xếp (null = chưa xếp), mã phòng theo Id. Trả về: «Phòng [mã]» hoặc <see cref="NoRoom"/>. Tác dụng phụ: không.</summary>
    /// <param name="roomId">Phòng đã xếp.</param>
    /// <param name="codes">Id phòng → mã.</param>
    /// <returns>Nhãn.</returns>
    public static string RoomLabel(int? roomId, IReadOnlyDictionary<int, string> codes)
        => roomId is { } id && codes.TryGetValue(id, out var code) ? $"Phòng {code}" : NoRoom;

    /// <summary>Hàm làm gì: chữ trạng thái phòng-đơn cho thông điệp GATE-06. Tham số: trạng thái. Trả về: chữ. Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái.</param>
    /// <returns>Chữ.</returns>
    public static string StatusText(EReservationRoomStatus status) => status switch
    {
        EReservationRoomStatus.Checkin => "Check-in",
        EReservationRoomStatus.Checkout => "Check-out",
        EReservationRoomStatus.Cancel => "Huỷ",
        EReservationRoomStatus.NoShow => "NoShow",
        _ => "đổi trạng thái",
    };
}
