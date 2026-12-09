using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-35 <c>KHOA_PHONG_QUA_HAN</c> (Cảnh báo, KHÔNG chặn) — kiểm MOD-05 đăng ký vào GATE-05 của Đóng ngày (F-05-02 R-05-02-34…38; EP-12; NightAuditRules.RequiredClosePairs có cặp (NA-35, MOD-05)). Lớp MỚI của Sơ đồ phòng (#29). CHỈ ĐỌC:
/// MỘT lần đọc khoá OutOfOrder chưa đóng có <c>IsOverdue</c> (ngày cuối dự kiến &lt; D — RoomBlockRules của #12) của phòng thuộc tập hiển thị; không ghi, không khoá, không phát sự kiện, không tự đóng / gia hạn khoá.
/// </summary>
public sealed class RoomPlanBlockOverdueNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "KHOA_PHONG_QUA_HAN";

    private readonly IRoomBlockRepository _blocks;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IFloorRepository _floors;
    private readonly IHotelContext _hotelContext;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository khoá phòng, phòng, khu vực, tầng (có phạm vi khách sạn); ngữ cảnh khách sạn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="blocks">Repository khoá phòng.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="zones">Repository khu vực.</param>
    /// <param name="floors">Repository tầng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public RoomPlanBlockOverdueNightAuditCheck(IRoomBlockRepository blocks, IRoomRepository rooms, IZoneRepository zones, IFloorRepository floors, IHotelContext hotelContext)
    {
        _blocks = blocks;
        _rooms = rooms;
        _zones = zones;
        _floors = floors;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-35", "MOD-05", NightAuditGate.Close);

    /// <summary>Đường sửa của vướng NA-35: Bảng phòng của Sơ đồ phòng, hộp chọn nền chỉ bật Hỏng (R-05-02-37; FE đọc <c>filter=outOfOrder</c>).</summary>
    public const string FixLink = "/main/room-plan?filter=outOfOrder";

    /// <inheritdoc />
    /// <remarks>
    /// [Guard] Ngữ cảnh mang <c>HotelId</c> khác khách sạn đang làm việc ⇒ ném (MOD-11 ghi KIEM_TRA_LOI; R-05-02-38). [Rule] OutOfService KHÔNG bao giờ vướng; khoá đã đóng không vướng; <c>PlannedEndDate</c> = D chưa quá hạn (R-05-02-35).
    /// Thông điệp + ActorUser = <c>CreatedUser</c>, ActedAt = <c>CreatedDate</c>, FixLink = <see cref="FixLink"/> — Bảng phòng chỉ bật ô Hỏng (R-05-02-37; decisions #9). Dòng chi tiết cắt ở <see cref="NightAuditCheckResult.MaxDetailRows"/>, tổng giữ đúng (<see cref="NightAuditCheckResult.From"/>). Không tên khách, không số giấy tờ.
    /// </remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        if (hotelId != context.HotelId)
            throw new HotelAccessDeniedException($"NA-35: ngữ cảnh mang khách sạn #{context.HotelId} khác khách sạn đang làm việc.");

        var d = context.BusinessDate.Date;
        var overdue = await _blocks.GetAllAsync(x => x.Type == ERoomBlockType.OutOfOrder && x.ActualEndDate == null && x.PlannedEndDate != null && x.PlannedEndDate < d, ct);
        overdue = overdue.Where(x => RoomBlockRules.IsOverdue(x.PlannedEndDate, x.ActualEndDate, d)).ToList();
        if (overdue.Count == 0)
            return NightAuditCheckResult.Pass();

        var zoneIds = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToList();
        var roomIds = overdue.Select(x => x.RoomId).Distinct().ToList();
        var rooms = (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id) && x.Status && zoneIds.Contains(x.ZoneId), ct)).ToDictionary(x => x.Id);
        var hits = overdue.Where(x => rooms.ContainsKey(x.RoomId)).ToList();
        if (hits.Count == 0)
            return NightAuditCheckResult.Pass();

        var floors = (await _floors.GetByIdsAsync(rooms.Values.Select(x => x.FloorId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
        var total = hits.Count;
        var issues = hits
            .OrderBy(x => floors.GetValueOrDefault(rooms[x.RoomId].FloorId)?.Order ?? 0).ThenBy(x => rooms[x.RoomId].Code, StringComparer.Ordinal).ThenBy(x => x.Id)
            .Select(x =>
            {
                var room = rooms[x.RoomId];
                var floor = floors.GetValueOrDefault(room.FloorId)?.Name ?? string.Empty;
                var days = (d - x.PlannedEndDate!.Value.Date).Days;
                return new NightAuditIssue(IssueCode, Message(total, d, room.Code, x.StartDate, x.PlannedEndDate.Value, days), NightAuditIssueLevel.Warning, $"Tầng {floor}",
                    x.CreatedUser, x.CreatedDate, FixLink);
            });
        return NightAuditCheckResult.From(issues);
    }

    /// <summary>Hàm làm gì: thông điệp vướng theo R-05-02-36. Tác dụng phụ: không.</summary>
    /// <param name="total">Tổng số khoá quá hạn.</param>
    /// <param name="day">Ngày hệ thống D.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <param name="start">Ngày bắt đầu khoá.</param>
    /// <param name="planned">Ngày dự kiến mở lại.</param>
    /// <param name="days">Số ngày quá hạn.</param>
    /// <returns>Thông điệp.</returns>
    public static string Message(int total, DateTime day, string roomCode, DateTime start, DateTime planned, int days)
        => string.Create(CultureInfo.InvariantCulture,
            $"Còn {total} khoá phòng quá hạn dự kiến chưa đóng; công suất ngày {RoomPlanRules.Day(day)} tính thiếu {total} phòng. Phòng {roomCode}, khoá từ {RoomPlanRules.Day(start)}, dự kiến mở lại {RoomPlanRules.Day(planned)}, quá {days} ngày. Hãy đóng hoặc gia hạn khoá trước khi đóng ngày.");
}
