using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// Bộ đếm tham chiếu phòng BỌC (decorator) của giàn test: chuyển nguyên mọi lời gọi sang bộ đếm thật và đếm SỐ LẦN gọi — để test khẳng định đường nào KHÔNG được đếm tham chiếu (vd <c>GetById</c> không còn đếm — dev 2026-12-09).
/// </summary>
/// <param name="inner">Bộ đếm thật.</param>
public sealed class CountingRoomReferenceCounter(IRoomReferenceCounter inner) : IRoomReferenceCounter
{
    /// <summary>Số lần <see cref="CountAsync"/> đã được gọi trên yêu cầu này.</summary>
    public int Calls { get; private set; }

    /// <summary>Hàm làm gì: tăng bộ đếm lời gọi rồi chuyển sang bộ đếm thật. Tham số: Id phòng, token huỷ. Trả về: kết quả của bộ đếm thật. Tác dụng phụ: như bộ đếm thật (đọc CSDL).</summary>
    /// <param name="roomIds">Id các phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả đếm của bộ đếm thật.</returns>
    public Task<RoomReferenceCounts> CountAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        Calls++;
        return inner.CountAsync(roomIds, ct);
    }
}
