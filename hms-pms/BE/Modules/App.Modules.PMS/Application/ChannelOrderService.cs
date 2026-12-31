using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Phần xem của <see cref="IChannelOrderService"/>: danh sách, chip đếm, tình trạng nhận đơn, chi tiết và «Kéo ngay». Các việc trên đơn ở <c>ChannelOrderService.Actions.cs</c>.</summary>
public sealed partial class ChannelOrderService : IChannelOrderService
{
    public const string MsgNotFound = "Không tìm thấy đơn";
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    private static readonly string[] _sortableFields = [nameof(ChannelOrder.ArrivalDate), nameof(ChannelOrder.ReceivedAt), nameof(ChannelOrder.TotalAmount)];

    private static readonly EChannelOrderStatus[] _chips =
    [
        EChannelOrderStatus.Applied, EChannelOrderStatus.NeedAction, EChannelOrderStatus.Failed,
        EChannelOrderStatus.Handled, EChannelOrderStatus.TestOnly, EChannelOrderStatus.Ignored,
    ];

    private readonly ILogger<ChannelOrderService> _logger;
    private readonly IChannelOrderRepository _orders;
    private readonly IChannelOrderEventRepository _events;
    private readonly IChannelConnectionRepository _connections;
    private readonly IChannelConnectionStateStore _states;
    private readonly IChannelRoomMapRepository _maps;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IReservationRepository _reservations;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IChannelPullRunner _runner;
    private readonly IChannelOrderApplier _applier;
    private readonly IChannelReservationGateway _gateway;
    private readonly IChannelStockQueue _stockQueue;

    public ChannelOrderService(ILogger<ChannelOrderService> logger, IChannelOrderRepository orders, IChannelOrderEventRepository events, IChannelConnectionRepository connections,
        IChannelConnectionStateStore states, IChannelRoomMapRepository maps, IRoomTypeRepository roomTypes, IReservationRepository reservations, IHotelRepository hotels, IHotelContext hotelContext,
        IUserRepository users, ICurrentUserService currentUser, IChannelPullRunner runner, IChannelOrderApplier applier, IChannelReservationGateway gateway,
        IChannelStockQueue stockQueue)
    {
        _logger = logger;
        _orders = orders;
        _events = events;
        _connections = connections;
        _states = states;
        _maps = maps;
        _roomTypes = roomTypes;
        _reservations = reservations;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _users = users;
        _currentUser = currentUser;
        _runner = runner;
        _applier = applier;
        _stockQueue = stockQueue;
        _gateway = gateway;
    }

    public async Task<APIResponse<List<ChannelOrderDTO>>> SearchPagedAsync(ChannelOrderSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var filter = new ChannelOrderSearchFilter
            {
                Code = Trim(command.Code), GuestName = Trim(command.GuestName), SourceName = Trim(command.Source), ReservationCode = Trim(command.ReservationCode),
                ArrivalFrom = command.ArrivalFrom, ArrivalTo = command.ArrivalTo, NotificationType = command.Type, Statuses = command.Status ?? [],
                SortBy = sortBy, Ascending = ListStandard.IsAscending(command.SortType),
            };
            var pageIndex = Math.Max(1, command.PageIndex);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize);
            var (rows, total) = await _orders.PageAsync(filter, pageIndex, pageSize, ct);
            var references = await ReferencesAsync(rows, ct);
            return APIResponse<List<ChannelOrderDTO>>.CreatePaged(rows.Select(x => Fill(new ChannelOrderDTO(), x, references)).ToList(), total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ChannelOrderDTO>>(ex); }
    }

    public async Task<APIResponse<List<StatusCountDTO<EChannelOrderStatus>>>> Count(ChannelOrderCountCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var counts = await _orders.CountByStatusAsync(new ChannelOrderSearchFilter
            {
                Code = Trim(command.Code), GuestName = Trim(command.GuestName), SourceName = Trim(command.Source), ReservationCode = Trim(command.ReservationCode),
                ArrivalFrom = command.ArrivalFrom, ArrivalTo = command.ArrivalTo, NotificationType = command.Type,
            }, ct);
            // «Tất cả» khớp danh sách mặc định: không đếm đơn đã có bản mới hơn (R-16-07-20).
            counts.Remove(EChannelOrderStatus.Superseded);
            return APIResponseWith<List<StatusCountDTO<EChannelOrderStatus>>>.StatusOk(StatusCountBuilder.Build(counts, _chips, includeUnlisted: false));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EChannelOrderStatus>>>(ex); }
    }

    public async Task<APIResponse<ChannelOrderStatusDTO>> GetStatus(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
            var row = await _connections.GetRowAsync(ct);
            var state = await _states.GetAsync(ct);
            return APIResponseWith<ChannelOrderStatusDTO>.StatusOk(new ChannelOrderStatusDTO
            {
                Enabled = hotel is { Status: true, ChannelSyncEnabled: true },
                Configured = row is { HasAuthKey: true } && !string.IsNullOrWhiteSpace(row.PropertyCode),
                Mode = row?.Mode ?? EChannelMode.Test,
                LastPullAt = state?.LastPullAt, LastPullOk = state?.LastPullOk, LastPullMessage = state?.LastPullMessage,
                Pulling = state?.PullLeaseUntil > AppClock.Now,
                Sources = await _orders.SourcesAsync(ct),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelOrderStatusDTO>(ex); }
    }

    public async Task<APIResponse<ChannelOrderDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            _orders.ResetTracking();
            var order = await _orders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (order is null)
                return Reject<ChannelOrderDetailDTO>(MsgNotFound);
            var content = ChannelOrderNormalizer.Read(order.Content);
            var dto = Fill(new ChannelOrderDetailDTO(), order, await ReferencesAsync([order], ct));
            dto.ReceivedVia = order.ReceivedVia;
            dto.AckState = order.AckState;
            dto.AckedAt = order.AckedAt;
            dto.AppliedAt = order.AppliedAt;
            dto.Phone = content.Phone;
            dto.Email = content.Email;
            dto.Country = content.Country;
            dto.Note = content.Note;
            dto.PersonalDataCleared = order.PersonalDataClearedAt is not null;
            dto.Deposit = content.Deposit;
            dto.TaxFee = content.TaxFee;
            dto.TaxFeeOnArrival = content.TaxFeeOnArrival;
            dto.Discount = content.Discount;
            dto.PayAtHotel = content.PayAtHotel;
            dto.PaymentFee = content.PaymentFee;
            dto.Extras = content.Extras.Select(x => new ChannelOrderExtraDTO { Name = x.Name, Quantity = x.Quantity, Amount = x.Amount }).ToList();

            var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).GroupBy(x => x.ChannelRoomCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First().RoomTypeId, StringComparer.OrdinalIgnoreCase);
            var types = (await _roomTypes.GetAllAsync(x => x.Id > 0, ct)).ToDictionary(x => x.Id, x => x.Name);
            dto.Rooms = content.Rooms.Select(x => new ChannelOrderRoomDTO
            {
                ChannelRoom = x.RoomName ?? x.RoomCode,
                RoomTypeName = maps.TryGetValue(x.RoomCode, out var typeId) ? types.GetValueOrDefault(typeId) : null,
                Quantity = x.Quantity, Adults = x.Adults, Children = x.Children, Babies = x.Babies, Amount = x.Amount,
            }).ToList();
            dto.Nights = content.Rooms.SelectMany(line => line.Nights.Select(n => new ChannelOrderNightDTO { Date = n.Date, ChannelRoom = line.RoomName ?? line.RoomCode, Price = n.Price }))
                .OrderBy(x => x.Date).ThenBy(x => x.ChannelRoom, StringComparer.Ordinal).ToList();

            var events = (await _events.GetAllAsync(x => x.ChannelOrderId == id, ct)).OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).ToList();
            var names = await UserNamesAsync(events.Select(x => x.CreatedUser), ct);
            dto.Events = events.Select(x => new ChannelOrderEventDTO
            {
                CreatedDate = x.CreatedDate, Action = x.Action, ActionName = ChannelOrderActionNames.Of(x.Action), Note = x.Note, UserName = names.GetValueOrDefault(x.CreatedUser),
            }).ToList();
            return APIResponseWith<ChannelOrderDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelOrderDetailDTO>(ex); }
    }

    public async Task<APIResponse<ChannelOrderPullDTO>> PullNow(CancellationToken ct = default)
    {
        try
        {
            var result = await _runner.RunAsync(EChannelReceivedVia.Manual, ct);
            var data = new ChannelOrderPullDTO { NewOrders = result.NewOrders, Busy = result.Outcome == ChannelPullOutcome.Busy };
            if (result.Outcome is ChannelPullOutcome.Done or ChannelPullOutcome.Busy)
                return APIResponseWith<ChannelOrderPullDTO>.StatusOk(data, result.Message ?? string.Format(CultureInfo.InvariantCulture, "Đã kéo xong, {0} đơn mới", result.NewOrders));
            return Reject<ChannelOrderPullDTO>(result.Message ?? ChannelPullRunner.MsgTransient);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelOrderPullDTO>(ex); }
    }

    private async Task<Dictionary<int, string>> ReferencesAsync(IReadOnlyCollection<ChannelOrder> rows, CancellationToken ct)
    {
        var ids = rows.Where(x => x.ReservationId is not null).Select(x => x.ReservationId!.Value).Distinct().ToList();
        return ids.Count == 0 ? [] : (await _reservations.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.BookingReference);
    }

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var wanted = userIds.Where(x => x > 0).Distinct().ToList();
        var names = new Dictionary<int, string> { [0] = "Hệ thống" };
        if (wanted.Count == 0)
            return names;
        foreach (var user in await _users.GetAllAsync(x => wanted.Contains(x.Id), ct))
            names[user.Id] = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Id.ToString(CultureInfo.InvariantCulture) : user.DisplayName;
        return names;
    }

    private static T Fill<T>(T dto, ChannelOrder order, IReadOnlyDictionary<int, string> references)
        where T : ChannelOrderDTO
    {
        dto.Id = order.Id;
        dto.Code = order.ChannelOrderCode;
        dto.OtaReference = order.OtaReference;
        dto.Source = order.SourceName;
        dto.GuestName = order.GuestName;
        dto.Status = order.Status;
        dto.Type = order.NotificationType;
        dto.ReasonCode = order.ReasonCode;
        dto.ReasonShort = ShortReason(order.ReasonCode, order.ReasonMessage);
        dto.ReasonMessage = order.ReasonMessage;
        dto.ArrivalDate = order.ArrivalDate;
        dto.DepartureDate = order.DepartureDate;
        dto.RoomCount = order.RoomCount;
        dto.RoomsText = order.RoomsText;
        dto.TotalAmount = order.TotalAmount;
        dto.CurrencyCode = order.CurrencyCode;
        dto.ReservationId = order.ReservationId;
        dto.ReservationCode = order.ReservationId is { } id ? references.GetValueOrDefault(id) : null;
        dto.ReceivedAt = order.ReceivedAt;
        dto.CanOverbook = CanOverbook(order);
        return dto;
    }

    private static bool CanOverbook(ChannelOrder order)
        => order.Status == EChannelOrderStatus.NeedAction && order.NotificationType != EChannelNotificationType.Cancelled && order.ReasonCode == ChannelOrderReasons.NoRooms && order.ReservationId is null;

    private static string? ShortReason(string? code, string? message)
    {
        if (code == ChannelOrderReasons.NoRooms && message is not null && NoRoomsNight().Match(message) is { Success: true } found)
            return $"Hết phòng đêm {found.Groups[1].Value}, thiếu {found.Groups[2].Value}";
        return ChannelOrderReasons.Short(code, message);
    }

    [GeneratedRegex(@"đêm (\d{2}/\d{2})/\d{4}, thiếu (\d+)")]
    private static partial Regex NoRoomsNight();

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static APIResponse<T> Reject<T>(string message, string? field = null) => APIResponseWith<T>.WithMessage(false, message, field);
}
