using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng phụ «Phòng · Khách» của cột Lưu trú ở DANH SÁCH đơn (dev chốt 2026-12-10, decisions #130): phạm vi phòng-đơn được đếm (cùng với <c>RoomCount</c>), mã phòng thật đã gán (tự nhiên, cắt <see cref="MaxCodes"/>)
/// và số phòng-đơn còn hiệu lực chưa gán phòng. Hàm thuần — dữ liệu đọc theo LÔ ở <c>ReservationService.ListFactsAsync</c> rồi đưa vào đây, không truy vấn.
/// </summary>
public static class ReservationListRooms
{
    /// <summary>Số mã phòng tối đa trả cho MỘT dòng danh sách (đơn đoàn hàng trăm phòng không phình dữ liệu; phần còn lại FE hiện «+N»).</summary>
    public const int MaxCodes = 10;

    /// <summary>
    /// Hàm làm gì: phòng-đơn CÒN HIỆU LỰC (Booked / Checkin / Checkout). Tham số: <paramref name="room"/> — phòng-đơn. Trả về: true khi còn hiệu lực. Tác dụng phụ: không.
    /// </summary>
    public static bool IsLive(ReservationRoom room)
        => room.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout;

    /// <summary>
    /// Hàm làm gì: tập phòng-đơn của một đơn được đếm ở <c>RoomCount</c> / <c>GuestCount</c> / mã phòng — các phòng-đơn còn hiệu lực; đơn đã Huỷ / NoShow hết ⇒ MỌI phòng-đơn (vẫn hiện quy mô đã đặt).
    /// Tham số: <paramref name="rooms"/> — mọi phòng-đơn của đơn. Trả về: tập được đếm. Tác dụng phụ: không.
    /// </summary>
    public static IReadOnlyList<ReservationRoom> Counted(IReadOnlyCollection<ReservationRoom> rooms)
    {
        var live = rooms.Where(IsLive).ToList();
        return live.Count > 0 ? live : [.. rooms];
    }

    /// <summary>
    /// Hàm làm gì: mã phòng đã gán của một đơn + số phòng-đơn hiệu lực chưa gán. Tham số: <paramref name="rooms"/> — mọi phòng-đơn của đơn; <paramref name="codeOf"/> — «Id phòng → mã» đã đọc theo lô
    /// (phòng không có trong bảng, vd đã bị xoá, bỏ qua). Trả về: mã sắp theo mã TỰ NHIÊN (101 trước 1001, P2 trước P10) rồi Id phòng-đơn, cắt <see cref="MaxCodes"/>; số chưa gán = phòng-đơn hiệu lực có
    /// <c>RoomId</c> null (đơn không còn phòng-đơn hiệu lực nào ⇒ 0). Tác dụng phụ: không.
    /// </summary>
    public static (List<string> Codes, int Unassigned) Summarize(IReadOnlyCollection<ReservationRoom> rooms, IReadOnlyDictionary<int, string> codeOf)
    {
        var codes = Counted(rooms)
            .Where(r => r.RoomId is { } id && codeOf.ContainsKey(id))
            .Select(r => (Code: codeOf[r.RoomId!.Value], r.Id))
            .OrderBy(x => NaturalKey(x.Code), StringComparer.Ordinal)
            .ThenBy(x => x.Id)
            .Take(MaxCodes)
            .Select(x => x.Code)
            .ToList();
        return (codes, rooms.Count(r => IsLive(r) && r.RoomId is null));
    }

    /// <summary>
    /// Hàm làm gì: khoá sắp theo thứ tự tự nhiên — chữ hoa, mỗi dãy chữ số đệm số 0 tới 10 ký tự (phòng 2 trước 10 và 201). Tham số: <paramref name="code"/> — mã phòng. Trả về: khoá. Tác dụng phụ: không.
    /// </summary>
    public static string NaturalKey(string? code)
    {
        var text = (code ?? string.Empty).Trim().ToUpperInvariant();
        var key = new System.Text.StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length;)
        {
            if (!char.IsAsciiDigit(text[i]))
            {
                key.Append(text[i++]);
                continue;
            }

            var start = i;
            while (i < text.Length && char.IsAsciiDigit(text[i]))
                i++;
            key.Append('0', Math.Max(0, 10 - (i - start))).Append(text, start, i - start);
        }

        return key.ToString();
    }
}
