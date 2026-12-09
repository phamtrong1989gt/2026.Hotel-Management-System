using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ phòng thông nhau (MOD-02 · F-02-07; module <c>RoomConnection</c>) — bảng nối thuần KHÔNG <c>Id</c> / <c>HotelId</c>: phạm vi khách sạn THỪA HƯỞNG từ <c>Room</c> (R-02-07-4) — mọi hàm nạp phòng bằng <c>IRoomRepository</c> CÓ PHẠM VI (phòng khách sạn khác ⇒ 403; không còn ⇒ lỗi dưới ô).
/// Liên kết KHÔNG định hướng: mỗi cặp một dòng, <c>RoomId</c> nhỏ hơn đứng trước, kiểm trùng theo cặp không thứ tự (R-02-07-1/2); không nối phòng với chính nó (R-02-07-3); phòng được chọn phải đang Sử dụng (R-02-07-5); chỉ thêm / xoá, không sửa (R-02-07-8).
/// Mỗi thao tác sinh MỘT dòng nhật ký theo PHÒNG ĐANG MỞ (đối tượng <c>Room</c>) cùng giao dịch (R-02-07-10); KHÔNG phát sự kiện. Dịch vụ KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>.
/// </summary>
public class RoomConnectionService : IRoomConnectionService
{
    /// <summary>Cỡ trang mặc định của ô chọn phòng (R-02-07-11).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa của ô chọn phòng (R-02-07-11).</summary>
    private const int MaxPageSize = 100;

    private const string MSG_ROOM_NOT_FOUND = "Phòng không tồn tại";
    private const string MSG_DUPLICATE = "Hai phòng này đã thông nhau";
    private const string MSG_ROOM_INACTIVE = "Chỉ chọn được phòng đang sử dụng";

    private readonly ILogger _logger;
    private readonly IRoomConnectionRepository _repository;
    private readonly IRoomRepository _roomRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IFloorRepository _floorRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ với repository bảng nối + phòng / khu vực / tầng / loại phòng có phạm vi (chỉ đọc, hiển thị) + nhật ký + giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository bảng nối phòng thông nhau.</param>
    /// <param name="roomRepository">Repository phòng (có phạm vi) — kiểm hai phòng cùng khách sạn.</param>
    /// <param name="zoneRepository">Repository khu vực — tên hiển thị.</param>
    /// <param name="floorRepository">Repository tầng — tên hiển thị.</param>
    /// <param name="roomTypeRepository">Repository loại phòng — tên hiển thị.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public RoomConnectionService(
        ILogger<RoomConnectionService> logger,
        IRoomConnectionRepository repository,
        IRoomRepository roomRepository,
        IZoneRepository zoneRepository,
        IFloorRepository floorRepository,
        IRoomTypeRepository roomTypeRepository,
        ILogService logService,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _roomRepository = roomRepository;
        _zoneRepository = zoneRepository;
        _floorRepository = floorRepository;
        _roomTypeRepository = roomTypeRepository;
        _logService = logService;
        _transaction = transaction;
    }

    /// <summary>
    /// Hàm làm gì: các phòng đang thông nhau với phòng đang mở — đọc CẢ HAI chiều của cặp (R-02-07-9), mỗi dòng nêu mã, khu vực, tầng, loại phòng của phòng kia. Tham số: <paramref name="command"/> — phòng đang mở; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách sắp theo mã phòng kia. Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403; phòng không còn ⇒ «Dữ liệu không tồn tại».
    /// </summary>
    /// <param name="command">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách phòng thông nhau.</returns>
    public async Task<APIResponse<List<RoomConnectionDTO>>> GetByRoom(RoomConnectionListCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<RoomConnectionDTO>>.WithMessage(false, "Phòng không được để trống", nameof(RoomConnectionListCommand.RoomId));
            var roomId = command.RoomId.Value;
            if (await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct) is null)   // khách sạn khác ⇒ 403
                return APIResponseWith<List<RoomConnectionDTO>>.WithMessage(false, ResponseMessages.NotFound, nameof(RoomConnectionListCommand.RoomId));

            var pairs = await _repository.GetByRoomAsync(roomId, ct);
            var otherIds = pairs.Select(x => x.RoomId == roomId ? x.ConnectedRoomId : x.RoomId).Distinct().ToList();
            var rooms = otherIds.Count == 0
                ? []
                : (await _roomRepository.SearchAsync(x => otherIds.Contains(x.Id), select: x => new { x.Id, x.Code, x.ZoneId, x.FloorId, x.RoomTypeId, x.Status }, cancellationToken: ct)).ToDictionary(x => x.Id);
            var names = await NamesAsync(rooms.Values.Select(x => x.ZoneId).ToList(), rooms.Values.Select(x => x.FloorId).ToList(), rooms.Values.Select(x => x.RoomTypeId).ToList(), ct);

            var items = otherIds
                .Where(rooms.ContainsKey)
                .Select(id => rooms[id])
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x => new RoomConnectionDTO
                {
                    RoomId = roomId,
                    OtherRoomId = x.Id,
                    Code = x.Code,
                    ZoneName = names.Zones.GetValueOrDefault(x.ZoneId, string.Empty),
                    FloorName = names.Floors.GetValueOrDefault(x.FloorId, string.Empty),
                    RoomTypeName = names.Types.GetValueOrDefault(x.RoomTypeId, string.Empty),
                    OtherStatus = x.Status,
                })
                .ToList();
            return APIResponseWith<List<RoomConnectionDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomConnectionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ô chọn phòng của hộp «Thêm phòng thông nhau» — CHỈ phòng đang Sử dụng, cùng khách sạn, khác phòng đang mở và CHƯA thông nhau với nó (R-02-07 «Thêm» bước 1); tìm theo mã, phân trang + đếm ở máy chủ, sắp <c>Order</c> rồi <c>Code</c> (R-02-07-11, DC-14).
    /// Tham số: <paramref name="command"/> — phòng đang mở + từ khoá + trang; <paramref name="ct"/> — token huỷ. Trả về: trang phòng kèm tổng số. Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403.
    /// </summary>
    /// <param name="command">Phòng đang mở + từ khoá + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng được phép chọn.</returns>
    public async Task<APIResponse<List<RoomConnectionRoomOptionDTO>>> SearchRooms(RoomConnectionLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<RoomConnectionRoomOptionDTO>>.WithMessage(false, "Phòng không được để trống", nameof(RoomConnectionLookupCommand.RoomId));
            var roomId = command.RoomId.Value;
            if (await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct) is null)   // khách sạn khác ⇒ 403
                return APIResponseWith<List<RoomConnectionRoomOptionDTO>>.WithMessage(false, ResponseMessages.NotFound, nameof(RoomConnectionLookupCommand.RoomId));

            var connected = (await _repository.GetByRoomAsync(roomId, ct)).Select(x => x.RoomId == roomId ? x.ConnectedRoomId : x.RoomId).ToList();
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var page = await _roomRepository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize),
                x => x.Status && x.Id != roomId && !connected.Contains(x.Id) && (key == "" || x.Code.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct);
            var rooms = page.Data ?? [];
            var names = await NamesAsync([], rooms.Select(x => x.FloorId).ToList(), rooms.Select(x => x.RoomTypeId).ToList(), ct);
            var items = rooms.Select(x =>
            {
                var floor = names.Floors.GetValueOrDefault(x.FloorId, string.Empty);
                var type = names.Types.GetValueOrDefault(x.RoomTypeId, string.Empty);
                return new RoomConnectionRoomOptionDTO { Id = x.Id, Code = x.Code, FloorName = floor, RoomTypeName = type, DisplayName = $"{x.Code} - {floor} - {type}" };
            }).ToList();
            return APIResponse<List<RoomConnectionRoomOptionDTO>>.CreatePaged(items, page.Total, page.PageSize, page.PageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomConnectionRoomOptionDTO>>(ex); }
    }

    /// <summary>Thêm MỘT cặp phòng thông nhau.</summary>
    /// <param name="model">Hai phòng (thứ tự bất kỳ — máy chủ tự sắp).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa thêm (theo phía phòng đang mở); hoặc lỗi dưới ô.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: bắt buộc → nối chính nó ⇒ SELF_CONNECT (R-02-07-3) → CẢ HAI phòng cùng khách sạn (khách sạn khác ⇒ 403; không còn ⇒ lỗi dưới ô — R-02-07-4) → CẢ HAI phòng (phòng chủ và phòng được chọn) đang Sử dụng ⇒ ROOM_INACTIVE (R-02-07-5; phòng chủ chặn từ review Room 2026-12-02)
    /// → cặp đã có theo CẢ HAI chiều ⇒ DUPLICATE «Hai phòng này đã thông nhau» (R-02-07-1). Ghi MỘT dòng với <c>RoomId</c> nhỏ hơn đứng trước (R-02-07-1/2); khoá chính ghép chặn trùng khi hai request đua nhau ⇒ DUPLICATE.
    /// [Concurrency] Kiểm trước NGOÀI giao dịch (báo sớm) rồi ĐỌC LẠI hai phòng + trùng TRONG giao dịch SERIALIZABLE ngay trước khi ghi (decisions #13, A-140 C3) — Xoá / Ngừng phòng chen vào không để dòng nối mồ côi; nạn nhân bế tắc 1205 ⇒ ConcurrentWrite.
    /// [Side-effect] INSERT <c>dbo.RoomConnection</c> + MỘT dòng <c>adm.Log</c> theo phòng đang mở cùng giao dịch (R-02-07-10); KHÔNG phát sự kiện.
    /// </remarks>
    public async Task<APIResponse<RoomConnectionDTO>> Create(CreateRoomConnectionCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.RoomId is not > 0)
                return APIResponseWith<RoomConnectionDTO>.WithMessage(false, "Phòng không được để trống", nameof(CreateRoomConnectionCommand.RoomId));
            if (model.ConnectedRoomId is not > 0)
                return APIResponseWith<RoomConnectionDTO>.WithMessage(false, "Phòng thông nhau không được để trống", nameof(CreateRoomConnectionCommand.ConnectedRoomId));
            var roomId = model.RoomId.Value;
            var otherId = model.ConnectedRoomId.Value;
            if (roomId == otherId)
                return APIResponseWith<RoomConnectionDTO>.WithMessage(false, "Một phòng không thể thông nhau với chính nó", nameof(CreateRoomConnectionCommand.ConnectedRoomId));

            var (precheck, _, _) = await CheckConnectableAsync(roomId, otherId, ct);
            if (precheck != null)
                return precheck;

            var low = Math.Min(roomId, otherId);
            var high = Math.Max(roomId, otherId);
            var (blocked, current, other) = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // ĐỌC LẠI trong giao dịch SERIALIZABLE (decisions #13): khoá hàng hai phòng và khoảng (low, high) tới khi commit — Xoá / Ngừng phòng chen vào phải chờ, hoặc lượt này thấy phòng đã mất / đã Ngừng.
                var check = await CheckConnectableAsync(roomId, otherId, ct);
                if (check.Error != null)
                    return check;

                var room = check.Current!;
                await _repository.AddAsync(new RoomConnection { RoomId = low, ConnectedRoomId = high }, ct);
                await _logService.AddLogAsync("Room", room.Id, $"Thêm phòng thông nhau: {ChangeLogText.Empty} → {ChangeLogText.Quote(check.Other!.Code)}");
                await _repository.SaveChangesAsync(ct);
                return check;
            }, System.Data.IsolationLevel.Serializable, ct);
            if (blocked != null)
                return blocked;
            // Dựng DTO (ba truy vấn tên khu vực / tầng / loại phòng) SAU commit — không giữ khoá khoảng SERIALIZABLE lâu hơn cần (review lại đợt 2 Lô 5, decisions #15).
            return APIResponseWith<RoomConnectionDTO>.StatusOk(await ToDtoAsync(current!.Id, other!, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomConnectionCommand.ConnectedRoomId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá với Xoá / Ngừng phòng): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống.
            _logger.LogInformation("Deadlock khi thêm phòng thông nhau ({RoomId}, {OtherRoomId}) — giao dịch đã huỷ, báo người dùng thử lại.", model.RoomId, model.ConnectedRoomId);
            return APIResponseWith<RoomConnectionDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomConnectionDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: kiểm một cặp phòng có thêm được không — CẢ HAI phòng còn và cùng khách sạn (khác ⇒ 403; không còn ⇒ lỗi dưới ô — R-02-07-4) → phòng CHỦ đang Sử dụng (A-141 (6), decisions #7; lỗi ô RoomId)
    /// → phòng được chọn đang Sử dụng (R-02-07-5; lỗi ô ConnectedRoomId) → cặp chưa có theo cả hai chiều (R-02-07-1). Gọi hai lần: trước giao dịch (báo sớm) và TRONG giao dịch SERIALIZABLE (đọc lại ngay trước khi ghi — decisions #13).
    /// Tham số: <paramref name="roomId"/> phòng đang mở; <paramref name="otherId"/> phòng được chọn; <paramref name="ct"/>. Trả về: (lỗi hoặc <c>null</c>, phòng chủ, phòng kia). Tác dụng phụ: chỉ đọc; có thể ném 403 qua phạm vi khách sạn.
    /// </summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="otherId">Phòng được chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi (nếu có) + hai phòng đã nạp.</returns>
    private async Task<(APIResponse<RoomConnectionDTO>? Error, Room? Current, Room? Other)> CheckConnectableAsync(int roomId, int otherId, CancellationToken ct)
    {
        var current = await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct);   // khách sạn khác ⇒ 403
        if (current is null)
            return (APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_ROOM_NOT_FOUND, nameof(CreateRoomConnectionCommand.RoomId)), null, null);
        var other = await _roomRepository.GetByIdAsync(otherId, cancellationToken: ct);    // khách sạn khác ⇒ 403
        if (other is null)
            return (APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_ROOM_NOT_FOUND, nameof(CreateRoomConnectionCommand.ConnectedRoomId)), current, null);
        // Phòng CHỦ (đang mở hộp) ngừng sử dụng cũng bị chặn, cùng câu với phòng kia (R-02-07-5, A-141 (6); Room decisions #10 — review Room 2026-12-02; RoomConnection decisions #7); lỗi gắn ô RoomId.
        if (!current.Status)
            return (APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_ROOM_INACTIVE, nameof(CreateRoomConnectionCommand.RoomId)), current, other);
        if (!other.Status)
            return (APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_ROOM_INACTIVE, nameof(CreateRoomConnectionCommand.ConnectedRoomId)), current, other);
        var low = Math.Min(roomId, otherId);
        var high = Math.Max(roomId, otherId);
        if (await _repository.AnyAsync(x => x.RoomId == low && x.ConnectedRoomId == high, ct))
            return (APIResponseWith<RoomConnectionDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomConnectionCommand.ConnectedRoomId)), current, other);
        return (null, current, other);
    }

    /// <summary>Gỡ MỘT cặp phòng thông nhau (xoá thật dòng nối — R-02-07-7).</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="otherRoomId">Phòng kia của cặp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ; hoặc «Dữ liệu không tồn tại» khi cặp / phòng không còn (đã bị người khác gỡ).</returns>
    /// <remarks>
    /// [Rule] Không đếm tham chiếu (không bản ghi nào tham chiếu <c>RoomConnection</c>); đơn đã xếp phòng KHÔNG đổi. Cặp tra theo thứ tự đã sắp (nhỏ trước) nên truyền hai phòng theo thứ tự nào cũng được. Phòng khách sạn khác ⇒ 403.
    /// [Side-effect] DELETE <c>dbo.RoomConnection</c> + MỘT dòng <c>adm.Log</c> theo phòng đang mở cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<RoomConnectionDTO>> Delete(int roomId, int otherRoomId, CancellationToken ct = default)
    {
        try
        {
            var current = await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct);   // khách sạn khác ⇒ 403
            var other = await _roomRepository.GetByIdAsync(otherRoomId, cancellationToken: ct);
            if (current is null || other is null)
                return APIResponseWith<RoomConnectionDTO>.WithMessage(false, ResponseMessages.NotFound);

            var low = Math.Min(roomId, otherRoomId);
            var high = Math.Max(roomId, otherRoomId);
            var pair = await _repository.FirstOrDefaultAsync(x => x.RoomId == low && x.ConnectedRoomId == high, asNoTracking: false, cancellationToken: ct);
            if (pair is null)
                return APIResponseWith<RoomConnectionDTO>.WithMessage(false, ResponseMessages.NotFound);

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _repository.Delete(pair);
                await _logService.AddLogAsync("Room", current.Id, $"Gỡ phòng thông nhau: {ChangeLogText.Quote(other.Code)} → {ChangeLogText.Empty}");
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<RoomConnectionDTO>.StatusOk(await ToDtoAsync(current.Id, other, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Cặp phòng thông nhau ({RoomId}, {OtherRoomId}) không còn khi gỡ (đã bị gỡ bởi người khác) — trả 'Dữ liệu không tồn tại'.", roomId, otherRoomId);
            return APIResponseWith<RoomConnectionDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomConnectionDTO>(ex); }
    }

    /// <summary>Hàm làm gì: dựng dòng DTO của phòng kia (mã + tên khu vực / tầng / loại phòng). Tham số: <paramref name="roomId"/> — phòng đang mở; <paramref name="other"/> — phòng kia. Trả về: DTO. Tác dụng phụ: ba truy vấn đọc tên.</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="other">Phòng kia.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng DTO.</returns>
    private async Task<RoomConnectionDTO> ToDtoAsync(int roomId, Room other, CancellationToken ct)
    {
        var names = await NamesAsync([other.ZoneId], [other.FloorId], [other.RoomTypeId], ct);
        return new RoomConnectionDTO
        {
            RoomId = roomId,
            OtherRoomId = other.Id,
            Code = other.Code,
            ZoneName = names.Zones.GetValueOrDefault(other.ZoneId, string.Empty),
            FloorName = names.Floors.GetValueOrDefault(other.FloorId, string.Empty),
            RoomTypeName = names.Types.GetValueOrDefault(other.RoomTypeId, string.Empty),
            OtherStatus = other.Status,
        };
    }

    /// <summary>Hàm làm gì: nạp TÊN khu vực / tầng / loại phòng theo lô bằng BA truy vấn (có phạm vi, không N+1). Tham số: ba danh sách Id (rỗng ⇒ bỏ qua truy vấn đó). Trả về: ba từ điển «Id → Tên». Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="zoneIds">Các Id khu vực.</param>
    /// <param name="floorIds">Các Id tầng.</param>
    /// <param name="typeIds">Các Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba từ điển tên.</returns>
    private async Task<(Dictionary<int, string> Zones, Dictionary<int, string> Floors, Dictionary<int, string> Types)> NamesAsync(
        IReadOnlyCollection<int> zoneIds, IReadOnlyCollection<int> floorIds, IReadOnlyCollection<int> typeIds, CancellationToken ct)
    {
        var z = zoneIds.Distinct().ToList();
        var f = floorIds.Distinct().ToList();
        var t = typeIds.Distinct().ToList();
        var zones = z.Count == 0 ? [] : (await _zoneRepository.SearchAsync(x => z.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var floors = f.Count == 0 ? [] : (await _floorRepository.SearchAsync(x => f.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var types = t.Count == 0 ? [] : (await _roomTypeRepository.SearchAsync(x => t.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        return (zones, floors, types);
    }
}
