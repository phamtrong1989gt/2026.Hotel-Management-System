namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Kết quả GATE-08 cho lệnh khoá (<see cref="IRoomChangeGate.CheckBlockAsync"/>): mỗi phòng MỘT mục (<see cref="RoomBlockGateItem"/>). Phòng không có mục ⇒ coi là Hợp lệ (cổng chỉ cần liệt kê phòng có vướng).
/// Cùng phòng có nhiều mục ⇒ lấy mục MỨC CAO NHẤT (Chặn &gt; Cảnh báo &gt; Hợp lệ) — gộp «mọi kiểm tra đã đăng ký» (R-02-06-13).
/// </summary>
public sealed class RoomBlockGateResult
{
    private readonly Dictionary<int, RoomBlockGateItem> _byRoom;

    /// <summary>
    /// Hàm làm gì: dựng kết quả từ các mục cổng trả. Tham số: <paramref name="items"/> — các mục (có thể rỗng).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="items">Các mục kết quả.</param>
    public RoomBlockGateResult(IEnumerable<RoomBlockGateItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _byRoom = items.GroupBy(x => x.RoomId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Verdict).First());
    }

    /// <summary>Các mục có vướng (đã gộp theo phòng).</summary>
    public IReadOnlyCollection<RoomBlockGateItem> Items => _byRoom.Values;

    /// <summary>
    /// Hàm làm gì: mục của một phòng; phòng không có mục ⇒ Hợp lệ. Tham số: <paramref name="roomId"/> — phòng. Trả về: mục kết quả (không bao giờ null). Tác dụng phụ: không.
    /// </summary>
    /// <param name="roomId">Phòng cần tra.</param>
    /// <returns>Mục kết quả của phòng.</returns>
    public RoomBlockGateItem For(int roomId) => _byRoom.TryGetValue(roomId, out var item) ? item : new RoomBlockGateItem(roomId, ERoomGateVerdict.Valid, null);

    /// <summary>Hàm làm gì: kết quả «mọi phòng Hợp lệ, không cảnh báo» (bản mặc định chưa có bên đăng ký). Trả về: kết quả rỗng.</summary>
    /// <returns>Kết quả rỗng.</returns>
    public static RoomBlockGateResult AllValid() => new([]);

    /// <summary>
    /// Hàm làm gì: kết quả «mọi phòng bị Chặn kèm cùng một thông điệp» — dùng khi cổng không trả được (ném lỗi / trả null — R-02-06-14). Tham số: <paramref name="roomIds"/> — các phòng; <paramref name="message"/> — thông điệp.
    /// Trả về: kết quả Chặn cho từng phòng (trùng Id gộp một). Tác dụng phụ: không.
    /// </summary>
    /// <param name="roomIds">Các phòng bị chặn.</param>
    /// <param name="message">Thông điệp chặn.</param>
    /// <returns>Kết quả Chặn.</returns>
    public static RoomBlockGateResult AllBlocked(IEnumerable<int> roomIds, string message)
        => new(roomIds.Distinct().Select(id => new RoomBlockGateItem(id, ERoomGateVerdict.Blocked, message)));
}
