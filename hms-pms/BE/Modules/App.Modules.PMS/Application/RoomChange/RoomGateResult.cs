namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Kết quả cổng GATE-08 cho một TẬP phòng (R-02-05-36: chạy MỘT lần cho cả tập). Phòng KHÔNG có trong <see cref="Items"/> được coi là Hợp lệ (bên đăng ký chỉ cần liệt kê phòng có vướng).
/// </summary>
public sealed class RoomGateResult
{
    private readonly Dictionary<int, RoomGateItem> _byRoom;

    /// <summary>Hàm làm gì: dựng kết quả từ danh sách mục của bên đăng ký. Tham số: <paramref name="items"/> — các mục (trùng Id phòng lấy mục NẶNG nhất). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="items">Các mục kết quả của cổng.</param>
    public RoomGateResult(IEnumerable<RoomGateItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _byRoom = items.GroupBy(x => x.RoomId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Verdict).First());
    }

    /// <summary>Các mục kết quả (mỗi phòng có vướng một mục).</summary>
    public IReadOnlyCollection<RoomGateItem> Items => _byRoom.Values;

    /// <summary>Hàm làm gì: kết quả của MỘT phòng. Tham số: <paramref name="roomId"/> — Id phòng. Trả về: mục của phòng, hoặc mục Hợp lệ khi cổng không nêu phòng. Tác dụng phụ: không.</summary>
    /// <param name="roomId">Id phòng.</param>
    /// <returns>Kết quả của phòng.</returns>
    public RoomGateItem For(int roomId) => _byRoom.TryGetValue(roomId, out var item) ? item : new RoomGateItem(roomId, ERoomGateVerdict.Valid, null);

    /// <summary>Hàm làm gì: kết quả «mọi phòng Hợp lệ». Tham số: không. Trả về: kết quả rỗng. Tác dụng phụ: không.</summary>
    /// <returns>Kết quả không có vướng.</returns>
    public static RoomGateResult AllValid() => new([]);

    /// <summary>Hàm làm gì: kết quả «mọi phòng bị Chặn» với cùng một thông điệp (dùng khi cổng không trả được — R-02-05-10). Tham số: <paramref name="roomIds"/> — các phòng; <paramref name="message"/> — thông điệp. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="roomIds">Các Id phòng.</param>
    /// <param name="message">Thông điệp chặn.</param>
    /// <returns>Kết quả mọi phòng bị Chặn.</returns>
    public static RoomGateResult AllBlocked(IEnumerable<int> roomIds, string message)
        => new(roomIds.Distinct().Select(id => new RoomGateItem(id, ERoomGateVerdict.Blocked, message)));
}
