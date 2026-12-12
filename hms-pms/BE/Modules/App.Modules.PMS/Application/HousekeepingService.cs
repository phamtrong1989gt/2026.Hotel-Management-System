using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IHousekeepingService"/> (MOD-05 · F-05-03, module #30 — K65; A-117). Module KHÔNG sở hữu bảng: CHỈ ghi <c>Room.HousekeepingStatus</c> / <c>HousekeepingNote</c> / <c>HousekeepingUpdatedAt</c>
/// (KHÔNG <c>UpdatedDate</c> / <c>UpdatedUser</c> — R-05-03-3) qua <see cref="IRoomRepository"/> có phạm vi (nạp THEO DÕI rồi <c>SaveChangesAsync</c>, KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> — A-85) và bảng lô dùng chung.
/// Tách phần: <c>.Read.cs</c> (lưới, chip, M1, ngữ cảnh, chọn tất cả, bảng kết quả) · <c>.Update.cs</c> (TX-12 một phòng) · <c>.Batch.cs</c> (lô SM-09).
/// </summary>
public partial class HousekeepingService : IHousekeepingService
{
    /// <summary>Cỡ trang mặc định của lưới (DC-14).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa của lưới (DC-14).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Cột được sắp (chặn sắp theo cột lạ — ListStandard).</summary>
    private static readonly string[] SortableFields = ["Code", "HousekeepingStatus", "HousekeepingNote", "HousekeepingUpdatedAt"];

    private readonly ILogger<HousekeepingService> _logger;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IFloorRepository _floors;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomAdvancedNoteRepository _roomNotes;
    private readonly IAdvancedNoteRepository _advancedNotes;
    private readonly IHotelRepository _hotels;
    private readonly IBatchOperationRepository _batches;
    private readonly IBatchOperationItemRepository _batchItems;
    private readonly ICommandRequestRepository _commandRequests;
    private readonly IHousekeepingRowLock _rowLock;
    private readonly ITimeSystemView _timeSystem;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;
    private readonly IHotelContext _hotelContext;
    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ (đăng ký bằng <c>AddRoleService</c> — nhật ký / giao dịch cùng database Operational). Tham số: log kỹ thuật; repository phòng / khu vực / tầng / loại phòng / nhãn của phòng / nhãn /
    /// khách sạn / lô / dòng lô / chống gửi trùng (đều có phạm vi khách sạn trừ dòng lô — phạm vi thừa hưởng từ lô); khoá hàng TX-12; VW-01; bộ phát sự kiện H3; nhật ký; giao dịch; ngữ cảnh khách sạn; người dùng hiện tại.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="zones">Repository khu vực.</param>
    /// <param name="floors">Repository tầng.</param>
    /// <param name="roomTypes">Repository loại phòng.</param>
    /// <param name="roomNotes">Repository nhãn của phòng.</param>
    /// <param name="advancedNotes">Repository nhãn Ghi chú nâng cao.</param>
    /// <param name="hotels">Repository khách sạn (CF-10, CF-11, CF-31).</param>
    /// <param name="batches">Repository lô.</param>
    /// <param name="batchItems">Repository dòng lô.</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="rowLock">Khoá hàng TX-12.</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    /// <param name="events">Bộ phát sự kiện H3.</param>
    /// <param name="logService">Nhật ký nghiệp vụ.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    public HousekeepingService(
        ILogger<HousekeepingService> logger,
        IRoomRepository rooms,
        IZoneRepository zones,
        IFloorRepository floors,
        IRoomTypeRepository roomTypes,
        IRoomAdvancedNoteRepository roomNotes,
        IAdvancedNoteRepository advancedNotes,
        IHotelRepository hotels,
        IBatchOperationRepository batches,
        IBatchOperationItemRepository batchItems,
        ICommandRequestRepository commandRequests,
        IHousekeepingRowLock rowLock,
        ITimeSystemView timeSystem,
        IEventPublisher events,
        ILogService logService,
        ITransactionExecutor transaction,
        IHotelContext hotelContext,
        ICurrentUserService currentUser)
    {
        _logger = logger;
        _rooms = rooms;
        _zones = zones;
        _floors = floors;
        _roomTypes = roomTypes;
        _roomNotes = roomNotes;
        _advancedNotes = advancedNotes;
        _hotels = hotels;
        _batches = batches;
        _batchItems = batchItems;
        _commandRequests = commandRequests;
        _rowLock = rowLock;
        _timeSystem = timeSystem;
        _events = events;
        _logService = logService;
        _transaction = transaction;
        _hotelContext = hotelContext;
        _currentUser = currentUser;
    }

    /// <summary>Lớp chống gửi trùng dựng trên repository / giao dịch / log CỦA dịch vụ này (không đăng ký DI — xem <see cref="CommandRequestGuard"/>).</summary>
    private CommandRequestGuard Guard() => new(_commandRequests, _transaction, _logger);

    /// <summary>Khách sạn đang làm việc (đọc CF-10, CF-11, CF-31); null khi không đọc được.</summary>
    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Ngày hệ thống D của khách sạn (VW-01, phần ngày) hoặc null.</summary>
    private async Task<DateTime?> SystemDateAsync(CancellationToken ct) => (await _timeSystem.GetAsync(ct))?.Date.Date;

    /// <summary>Id các khu vực loại Hotel của khách sạn (tập hiển thị — R-05-03-6).</summary>
    private async Task<List<int>> HotelZoneIdsAsync(CancellationToken ct)
        => (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToList();

    /// <summary>
    /// Hàm làm gì: điều kiện lọc DÙNG CHUNG của SearchPaged / Count / SelectAll — ô lọc cột + «Tra cứu nâng cao» qua bộ tìm CHUẨN của lõi (<c>SearchBuilder.BuildPredicate</c>), VÀ với tập hiển thị
    /// (Sử dụng ∧ khu vực loại Hotel — R-05-03-6) mà bộ lọc của client không nới được (lessons #19: ghi / chọn theo đúng tập hàng lưới hiện).
    /// Tham số: lệnh; có áp ô lọc trạng thái buồng phòng không (Count bỏ); token huỷ. Trả về: biểu thức. Tác dụng phụ: một lần đọc khu vực; cắt khoảng trắng hai ô chữ của lệnh.
    /// </summary>
    private async Task<Expression<Func<Room, bool>>> BuildFilterAsync(HousekeepingSearchPagedCommand command, bool withStatus, CancellationToken ct)
    {
        var zoneIds = await HotelZoneIdsAsync(ct);
        command.Code = (command.Code ?? string.Empty).Trim();
        command.HousekeepingNote = command.HousekeepingNote?.Trim();
        var statuses = command.HousekeepingStatus;
        Expression<Func<Room, bool>> filter;
        try
        {
            command.HousekeepingStatus = withStatus ? statuses?.Distinct().ToList() : null;
            filter = SearchBuilder.BuildPredicate<Room, HousekeepingSearchPagedCommand>(command);
        }
        finally
        {
            command.HousekeepingStatus = statuses;
        }

        return SearchBuilder.Combine(filter, x => x.Status && zoneIds.Contains(x.ZoneId));
    }

    /// <summary>Hàm làm gì: dựng DTO lưới từ phòng (tên vị trí điền sau). Tham số: phòng. Trả về: DTO. Tác dụng phụ: không.</summary>
    private static HousekeepingRoomDTO ToDto(Room room) => new()
    {
        Id = room.Id,
        Code = room.Code,
        ZoneId = room.ZoneId,
        FloorId = room.FloorId,
        RoomTypeId = room.RoomTypeId,
        Status = room.Status,
        HousekeepingStatus = room.HousekeepingStatus,
        HousekeepingNote = room.HousekeepingNote,
        HousekeepingUpdatedAt = room.HousekeepingUpdatedAt,
    };

    /// <summary>Hàm làm gì: điền tên khu vực / tầng / loại phòng theo lô — BA truy vấn, không N+1. Tham số: các DTO (sửa tại chỗ); token huỷ. Tác dụng phụ: ba lần đọc có phạm vi.</summary>
    private async Task HydrateNamesAsync(List<HousekeepingRoomDTO> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return;
        var zones = (await _zones.GetByIdsAsync(rows.Select(x => x.ZoneId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);
        var floors = (await _floors.GetByIdsAsync(rows.Select(x => x.FloorId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);
        var types = (await _roomTypes.GetByIdsAsync(rows.Select(x => x.RoomTypeId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);
        foreach (var row in rows)
        {
            row.ZoneName = zones.GetValueOrDefault(row.ZoneId);
            row.FloorName = floors.GetValueOrDefault(row.FloorId);
            row.RoomTypeName = types.GetValueOrDefault(row.RoomTypeId);
        }
    }

    /// <summary>Hàm làm gì: phản hồi lỗi kèm mã cho giao diện (ERR-STATE / ERR-BUSY / ROOM_INACTIVE …). Tham số: mã; câu; DTO kèm (có thể null). Trả về: phản hồi Status false. Tác dụng phụ: không.</summary>
    private static APIResponse<HousekeepingUpdateResultDTO> UpdateReject(string code, string message, HousekeepingUpdateResultDTO? data = null)
    {
        var response = APIResponseWith<HousekeepingUpdateResultDTO>.WithMessage(false, message);
        response.Data = data ?? new HousekeepingUpdateResultDTO();
        response.Data.ResultCode = code;
        return response;
    }

    /// <summary>Hàm làm gì: phản hồi lỗi của lệnh lô kèm mã. Tham số: mã; câu; mã ý định gốc. Trả về: phản hồi Status false. Tác dụng phụ: không.</summary>
    private static APIResponse<HousekeepingBatchResultDTO> BatchReject(string code, string message, string requestId)
    {
        var response = APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, message);
        response.Data = new HousekeepingBatchResultDTO { RequestId = requestId, ResultCode = code };
        return response;
    }
}
