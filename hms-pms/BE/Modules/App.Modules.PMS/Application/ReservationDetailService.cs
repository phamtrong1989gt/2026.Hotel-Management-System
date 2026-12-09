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
    private const int PaymentPageSizeDefault = 200;

    private readonly ILogger _logger;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IRoomRepository _rooms;
    private readonly IRoomMoveHistoryRepository _moves;
    private readonly IBatchOperationRepository _batches;
    private readonly IBatchOperationItemRepository _batchItems;
    private readonly IReservationBatchItemCounts _batchCounts;
    private readonly IReservationLogRepository _logs;
    private readonly IFolioBalanceView _folioBalance;
    private readonly IFolioTransactionView _folioTransactions;
    private readonly ITimeSystemView _timeSystem;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng dịch vụ đọc của hộp chi tiết đơn. Tham số: các repository (có phạm vi khách sạn khi bảng có HotelId), VW-06 / VW-05 của Folio, VW-01, ánh xạ người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Ghi log kỹ thuật.</param>
    /// <param name="reservations">Đơn.</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="prices">Giá chốt từng đêm.</param>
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
    public ReservationDetailService(ILogger<ReservationDetailService> logger, IReservationRepository reservations, IReservationRoomRepository reservationRooms, IReservationRoomPriceRepository prices,
        IRoomRepository rooms, IRoomMoveHistoryRepository moves, IBatchOperationRepository batches, IBatchOperationItemRepository batchItems, IReservationBatchItemCounts batchCounts,
        IReservationLogRepository logs, IFolioBalanceView folioBalance, IFolioTransactionView folioTransactions, ITimeSystemView timeSystem, IUserMappingService userMapping)
    {
        _logger = logger;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _prices = prices;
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
    /// <remarks>[Rule] R-06-01-27 / R-08-01-3 (CHỈ XEM), DT-5 (mọi Folio kể cả sổ quỹ chung, tổng theo loại), R-08-03-5 (số tiền dương theo loại). [Side-effect] Chỉ đọc: VW-05 một lần + phòng-đơn / phòng cho nhãn Folio.</remarks>
    public async Task<APIResponse<ReservationPaymentListDTO>> SearchPayments(ReservationPaymentSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.PageSize is not (0 or 20 or 50 or 100 or PaymentPageSizeDefault))
                return APIResponseWith<ReservationPaymentListDTO>.WithMessage(false, "Số dòng mỗi trang chỉ nhận 20, 50, 100 hoặc 200", nameof(command.PageSize));
            if (command.Kind is > 3)
                return APIResponseWith<ReservationPaymentListDTO>.WithMessage(false, "Loại giao dịch chỉ nhận 0, 1, 2, 3", nameof(command.Kind));
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == command.ReservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationPaymentListDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var size = command.PageSize == 0 ? PaymentPageSizeDefault : command.PageSize;
            var index = Math.Max(command.PageIndex, 1);
            var page = await _folioTransactions.ListPaymentsAsync(new FolioPaymentQuery(reservation.Id, command.Kind, command.IncludeCancelled ?? true, index, size), ct);
            var labels = await FolioLabelsAsync(page.Items.Select(x => x.FolioReservationRoomId), ct);
            var items = page.Items.Select(x => new ReservationPaymentDTO
            {
                Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, Kind = x.Kind, ServiceName = x.ServiceName, FolioReservationRoomId = x.FolioReservationRoomId,
                FolioLabel = x.FolioReservationRoomId is { } folio ? labels.GetValueOrDefault(folio, $"Phòng-đơn {folio}") : "Sổ quỹ chung", Page = x.Page, PaymentRef = x.PaymentRef,
                Amount = x.Amount, Total = x.Total, IsCancelled = x.IsCancelled, CreatedUser = x.CreatedUser, Note = x.Note,
            }).ToList();
            await _userMapping.MapUserObjectsAsync<ReservationPaymentDTO, MinApplicationUserDTO>(items);
            return APIResponseWith<ReservationPaymentListDTO>.StatusOk(new ReservationPaymentListDTO
            {
                ReservationId = reservation.Id, Items = items, Total = page.Total, PageIndex = index, PageSize = size, PaidNet = page.PaidNet,
                TotalsByKind = page.ByKind.Select(x => new ReservationPaymentKindTotalDTO { Kind = x.Kind, Amount = x.Amount, Count = x.Count }).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationPaymentListDTO>(ex); }
    }

    /// <summary>Nhãn Folio của phòng-đơn: «Phòng {mã}» khi đã xếp phòng, ngược lại «Phòng-đơn {id}» (như <c>BillRowsAsync</c> của Reservation) — hai lần đọc theo lô.</summary>
    private async Task<Dictionary<int, string>> FolioLabelsAsync(IEnumerable<int?> folioRoomIds, CancellationToken ct)
    {
        var ids = folioRoomIds.Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var rooms = await _reservationRooms.GetAllAsync(x => ids.Contains(x.Id), ct);
        var codes = await RoomCodesAsync(rooms, ct);
        return rooms.ToDictionary(x => x.Id, x => x.RoomId is { } physical && codes.TryGetValue(physical, out var code) ? $"Phòng {code}" : $"Phòng-đơn {x.Id}");
    }

    /// <summary>Mã phòng của các phòng-đơn đã xếp (một lần đọc).</summary>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<ReservationRoom> rooms, CancellationToken ct)
    {
        var physicalIds = rooms.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        return physicalIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => physicalIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }
}
