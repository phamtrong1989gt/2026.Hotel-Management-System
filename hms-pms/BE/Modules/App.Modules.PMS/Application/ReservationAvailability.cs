using System.Linq.Expressions;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IReservationAvailability"/> bằng các repository có phạm vi (không đụng DbContext). Tính trong bộ nhớ trên tập phòng / khoá / phòng-đơn của KHÁCH SẠN đang mở.</summary>
public sealed class ReservationAvailability : IReservationAvailability
{
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IZoneRepository _zones;
    private readonly IRoomBlockRepository _blocks;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly ITimeSystemView _timeSystem;
    private readonly Func<DateTime> _clock;

    /// <summary>Hàm làm gì: khởi tạo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Phòng.</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="zones">Khu vực.</param>
    /// <param name="blocks">Khoá phòng.</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="clock">Đồng hồ (giờ thật) làm đầu vào của <see cref="BusinessNow"/> — null ⇒ <c>AppClock.Now</c>; test tiêm giờ cố định để điều khiển luật quá hạn (decisions #107 mục 1).</param>
    public ReservationAvailability(IRoomRepository rooms, IRoomTypeRepository roomTypes, IZoneRepository zones, IRoomBlockRepository blocks, IReservationRoomRepository reservationRooms, ITimeSystemView timeSystem,
        Func<DateTime>? clock = null)
    {
        _rooms = rooms;
        _roomTypes = roomTypes;
        _zones = zones;
        _blocks = blocks;
        _reservationRooms = reservationRooms;
        _timeSystem = timeSystem;
        _clock = clock ?? (() => AppClock.Now);   // [giờ-thật] chỉ làm ĐẦU VÀO của ReservationActualTimeRules.BusinessNow (#107) — không gán vào trường nghiệp vụ
    }

    /// <inheritdoc />
    public DateTime BusinessNow(DateTime systemDate) => ReservationActualTimeRules.BusinessNow(_clock(), systemDate);

    /// <inheritdoc />
    public async Task<List<ReservationAvailabilityDTO>> GetByRoomTypeAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var rows = await GetNightlyAsync(roomTypeId, from, to, ct);
        return rows.GroupBy(x => x.RoomTypeId)
            .Select(g => g.OrderBy(x => x.Available).First())
            .Select(x => new ReservationAvailabilityDTO
            {
                RoomTypeId = x.RoomTypeId, RoomTypeName = x.RoomTypeName, GuestNumber = x.GuestNumber, TotalRooms = x.TotalRooms, HeldRooms = x.HeldRooms, Available = x.Available,
                // THÊM 2026-12-04 theo dev (decisions #102 mục 1): Tồn TỪNG ĐÊM cho tooltip cột «Còn trống» (đêm thắt cổ chai = Available nhỏ nhất)
                Nights = [.. rows.Where(n => n.RoomTypeId == x.RoomTypeId).OrderBy(n => n.Night).Select(n => new ReservationStockNightDTO { Night = n.Night, TotalRooms = n.TotalRooms, Available = n.Available })],
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<ReservationNightAvailabilityDTO>> GetNightlyAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        // Mọi loại ⇒ chỉ loại đang Sử dụng (ô Tồn của form tạo đơn); hỏi ĐÚNG một loại ⇒ tính cả loại đã Ngừng (A-146 mục 7: đơn CŨ kéo dài / hoàn tác vẫn có Tồn thật — chọn MỚI loại Ngừng đã bị chặn ở lệnh ghi).
        var types = await _roomTypes.GetAllAsync(x => roomTypeId == null ? x.Status : x.Id == roomTypeId, ct);
        if (types.Count == 0)
            return [];
        var rentalZoneIds = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToHashSet();
        var rooms = (await _rooms.GetAllAsync(x => x.Status, ct)).Where(x => rentalZoneIds.Contains(x.ZoneId)).ToList();
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date ?? from.Date;
        var roomIds = rooms.Select(x => x.Id).ToList();
        var blocks = await _blocks.GetAllAsync(BlocksReaching(roomIds, from, systemDate), ct);
        // ĐỔI 2026-12-04 theo dev (decisions #95.1): phòng-đơn THUÊ GIỜ (Booked / Checkin) KHÔNG chiếm Tồn — «coi như phòng đó TRỐNG»; chỉ thuê ngày vào HeldRooms.
        // Trùng PHÒNG THẬT của phòng-đơn thuê giờ vẫn chặn ở INV-15 (FindConflictAsync — không lọc kiểu thuê) và chỉ mục UX_ReservationRoom_RoomId_Checkin.
        // ĐỔI 2026-12-04 theo dev (decisions #102 mục 2): đêm NGÀY HỆ THỐNG nằm trong khoảng ⇒ nạp thêm phòng-đơn Checkin thuê ngày ở QUÁ HẠN (ngày trả dự kiến ≤ ngày hệ thống) — vẫn giữ đêm đó.
        // Chỉ nạp phòng-đơn chồng khoảng (+ Checkin quá hạn); chỉ mục gợi ý: backlog «VW-02 — chỉ mục (HotelId, Status, CheckOutTime)».
        var fromDay = from.Date;
        var toNext = to.Date.AddDays(1);
        var sysDay = systemDate.Date;
        var sysNext = sysDay.AddDays(1);
        var sysInRange = sysDay >= fromDay && sysDay < fromDay.AddDays(Math.Max((to.Date - fromDay).Days, 1));
        var held = await _reservationRooms.GetAllAsync(x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin) && x.RentalType != ERentalType.Hour
            && ((x.CheckInTime < toNext && x.CheckOutTime >= fromDay) || (sysInRange && x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < sysNext)), ct);

        // ĐỔI 2026-12-04 theo dev (decisions #102 mục 3): cộng dồn theo mốc + cộng dồn tiền tố (thay đếm lồng loại × đêm × phòng-đơn) — kết quả y hệt cách cũ.
        // ĐỔI 2026-12-04 theo dev (decisions #107 mục 1): quá hạn ⇔ giờ trả dự kiến < GIỜ NGHIỆP VỤ HIỆN TẠI (truy vấn trên vẫn nạp dư Checkin trả ≤ ngày hệ thống; hàm thuần quyết định).
        return ReservationStockMath.Nightly(types, rooms, blocks, held, from, to, BusinessNow(systemDate));
    }

    /// <inheritdoc />
    public async Task<List<ReservationAvailabilityDTO>> GetByWindowAsync(int? roomTypeId, DateTime checkIn, DateTime checkOut, ReservationStockSettings settings, CancellationToken ct = default)
    {
        var types = await _roomTypes.GetAllAsync(x => roomTypeId == null ? x.Status : x.Id == roomTypeId, ct);
        if (types.Count == 0)
            return [];
        var end = checkOut + settings.Buffer;
        var (rooms, blocks, held, systemDate) = await WindowDataAsync(checkIn, end > checkIn ? end : checkIn.AddTicks(1), settings.Buffer, ct);
        return ReservationStockTimeline.ByWindow(types, rooms, blocks, held, checkIn, checkOut, BusinessNow(systemDate), settings);   // quá hạn theo giờ nghiệp vụ (#107 mục 1)
    }

    /// <inheritdoc />
    public Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, CancellationToken ct = default)
        => CheckDemandCoreAsync(roomTypeId, demand, settings, null, ct);

    /// <inheritdoc />
    public Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, DateTime businessNow, CancellationToken ct = default)
        => CheckDemandCoreAsync(roomTypeId, demand, settings, businessNow, ct);

    /// <summary>Quét nhu cầu của MỘT loại; <paramref name="businessNow"/> null ⇒ đọc đồng hồ ở đây (đường cũ), có giá trị ⇒ dùng mốc nơi gọi đã đọc (decisions #108).</summary>
    private async Task<ReservationStockWindow> CheckDemandCoreAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, DateTime? businessNow, CancellationToken ct)
    {
        var spans = demand.Where(x => x.To > x.From && x.Count > 0).ToList();
        if (spans.Count == 0)
            return new ReservationStockWindow(false, 0, 0, 0, 0, false, null);
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == roomTypeId, cancellationToken: ct);   // KỂ CẢ loại đã Ngừng (A-146 mục 7)
        var (rooms, blocks, held, systemDate) = await WindowDataAsync(spans.Min(x => x.From), spans.Max(x => x.To), settings.Buffer, ct);
        return ReservationStockTimeline.Demand(type, rooms, blocks, held, spans, businessNow ?? BusinessNow(systemDate), settings);   // quá hạn theo giờ nghiệp vụ (#107 mục 1; mốc chung #108)
    }

    /// <summary>
    /// Nạp phòng dùng được (đang Sử dụng, khu cho thuê), khoá của các phòng đó, phòng-đơn thuê ngày Booked / Checkin CHỒNG khoảng [from, to) theo thời điểm (giờ trả + đệm &gt; from) + Checkin quá hạn khi khoảng chạm ngày hệ thống (#102 mục 2), và ngày hệ thống. Chỉ đọc.
    /// </summary>
    private async Task<(List<Room> Rooms, List<RoomBlock> Blocks, List<ReservationRoom> Held, DateTime SystemDate)> WindowDataAsync(DateTime from, DateTime to, TimeSpan buffer, CancellationToken ct)
    {
        var rentalZoneIds = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToHashSet();
        var rooms = (await _rooms.GetAllAsync(x => x.Status, ct)).Where(x => rentalZoneIds.Contains(x.ZoneId)).ToList();
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date ?? from.Date;
        var roomIds = rooms.Select(x => x.Id).ToList();
        var blocks = await _blocks.GetAllAsync(BlocksReaching(roomIds, from - buffer, systemDate), ct);
        var outFloor = from - buffer;   // giờ trả + đệm > from
        var sysNext = systemDate.Date.AddDays(1);
        var overdueReach = sysNext > from;
        var held = await _reservationRooms.GetAllAsync(x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin) && x.RentalType != ERentalType.Hour
            && x.CheckInTime < to && (x.CheckOutTime > outFloor || (overdueReach && x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < sysNext)), ct);
        return (rooms, [.. blocks], [.. held], systemDate);
    }

    /// <inheritdoc />
    public Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default)
        => FindConflictCoreAsync(roomId, from, to, excludeReservationRoomId, bufferMinutes, null, ct);

    /// <inheritdoc />
    public Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, DateTime businessNow, CancellationToken ct = default)
        => FindConflictCoreAsync(roomId, from, to, excludeReservationRoomId, bufferMinutes, businessNow, ct);

    /// <summary>INV-15 của MỘT phòng; <paramref name="businessNow"/> null ⇒ đọc đồng hồ ở đây (đường cũ), có giá trị ⇒ dùng mốc nơi gọi đã đọc (#116 W3 — cùng mẫu CheckDemandCoreAsync, decisions #108).</summary>
    private async Task<ReservationRoom?> FindConflictCoreAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, DateTime? businessNow, CancellationToken ct)
    {
        var candidates = await _reservationRooms.GetAllAsync(x => x.RoomId == roomId && x.Id != excludeReservationRoomId
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
        if (candidates.Count == 0)
            return null;
        // SỬA 2026-12-04 (review độc lập, decisions #106 mục 5): khách Checkin QUÁ HẠN giữ phòng thật tới hết ngày hệ thống (cùng luật Tồn #102 / #104 — ReservationStockTimeline.HoldsRoom);
        // ngày hệ thống đọc MỘT lần và chỉ khi có phòng-đơn Checkin (Booked không bao giờ quá hạn). Chưa có ngày hệ thống ⇒ như cũ (giờ trả dự kiến).
        // ĐỔI 2026-12-04 theo dev (decisions #107 mục 1, 4): quá hạn ⇔ giờ trả dự kiến < GIỜ NGHIỆP VỤ HIỆN TẠI; MỌI kiểu thuê (khách thuê giờ ở quá giờ giữ phòng thật tới hết ngày hệ thống).
        // #116 W3: nơi gọi truyền mốc ⇒ KHÔNG đọc đồng hồ lần hai (đồng hồ nhảy giữa hai lần đọc không làm lệch kết luận của cùng một lệnh).
        var now = businessNow ?? (candidates.Any(x => x.Status == EReservationRoomStatus.Checkin) && await _timeSystem.GetAsync(ct) is { } system ? BusinessNow(system.Date) : DateTime.MinValue);
        return candidates.OrderBy(x => x.CheckInTime).FirstOrDefault(x => ReservationStockTimeline.HoldsRoom(x, from, to, now, bufferMinutes));
    }

    /// <inheritdoc />
    /// <remarks>A2-3 (R-06-03-8, sửa 2026-12-26): khoảng lưu trú đổi về NGÀY (<see cref="ReservationStockMath.StayDays"/>) trước khi so với khoá — khoá bắt đầu đúng ngày trả không chặn.</remarks>
    public async Task<RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
    {
        var (fromDay, toDay) = ReservationStockMath.StayDays(from, to);
        var blocks = await _blocks.GetAllAsync(BlocksReaching([roomId], from, systemDate), ct);
        return blocks.OrderBy(x => x.StartDate).FirstOrDefault(x => IsEffectiveOver(x, fromDay, toDay, systemDate));
    }

    /// <inheritdoc />
    /// <remarks>Cùng định nghĩa ngày của <see cref="FindBlockAsync"/> (A2-3).</remarks>
    public async Task<HashSet<int>> FindBlockedRoomIdsAsync(IReadOnlyCollection<int> roomIds, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
    {
        if (roomIds.Count == 0)
            return [];
        var (fromDay, toDay) = ReservationStockMath.StayDays(from, to);
        var ids = roomIds.Distinct().ToList();
        var blocks = await _blocks.GetAllAsync(BlocksReaching(ids, from, systemDate), ct);
        return blocks.Where(x => IsEffectiveOver(x, fromDay, toDay, systemDate)).Select(x => x.RoomId).ToHashSet();
    }

    /// <inheritdoc />
    /// <remarks>
    /// Đọc ngày hệ thống (chưa có ⇒ NÉM <see cref="InvalidOperationException"/> — fail-closed, cổng đổi thành Chặn «Không kiểm tra được…»); nạp mọi loại phòng KỂ CẢ loại đã Ngừng và dữ liệu từ giờ nghiệp vụ hiện tại tới vô hạn
    /// (cận trên <see cref="DateTime.MaxValue"/> — cột <c>datetime2(7)</c> chứa được, SQLite của test chạy được), rồi gọi hàm thuần <see cref="ReservationStockTimeline.SupplyCut"/>. Chỉ đọc.
    /// </remarks>
    public async Task<List<ReservationSupplyShortage>> CheckSupplyCutAsync(ReservationSupplyChange change, ReservationStockSettings settings, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date
            ?? throw new InvalidOperationException("Khách sạn chưa có ngày hệ thống — không kiểm tra được tồn phòng (GATE-08).");
        var now = BusinessNow(systemDate);
        var types = await _roomTypes.GetAllAsync(x => true, ct);   // KỂ CẢ loại đã Ngừng (đơn cũ vẫn giữ chỗ — A-146 mục 7)
        var (rooms, blocks, held, _) = await WindowDataAsync(now, DateTime.MaxValue, settings.Buffer, ct);
        return ReservationStockTimeline.SupplyCut(types, rooms, blocks, held, change, now, settings);
    }

    /// <summary>
    /// Điều kiện SQL của MỌI câu đọc khoá phòng ở đây (A-238, K2-14): chỉ lấy khoá còn với tới ngày <paramref name="from"/> trở đi — khoá hết hiệu lực trước đó bỏ ngay ở CSDL (lịch sử khoá không phình câu đọc dưới khoá tồn).
    /// Là TẬP CHA của <see cref="ReservationStockMath.BlockEffectiveOver"/> / <see cref="ReservationStockTimeline.BlockSpan"/> nên kết quả không đổi: khoá đóng giữ tới ngày đóng (dư giờ trả chuẩn của ngày đó);
    /// khoá mở giữ tới ngày cuối dự kiến + 1, còn quá hạn dự kiến thì giữ vô hạn.
    /// </summary>
    /// <param name="roomIds">Phòng cần đọc.</param>
    /// <param name="from">Đầu khoảng đang hỏi.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Điều kiện lọc.</returns>
    public static Expression<Func<RoomBlock, bool>> BlocksReaching(IReadOnlyCollection<int> roomIds, DateTime from, DateTime systemDate)
    {
        var fromDay = from.Date;
        var plannedFloor = fromDay > DateTime.MinValue ? fromDay.AddDays(-1) : fromDay;
        var sysDay = systemDate.Date;
        return x => roomIds.Contains(x.RoomId)
            && (x.ActualEndDate != null ? x.ActualEndDate >= fromDay : x.PlannedEndDate == null || x.PlannedEndDate < sysDay || x.PlannedEndDate >= plannedFloor);
    }

    private static bool IsEffectiveOver(RoomBlock block, DateTime from, DateTime to, DateTime systemDate) => ReservationStockMath.BlockEffectiveOver(block, from, to, systemDate);
}
