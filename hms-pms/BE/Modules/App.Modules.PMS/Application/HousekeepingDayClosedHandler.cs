using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-10 (đóng ngày — K66 nguồn 3, F-05-03 R-05-03-27…30): khi CF-27 (<c>Hotel.ResetHousekeepingOnDayClose</c>) bật, đặt Dirty cho mỗi phòng ĐANG Ở (có phòng-đơn Checkin với ngày trả sau ngày vừa đóng),
/// trừ DoNotDisturb, đã Dirty, phòng có cập nhật buồng phòng sau thời điểm đóng ngày và phòng có khách vừa Check-in sau thời điểm đó. Mở lại ngày KHÔNG hoàn tác (R-05-03-29, OQ-M05-041).
/// <para>A-123: MOD-11 phát EV-10 SAU KHI commit TX-08 và nuốt lỗi của bên nhận ⇒ bên nhận này tự lo giao dịch: MỖI phòng MỘT giao dịch TX-12 riêng (điều phối chốt Q1) — khoá ĐỘC QUYỀN hàng Room
/// (CF-31 + 5 giây), ĐỌC LẠI dưới khoá và xét lại điều kiện (không ghi đè cập nhật của nhân viên mới hơn thời điểm đóng ngày); một phòng lỗi ⇒ ghi log, bỏ thay đổi dở, chạy tiếp phòng khác;
/// cuối lượt ghi MỘT dòng log tổng số lỗi, KHÔNG ném ra ngoài (đóng ngày đã commit). Chạy lại an toàn: phòng đã Dirty bị bỏ qua (R-05-03-28; chưa <c>EventInbox</c> — A-55).</para>
/// </summary>
public sealed class HousekeepingDayClosedHandler : IEventHandler<NightAuditClosedEvent>
{
    private readonly IRoomRepository _rooms;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IHotelRepository _hotels;
    private readonly IHousekeepingRowLock _rowLock;
    private readonly ITransactionExecutor _transaction;
    private readonly ILogService _logService;
    private readonly IEventPublisher _events;
    private readonly ILogger<HousekeepingDayClosedHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận. Tham số: repository phòng / phòng-đơn (chỉ đọc) / khách sạn (đọc CF-27, CF-11, CF-31) — có phạm vi; khoá hàng TX-12; bộ chạy giao dịch; nhật ký; bộ phát sự kiện; log kỹ thuật.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="reservationRooms">Repository phòng-đơn (chỉ đọc).</param>
    /// <param name="hotels">Repository khách sạn.</param>
    /// <param name="rowLock">Khoá hàng TX-12.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="logService">Nhật ký nghiệp vụ.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public HousekeepingDayClosedHandler(IRoomRepository rooms, IReservationRoomRepository reservationRooms, IHotelRepository hotels, IHousekeepingRowLock rowLock,
        ITransactionExecutor transaction, ILogService logService, IEventPublisher events, ILogger<HousekeepingDayClosedHandler> logger)
    {
        _rooms = rooms;
        _reservationRooms = reservationRooms;
        _hotels = hotels;
        _rowLock = rowLock;
        _transaction = transaction;
        _logService = logService;
        _events = events;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: xử lý EV-10. Tham số: <paramref name="event"/> — sự kiện đóng ngày; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi đã duyệt hết phòng (KHÔNG ném lỗi của từng phòng).
    /// Tác dụng phụ: CF-27 tắt ⇒ không ghi gì; bật ⇒ mỗi phòng đủ điều kiện, theo mã tăng dần, đợt CF-11: một giao dịch riêng — Dirty + mốc giờ máy chủ, một dòng nhật ký, EV-16.
    /// </summary>
    /// <param name="event">Sự kiện EV-10.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(NightAuditClosedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var hotel = await _hotels.GetByIdAsync(@event.HotelId, cancellationToken: ct);
        if (hotel is null || !hotel.ResetHousekeepingOnDayClose)
            return;   // CF-27 tắt ⇒ bỏ qua, không ghi gì (R-05-03-27)

        // Chỉ chiếu (RoomId, ActualCheckInTime) của phòng-đơn Checkin còn ở qua ngày vừa đóng (review #30 minor — không nạp nguyên phòng-đơn).
        var closedDate = @event.ClosedDate.Date;
        var stays = await _reservationRooms.SearchAsync(
            x => x.Status == EReservationRoomStatus.Checkin && x.RoomId != null && x.CheckOutTime.Date > closedDate,
            null,
            x => new ReservationRoom { RoomId = x.RoomId, ActualCheckInTime = x.ActualCheckInTime },
            ct);
        if (stays.Count == 0)
            return;
        var latestCheckIn = stays.GroupBy(x => x.RoomId!.Value).ToDictionary(g => g.Key, g => g.Max(x => x.ActualCheckInTime));

        var candidates = (await _rooms.GetByIdsAsync(latestCheckIn.Keys.ToList(), ct))
            .Where(x => x.HotelId == @event.HotelId
                        && HousekeepingAutoRules.ShouldDirtyOnDayClose(x.HousekeepingStatus, x.HousekeepingUpdatedAt, @event.OccurredAt, latestCheckIn[x.Id]))
            .OrderBy(x => x.Code, StringComparer.Ordinal)
            .Select(x => x.Id)
            .ToList();
        var timeout = HousekeepingRules.LockTimeout(hotel.GateRunTimeoutSeconds);
        int written = 0, failed = 0;
        foreach (var part in candidates.Chunk(Math.Max(1, hotel.BatchChunkSize)))
        {
            foreach (var roomId in part)
            {
                ct.ThrowIfCancellationRequested();
                switch (await DirtyOneAsync(roomId, latestCheckIn[roomId], @event, timeout, ct))
                {
                    case true: written++; break;
                    case null: failed++; break;
                }
            }
        }
        if (failed > 0)
            _logger.LogError("Buồng phòng nhận EV-10: {Failed} phòng lỗi khi đặt Dirty (đã ghi {Written}) — chờ thử lại khi có outbox", failed, written);
        else
            _logger.LogInformation("Buồng phòng nhận EV-10: đặt Dirty {Written} phòng", written);
    }

    /// <summary>
    /// Hàm làm gì: MỘT phòng = MỘT giao dịch TX-12: khoá độc quyền hàng Room → đọc lại dưới khoá → xét lại <see cref="HousekeepingAutoRules.ShouldDirtyOnDayClose"/> (cập nhật của nhân viên sau thời điểm đóng ngày
    /// thắng) → Dirty + nhật ký + EV-16 → lưu. Tham số: phòng; Check-in thực muộn nhất; sự kiện; thời hạn khoá; token huỷ.
    /// Trả về: true = đã ghi · false = bỏ qua · null = lỗi (đã ghi log, đã bỏ thay đổi dở). Tác dụng phụ: ghi CSDL trong giao dịch riêng.
    /// </summary>
    private async Task<bool?> DirtyOneAsync(int roomId, DateTime? latestCheckIn, NightAuditClosedEvent @event, TimeSpan timeout, CancellationToken ct)
    {
        Room? room = null;
        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _rowLock.LockRoomAsync(roomId, timeout, ct))
                    return false;
                room = await _rooms.GetByIdAsync(roomId, asNoTracking: false, cancellationToken: ct);
                if (room is null || room.HotelId != @event.HotelId
                    || !HousekeepingAutoRules.ShouldDirtyOnDayClose(room.HousekeepingStatus, room.HousekeepingUpdatedAt, @event.OccurredAt, latestCheckIn))
                    return false;
                await HousekeepingStatusWriter.ApplyStatusAsync(room, EHousekeepingStatus.Dirty, AppClock.Now, HousekeepingAutoRules.SourceDayClose, _logService, _events, null, ct);
                _rooms.Update(room);
                await _rooms.SaveChangesAsync(ct);
                return true;
            }, cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Buồng phòng nhận EV-10: phòng {RoomId} lỗi khi đặt Dirty — bỏ qua, chạy tiếp", roomId);
            if (room is not null)
            {
                try { await _rooms.ReloadEntityAsync(room, CancellationToken.None); }   // bỏ thay đổi dở để lần lưu của phòng sau không mang theo
                catch (Exception reloadError) when (reloadError is not OperationCanceledException) { _logger.LogWarning(reloadError, "Không nạp lại được phòng {RoomId}", roomId); }
            }
            return null;
        }
    }
}
