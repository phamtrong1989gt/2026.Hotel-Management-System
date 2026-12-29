using App.Modules.PMS.Application.Command;
using PTCore.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IReservationDetailService"/> (B3 · B4 · B5 của hộp chi tiết đơn, 2026-12-03). CHỈ ĐỌC; số truy vấn KHÔNG tăng theo số phòng-đơn (đọc theo lô / theo đơn).
/// Phần Lịch sử ở <c>ReservationDetailService.History.cs</c>.
/// </summary>
public partial class ReservationDetailService : IReservationDetailService
{

    private readonly ILogger _logger;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IReservationRoomCustomerRepository _guests;
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository? _roomTypeNames;
    private readonly IRoomMoveHistoryRepository _moves;
    private readonly IBatchOperationRepository _batches;
    private readonly IBatchOperationItemRepository _batchItems;
    private readonly IReservationBatchItemCounts _batchCounts;
    private readonly IReservationLogRepository _logs;
    private readonly IFolioBalanceView _folioBalance;
    private readonly IFolioTransactionView _folioTransactions;
    private readonly ITimeSystemView _timeSystem;
    private readonly IUserMappingService _userMapping;
    private readonly IStayDeclarationDueView _declarations;

    /// <summary>Hàm làm gì: dựng dịch vụ đọc của hộp chi tiết đơn. Tham số: các repository (có phạm vi khách sạn khi bảng có HotelId), VW-06 / VW-05 của Folio, VW-01, ánh xạ người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Ghi log kỹ thuật.</param>
    /// <param name="reservations">Đơn.</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="prices">Giá chốt từng đêm.</param>
    /// <param name="guests">Khách của phòng-đơn (đếm khách đang ở cho «Việc hôm nay»).</param>
    /// <param name="rooms">Phòng.</param>
    /// <param name="moves">Lịch sử đổi phòng.</param>
    /// <param name="batches">Lô thao tác.</param>
    /// <param name="batchItems">Dòng của lô.</param>
    /// <param name="batchCounts">Đếm dòng theo lô (GROUP BY ở SQL).</param>
    /// <param name="logs">Nhật ký adm.Log của đơn.</param>
    /// <param name="folioBalance">VW-06.</param>
    /// <param name="folioTransactions">VW-05.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="userMapping">Ánh xạ Id người dùng → tên.</param>
    /// <param name="declarations">Khai báo lưu trú còn phải làm (cho «Việc hôm nay»).</param>
    public ReservationDetailService(ILogger<ReservationDetailService> logger, IReservationRepository reservations, IReservationRoomRepository reservationRooms, IReservationRoomPriceRepository prices,
        IReservationRoomCustomerRepository guests, IRoomRepository rooms, IRoomMoveHistoryRepository moves, IBatchOperationRepository batches, IBatchOperationItemRepository batchItems, IReservationBatchItemCounts batchCounts,
        IReservationLogRepository logs, IFolioBalanceView folioBalance, IFolioTransactionView folioTransactions, ITimeSystemView timeSystem, IUserMappingService userMapping,
        IStayDeclarationDueView declarations, IRoomTypeRepository? roomTypeNames = null)
    {
        _roomTypeNames = roomTypeNames;
        _logger = logger;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _prices = prices;
        _guests = guests;
        _rooms = rooms;
        _moves = moves;
        _batches = batches;
        _batchItems = batchItems;
        _batchCounts = batchCounts;
        _logs = logs;
        _folioBalance = folioBalance;
        _folioTransactions = folioTransactions;
        _timeSystem = timeSystem;
        _userMapping = userMapping;
        _declarations = declarations;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] UI-06-01-13 (quyền Detail), R-08-01-7 (số dư không phải tổng − đã thu), R-08-01-13 (đã thu ròng / tiền phòng đã ghi = công thức Folio). [Side-effect] Chỉ đọc: đơn + phòng-đơn + giá (chiếu cột) + VW-06 hai lần đọc + VW-05 một lần.</remarks>
    public async Task<APIResponse<ReservationMoneySummaryDTO>> GetMoneySummary(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationMoneySummaryDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
            var planned = rooms.Where(x => x.RentalType == ERentalType.Day && x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout)
                .Select(x => x.Id).ToList();
            var open = rooms.Where(x => x.RentalType == ERentalType.Day && ReservationPriceGridRules.IsOpen(x.Status)).Select(x => x.Id).ToHashSet();
            var nights = planned.Count == 0 ? [] : await _prices.SearchAsync(x => planned.Contains(x.ReservationRoomId) && x.IsEffective, null,
                x => new { x.ReservationRoomId, x.Date, x.Price }, ct);
            var charged = open.Count == 0 ? new Dictionary<int, IReadOnlySet<DateTime>>() : await _folioBalance.GetChargedNightsAsync(reservation.Id, [.. open], ct);
            var notPosted = nights.Where(x => open.Contains(x.ReservationRoomId) && charged.GetValueOrDefault(x.ReservationRoomId)?.Contains(x.Date.Date) != true).Sum(x => x.Price);
            var balance = (await _folioBalance.GetOrderBalanceAsync(reservation.Id, null, ct))?.Balance ?? 0m;
            var totals = await _folioTransactions.GetMoneyTotalsAsync(reservation.Id, ct);
            decimal Kind(byte kind) => totals.ByKind.FirstOrDefault(x => x.Kind == kind)?.Amount ?? 0m;
            return APIResponseWith<ReservationMoneySummaryDTO>.StatusOk(new ReservationMoneySummaryDTO
            {
                ReservationId = reservation.Id, RoomPlanned = nights.Sum(x => x.Price), RoomPosted = totals.RoomPosted, RoomNotPosted = notPosted,
                HasHourlyRooms = rooms.Any(x => x.RentalType == ERentalType.Hour && x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout),
                PaidNet = totals.PaidNet, PaymentTotal = Kind(0), DepositTotal = Kind(1), RefundTotal = Kind(2), PartnerDebtTotal = Kind(3),
                Balance = balance, ExpectedToCollect = balance + notPosted, SystemDate = (await _timeSystem.GetAsync(ct))?.Date,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationMoneySummaryDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-01-27 / R-08-01-3 (CHỈ XEM), mọi Folio kể cả sổ quỹ chung. [Side-effect] Chỉ đọc: sổ giao dịch một lần (VW-05) + phòng-đơn / phòng cho mã phòng.</remarks>
    public async Task<APIResponse<ReservationTransactionListDTO>> GetTransactions(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationTransactionListDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var rows = await _folioTransactions.ListLedgerAsync(reservation.Id, ct);
            var rooms = (await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct)).OrderBy(x => x.Id).ToList();
            var codes = await RoomCodesAsync(rooms, ct);
            var folios = new List<ReservationFolioDTO> { new() { Key = 0 } };
            folios.AddRange(rooms.Select(x => new ReservationFolioDTO { Key = x.Id, RoomCode = x.RoomId is { } id && codes.TryGetValue(id, out var code) ? code : null, Status = (byte)x.Status }));
            var items = rows.Take(IFolioTransactionView.MaxLedger).Select(x => new ReservationTransactionDTO
            {
                Id = x.Id, FolioKey = x.FolioReservationRoomId ?? 0, UseReservationRoomId = x.UseReservationRoomId, Page = x.Page, Nature = x.Nature, PaymentKind = x.PaymentKind,
                ServiceName = x.ServiceName, PaymentRef = x.PaymentRef, Quantity = x.Quantity, Price = x.Price, Discount = x.Discount, TaxFee = x.TaxFee, TaxRate = x.TaxRate, ServiceRate = x.ServiceRate, Total = x.Total,
                IsCancelled = x.Page == FolioRules.CancelledPage, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, Note = x.Note,
            }).ToList();
            await _userMapping.MapUserObjectsAsync<ReservationTransactionDTO, MinApplicationUserDTO>(items);
            return APIResponseWith<ReservationTransactionListDTO>.StatusOk(new ReservationTransactionListDTO
            {
                ReservationId = reservation.Id, Folios = folios, Items = items, Truncated = rows.Count > IFolioTransactionView.MaxLedger,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationTransactionListDTO>(ex); }
    }

    /// <summary>Mã phòng của các phòng-đơn đã xếp (một lần đọc).</summary>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<ReservationRoom> rooms, CancellationToken ct)
    {
        var physicalIds = rooms.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        return physicalIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => physicalIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }
}
