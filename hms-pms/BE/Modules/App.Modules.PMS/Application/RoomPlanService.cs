using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IRoomPlanService"/> (MOD-05 · F-05-01 / 02 / 04, module #29 — A-119). Module KHÔNG sở hữu bảng: chỉ ĐỌC qua repository có phạm vi khách sạn (H1) và dịch vụ / khung nhìn có sẵn
/// (VW-01 <see cref="ITimeSystemView"/>, VW-02 <see cref="IReservationAvailability"/>, VW-21 / form tạo đơn qua <see cref="IReservationService"/>); tạo đơn qua <see cref="IReservationByRoomCreator"/> (CMD-01 của MOD-06).
/// Tách phần: <c>.Read.cs</c> (ngữ cảnh, ô đếm, nhóm, phòng, lịch, tìm phòng) · <c>.Detail.cs</c> (bảng chi tiết M3) · <c>.Create.cs</c> (hộp tạo đơn M5).
/// KHÔNG ghi bảng nào, KHÔNG nhật ký riêng, KHÔNG tiêm IPmsDbContext (A-84).
/// </summary>
public partial class RoomPlanService : IRoomPlanService
{
    private readonly ILogger<RoomPlanService> _logger;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IFloorRepository _floors;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomBlockRepository _blocks;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRepository _reservations;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IRoomAdvancedNoteRepository _roomNotes;
    private readonly IAdvancedNoteRepository _advancedNotes;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IReservationAvailability _availability;
    private readonly IReservationService _reservationService;
    private readonly IReservationByRoomCreator _creator;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ (đăng ký bằng <c>AddRoleService</c> — database Operational). Tham số: log kỹ thuật; repository phòng / khu vực / tầng / loại phòng / khoá phòng / phòng-đơn / đơn / đối tác /
    /// nhóm nguồn khách / nhãn của phòng / nhãn / khách sạn (đều có phạm vi khách sạn trừ nhãn của phòng — phạm vi thừa hưởng từ phòng); ngữ cảnh khách sạn; VW-01; VW-02; dịch vụ Đặt phòng (đọc); CMD-01 theo phòng.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="zones">Repository khu vực.</param>
    /// <param name="floors">Repository tầng.</param>
    /// <param name="roomTypes">Repository loại phòng.</param>
    /// <param name="blocks">Repository khoá phòng (VW-07).</param>
    /// <param name="reservationRooms">Repository phòng-đơn (VW-03).</param>
    /// <param name="reservations">Repository đơn (VW-04).</param>
    /// <param name="partners">Repository đối tác (VW-09 nhóm (a)).</param>
    /// <param name="partnerGroups">Repository nhóm nguồn khách.</param>
    /// <param name="roomNotes">Repository nhãn của phòng.</param>
    /// <param name="advancedNotes">Repository nhãn Ghi chú nâng cao (VW-10).</param>
    /// <param name="hotels">Repository khách sạn (CF-07, CF-10, CF-17).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    /// <param name="availability">VW-02 tồn / trùng lịch / khoá.</param>
    /// <param name="reservationService">Dịch vụ Đặt phòng (đọc: form tạo đơn, đối tác, khách trong phòng).</param>
    /// <param name="creator">CMD-01 theo phòng.</param>
    public RoomPlanService(
        ILogger<RoomPlanService> logger,
        IRoomRepository rooms,
        IZoneRepository zones,
        IFloorRepository floors,
        IRoomTypeRepository roomTypes,
        IRoomBlockRepository blocks,
        IReservationRoomRepository reservationRooms,
        IReservationRepository reservations,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IRoomAdvancedNoteRepository roomNotes,
        IAdvancedNoteRepository advancedNotes,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        IReservationAvailability availability,
        IReservationService reservationService,
        IReservationByRoomCreator creator)
    {
        _logger = logger;
        _rooms = rooms;
        _zones = zones;
        _floors = floors;
        _roomTypes = roomTypes;
        _blocks = blocks;
        _reservationRooms = reservationRooms;
        _reservations = reservations;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _roomNotes = roomNotes;
        _advancedNotes = advancedNotes;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _availability = availability;
        _reservationService = reservationService;
        _creator = creator;
    }

    /// <summary>Ngày hệ thống D của khách sạn (VW-01, phần ngày) hoặc null (R-05-01-3).</summary>
    private async Task<DateTime?> SystemDateAsync(CancellationToken ct) => (await _timeSystem.GetAsync(ct))?.Date.Date;

    /// <summary>Khách sạn đang làm việc (CF-07, CF-10, CF-17); null khi không đọc được.</summary>
    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Khu vực loại Hotel của khách sạn (tập hiển thị — R-05-01-2).</summary>
    private async Task<List<Zone>> HotelZonesAsync(CancellationToken ct)
        => await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct);

    /// <summary>
    /// Hàm làm gì: tính trạng thái của MỘT tập phòng tại D bằng HAI truy vấn (khoá của các phòng; phòng-đơn Checkin / Booked còn hiệu lực của các phòng) — không gọi từng phòng (R-05-01-14, 25).
    /// Tham số: phòng; D; ngày sớm nhất cần khoá (khoảng xem của Lịch có thể trước D); token huỷ. Trả về: (trạng thái theo thứ tự phòng vào, mọi khoá đã đọc). Tác dụng phụ: hai lần đọc có phạm vi.
    /// </summary>
    private async Task<(List<RoomPlanRoomState> States, List<RoomBlock> Blocks)> LoadStatesAsync(IReadOnlyList<Room> rooms, DateTime systemDate, DateTime since, CancellationToken ct)
    {
        if (rooms.Count == 0)
            return ([], []);
        var ids = rooms.Select(x => x.Id).Distinct().ToList();
        var floor = since.Date < systemDate.Date ? since.Date : systemDate.Date;
        var blocks = await _blocks.GetAllAsync(x => ids.Contains(x.RoomId) && (x.ActualEndDate == null || x.ActualEndDate > floor), ct);
        var stays = await _reservationRooms.GetAllAsync(
            x => x.RoomId != null && ids.Contains(x.RoomId.Value)
                 && (x.Status == EReservationRoomStatus.Checkin || (x.Status == EReservationRoomStatus.Booked && x.CheckOutTime >= systemDate)), ct);
        var blocksByRoom = blocks.ToLookup(x => x.RoomId);
        var staysByRoom = stays.ToLookup(x => x.RoomId!.Value);
        var states = rooms.Select(r => RoomPlanRules.Evaluate(r, blocksByRoom[r.Id].ToList(), staysByRoom[r.Id].ToList(), systemDate)).ToList();
        return (states, blocks);
    }

    /// <summary>Hàm làm gì: phản hồi từ chối kèm câu (và tên trường nếu có). Tác dụng phụ: không.</summary>
    private static APIResponse<T> Fail<T>(string message, string? field = null) => APIResponseWith<T>.WithMessage(false, message, field);

    /// <summary>Hàm làm gì: chuyển ngoại lệ phạm vi khách sạn (khác khách sạn ⇒ 403 đã ghi ở ngữ cảnh; không tồn tại) thành phản hồi «Dữ liệu không tồn tại»; ngoại lệ khác ⇒ log + lỗi chung. Tác dụng phụ: log kỹ thuật.</summary>
    private APIResponse<T> Handle<T>(Exception ex)
        => ex is HotelAccessDeniedException or HotelReferenceNotFoundException
            ? Fail<T>(RoomPlanRules.MsgNotFound)
            : _logger.LogErrorAndReturn<T>(ex);
}
