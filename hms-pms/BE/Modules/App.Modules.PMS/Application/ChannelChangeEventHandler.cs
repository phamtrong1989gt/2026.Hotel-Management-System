using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên nhận của MOD-16 (BR-M16-059): sự kiện nào làm đổi số phòng trống theo loại phòng thì ghi một hoặc vài dòng <see cref="ChannelChange"/>. KHÔNG gọi kênh.
/// <para>[Rule] Khách sạn TẮT «Kết nối kênh bán» (CF-33, <c>Hotel.ChannelSyncEnabled</c>) ⇒ không đọc thêm, không ghi gì (BR-M16-060, INV-31).</para>
/// <para>[Rule] Chạy ĐỒNG BỘ trong scope của nơi phát (<see cref="InProcessEventPublisher"/>): dòng hàng đợi nằm cùng giao dịch với thay đổi nghiệp vụ, nên không mất dòng;
/// đổi lại, ghi hàng đợi lỗi thì lệnh nghiệp vụ rollback. Chỉ THÊM dòng (không gộp vào dòng đang chờ) để hai lệnh đồng thời không tranh một dòng; job gộp khi đọc.</para>
/// <para>[Rule] KHÔNG nhận xếp phòng (EV-02), Check-in (EV-03) và hoàn tác Check-in (EV-25): xếp phòng và Check-in bắt buộc cùng loại phòng nên số giữ theo loại không đổi.
/// Thay đổi theo THỜI GIAN (khách ở quá giờ, khoá phòng quá hạn, sang ngày mới) không có sự kiện — việc của lượt đối soát (BR-M16-070, -071).</para>
/// Không ghi <c>adm.Log</c>: đây là hàng đợi kỹ thuật, thao tác của người dùng đã được lệnh nguồn ghi.
/// </summary>
public sealed class ChannelChangeEventHandler :
    IEventHandler<ReservationCreatedEvent>,
    IEventHandler<ReservationChangedEvent>,
    IEventHandler<ReservationRoomCancelledEvent>,
    IEventHandler<ReservationRoomCancelUndoneEvent>,
    IEventHandler<ReservationRoomCheckedOutEvent>,
    IEventHandler<ReservationRoomCheckOutUndoneEvent>,
    IEventHandler<ReservationRoomMovedEvent>,
    IEventHandler<RoomBlockChangedEvent>,
    IEventHandler<RoomChangedEvent>
{
    private readonly IChannelChangeRepository _changes;
    private readonly IHotelRepository _hotels;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly ITimeSystemView _timeSystem;

    public ChannelChangeEventHandler(IChannelChangeRepository changes, IHotelRepository hotels, IReservationRoomRepository reservationRooms, IReservationRoomPriceRepository prices,
        IRoomRepository rooms, IRoomTypeRepository roomTypes, ITimeSystemView timeSystem)
    {
        _changes = changes;
        _hotels = hotels;
        _reservationRooms = reservationRooms;
        _prices = prices;
        _rooms = rooms;
        _roomTypes = roomTypes;
        _timeSystem = timeSystem;
    }

    /// <summary>Tạo đơn / xác nhận đơn tạm giữ: mọi phòng-đơn của đơn.</summary>
    public async Task HandleAsync(ReservationCreatedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!await IsEnabledAsync(@event.HotelId, ct))
            return;
        var lines = await _reservationRooms.GetAllAsync(x => x.HotelId == @event.HotelId && x.ReservationId == @event.ReservationId, ct);
        var spans = lines.Where(HoldsStock).Select(x => Span(x.RoomTypeId, ChannelChangeRules.Nights(x.CheckInTime, x.CheckOutTime)));
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeReservationCreated, null, await TodayAsync(ct), spans, ct);
    }

    /// <summary>Sửa đơn: đổi ngày (hợp khoảng cũ và mới), thêm phòng, đổi loại phòng.</summary>
    public async Task HandleAsync(ReservationChangedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!ChannelChangeRules.AffectsStock(@event.Kind) || !await IsEnabledAsync(@event.HotelId, ct))
            return;
        var line = await LineAsync(@event.HotelId, @event.ReservationRoomId, ct);
        if (line is null || line.RentalType == ERentalType.Hour)
            return;

        var from = Earliest(@event.OldFrom, @event.NewFrom) ?? line.CheckInTime;
        var to = Latest(@event.OldTo, @event.NewTo) ?? line.CheckOutTime;
        var nights = ChannelChangeRules.Nights(from, to);

        // Đổi loại phòng: sự kiện KHÔNG mang loại cũ ⇒ tính lại mọi loại đang Sử dụng trong khoảng (BR-M16-061).
        var typeIds = @event.Kind == ReservationEditRules.KindRoomType
            ? (await _roomTypes.GetAllAsync(x => x.HotelId == @event.HotelId && x.Status, ct)).Select(x => x.Id).Append(line.RoomTypeId).Distinct().ToList()
            : [line.RoomTypeId];
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeReservationChanged, @event.RequestId, await TodayAsync(ct), typeIds.Select(id => Span(id, nights)), ct);
    }

    /// <summary>Huỷ / NoShow.</summary>
    public async Task HandleAsync(ReservationRoomCancelledEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        await WriteStayAsync(@event.HotelId, @event.ReservationRoomId, ChannelChangeRules.CodeCancelled, @event.RequestId, ct);
    }

    /// <summary>Hoàn tác Huỷ / NoShow.</summary>
    public async Task HandleAsync(ReservationRoomCancelUndoneEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        await WriteStayAsync(@event.HotelId, @event.ReservationRoomId, ChannelChangeRules.CodeCancelUndone, @event.RequestId, ct);
    }

    /// <summary>Trả phòng: nhả từ ngày hệ thống tới đêm cuối đã giữ. Trả sớm ghi đè ngày trả nên lấy đêm cuối ở dòng giá bị cắt.</summary>
    public async Task HandleAsync(ReservationRoomCheckedOutEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!await IsEnabledAsync(@event.HotelId, ct))
            return;
        var line = await LineAsync(@event.HotelId, @event.ReservationRoomId, ct);
        if (line is null || line.RentalType == ERentalType.Hour)
            return;

        var today = DateOnly.FromDateTime(@event.SystemDate);
        var cut = await _prices.GetAllAsync(x => x.ReservationRoomId == line.Id && !x.IsEffective, ct);
        var last = ChannelChangeRules.Latest(today, [ChannelChangeRules.Nights(line.CheckInTime, line.CheckOutTime).To, .. cut.Select(x => DateOnly.FromDateTime(x.Date))]);
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeCheckedOut, null, today, [Span(line.RoomTypeId, (today, last))], ct);
    }

    /// <summary>Hoàn tác trả phòng: giữ lại từ ngày hệ thống tới đêm cuối.</summary>
    public async Task HandleAsync(ReservationRoomCheckOutUndoneEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!await IsEnabledAsync(@event.HotelId, ct))
            return;
        var line = await LineAsync(@event.HotelId, @event.ReservationRoomId, ct);
        if (line is null || line.RentalType == ERentalType.Hour)
            return;

        var today = DateOnly.FromDateTime(@event.SystemDate);
        var last = ChannelChangeRules.Latest(today, ChannelChangeRules.Nights(line.CheckInTime, line.CheckOutTime).To);
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeCheckOutUndone, @event.RequestId, today, [Span(line.RoomTypeId, (today, last))], ct);
    }

    /// <summary>Chuyển phòng KHÁC loại: cả loại cũ và loại mới từ ngày hệ thống tới đêm cuối.</summary>
    public async Task HandleAsync(ReservationRoomMovedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (@event.FromRoomTypeId == @event.ToRoomTypeId || !await IsEnabledAsync(@event.HotelId, ct))
            return;
        var line = await LineAsync(@event.HotelId, @event.ReservationRoomId, ct);
        if (line is null || line.RentalType == ERentalType.Hour)
            return;

        var today = await TodayAsync(ct);
        var last = ChannelChangeRules.Latest(today, ChannelChangeRules.Nights(line.CheckInTime, line.CheckOutTime).To);
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeRoomMoved, null, today, [Span(@event.FromRoomTypeId, (today, last)), Span(@event.ToRoomTypeId, (today, last))], ct);
    }

    /// <summary>Đặt / đóng / gia hạn khoá phòng: loại của phòng bị khoá; không có ngày cuối ⇒ tới hết cửa sổ (BR-M16-062).</summary>
    public async Task HandleAsync(RoomBlockChangedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!await IsEnabledAsync(@event.HotelId, ct))
            return;
        var room = await _rooms.FirstOrDefaultAsync(x => x.Id == @event.RoomId && x.HotelId == @event.HotelId, cancellationToken: ct);
        if (room is null)
            return;

        var today = await TodayAsync(ct);
        // [Rule] Khoá quá ngày dự kiến mà chưa đóng chiếm MỌI đêm về sau (RoomBlockRules.EffectiveTo ⇒ null) nên đóng khoá đó nhả tới hết cửa sổ, không chỉ đêm nay.
        // Gia hạn cũng vậy: khoá CŨ có thể đang quá hạn, các đêm sau hạn mới được nhả; sự kiện không mang hạn cũ nên tính tới hết cửa sổ.
        var endsAtPlanned = @event.ChangeType != RoomBlockChangedEvent.Extended && @event.PlannedEndDate is { } planned && DateOnly.FromDateTime(planned) >= today;
        var to = endsAtPlanned ? DateOnly.FromDateTime(@event.PlannedEndDate!.Value) : DateOnly.MaxValue;
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeRoomBlockChanged, null, today, [Span(room.RoomTypeId, (DateOnly.FromDateTime(@event.StartDate), to))], ct);
    }

    /// <summary>Thêm / ngừng / bật lại / đổi loại / xoá phòng: số phòng của loại đổi từ ngày hệ thống tới hết cửa sổ.</summary>
    public async Task HandleAsync(RoomChangedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!await IsEnabledAsync(@event.HotelId, ct))
            return;
        var today = await TodayAsync(ct);
        int[] typeIds = @event.OldRoomTypeId is { } old && old != @event.RoomTypeId ? [@event.RoomTypeId, old] : [@event.RoomTypeId];
        await WriteAsync(@event.HotelId, ChannelChangeRules.CodeRoomChanged, null, today, typeIds.Select(id => Span(id, (today, DateOnly.MaxValue))), ct);
    }

    /// <summary>Huỷ / hoàn tác huỷ: đúng khoảng đêm của phòng-đơn.</summary>
    private async Task WriteStayAsync(int hotelId, int reservationRoomId, string code, string? requestId, CancellationToken ct)
    {
        if (!await IsEnabledAsync(hotelId, ct))
            return;
        var line = await LineAsync(hotelId, reservationRoomId, ct);
        if (line is null || line.RentalType == ERentalType.Hour)
            return;
        await WriteAsync(hotelId, code, requestId, await TodayAsync(ct), [Span(line.RoomTypeId, ChannelChangeRules.Nights(line.CheckInTime, line.CheckOutTime))], ct);
    }

    private async Task WriteAsync(int hotelId, string code, string? requestId, DateOnly today, IEnumerable<(int RoomTypeId, DateOnly From, DateOnly To)> spans, CancellationToken ct)
    {
        var now = AppClock.Now;   // [giờ-thật] mốc xếp hàng và lần thử kế, không phải ngày nghiệp vụ
        var rows = new List<ChannelChange>();
        foreach (var span in spans.Distinct())
        {
            if (ChannelChangeRules.Clip(span.From, span.To, today) is not { } window)
                continue;
            rows.Add(new ChannelChange
            {
                HotelId = hotelId, RoomTypeId = span.RoomTypeId, DateFrom = window.From, DateTo = window.To,
                SourceEventCode = code, SourceEventId = ChannelChangeRules.SourceId(requestId),
                Status = EChannelChangeStatus.Pending, NextAttemptAt = now, CreatedDate = now,
            });
        }

        if (rows.Count == 0)
            return;
        await _changes.AddRangeAsync(rows, ct);
        await _changes.SaveChangesAsync(ct);
    }

    private async Task<bool> IsEnabledAsync(int hotelId, CancellationToken ct)
        => (await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct))?.ChannelSyncEnabled == true;

    private Task<ReservationRoom?> LineAsync(int hotelId, int reservationRoomId, CancellationToken ct)
        => _reservationRooms.FirstOrDefaultAsync(x => x.Id == reservationRoomId && x.HotelId == hotelId, cancellationToken: ct);

    private async Task<DateOnly> TodayAsync(CancellationToken ct)
        => DateOnly.FromDateTime((await _timeSystem.GetAsync(ct))?.Date ?? AppClock.Now);   // [giờ-thật] chỉ khi khách sạn chưa có ngày hệ thống

    /// <summary>Thuê GIỜ không chiếm số phòng trống (decisions Reservation #95.1).</summary>
    private static bool HoldsStock(ReservationRoom line) => line.RentalType != ERentalType.Hour;

    private static (int RoomTypeId, DateOnly From, DateOnly To) Span(int roomTypeId, (DateOnly From, DateOnly To) nights) => (roomTypeId, nights.From, nights.To);

    private static DateTime? Earliest(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : a < b ? a : b;

    private static DateTime? Latest(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : a > b ? a : b;
}
