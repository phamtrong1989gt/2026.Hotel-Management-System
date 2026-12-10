using System.Data;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ ĐƠN ĐẶT PHÒNG (MOD-06 đợt 1) — THEO KHÁCH SẠN (H1, A-83 / A-84): mọi đọc / ghi qua repository có phạm vi; <c>HotelId</c> suy từ vai trò, KHÔNG từ client. Chống gửi trùng bằng <c>RequestId</c> qua <see cref="CommandRequestGuard"/>;
/// khoá hàng qua <see cref="IReservationRowLock"/>; sự kiện qua <see cref="IEventPublisher"/> (trong giao dịch, trước commit); ngày hệ thống ngoài khoá qua VW-01 <see cref="ITimeSystemView"/>.
/// Chia partial: <c>.Read</c> · <c>.Lookup</c> · <c>.Create</c> · <c>.Assign</c> · <c>.CheckIn</c> · <c>.Guests</c> · <c>.Helpers</c>; ĐỢT 2 (A-113): <c>.Edit</c> · <c>.Rooms</c> · <c>.Sensitive</c> · <c>.Move</c> · <c>.CheckOut</c> · <c>.Cancel</c> · <c>.EditHelpers</c>.
/// Đợt 2 KHÔNG đọc / ghi <c>Transaction</c>: số dư và đêm đã có tiền phòng qua <see cref="IFolioBalanceView"/>, cổng GATE-03 / GATE-04 qua <see cref="IFolioCheckoutGate"/>, phí huỷ qua <see cref="IFolioCancelFeePoster"/>, đặt cọc lúc tạo đơn qua <see cref="IFolioDepositPoster"/> (dev chốt 2026-12-03 — Folio ghi, TRONG TX-01).
/// </summary>
public partial class ReservationService : IReservationService
{
    private const int MaxLookupItems = 20;
    private static readonly string[] _sortableFields = ["Id", "CreatedDate", "UpdatedDate", "BookingReference", "Arrival"];   // Arrival = cột TÍNH (ReservationRepository.OrderByArrival)

    private readonly ILogger _logger;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IReservationRoomCustomerRepository _guests;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IFloorRepository _floors;
    private readonly IZoneRepository _zones;
    private readonly IRoomConnectionRepository _connections;
    private readonly IPaymentRepository _payments;
    private readonly IBookingStatusRepository _bookingStatuses;
    private readonly IGuestClassRepository _guestClasses;
    private readonly IHotelRepository _hotels;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IReservationRowLock _rowLock;
    private readonly IBookingReferenceSequence _sequence;
    private readonly IReservationAvailability _availability;
    private readonly IDayPriceLookup _dayPrices;
    private readonly IHourPriceLookup _hourPrices;
    private readonly ICustomerDirectory _customers;
    private readonly ICustomerCommands _customerCommands;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IExportService _export;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;
    private readonly IRoomMoveHistoryRepository _moves;
    private readonly IFolioBalanceView _folioBalance;
    private readonly IFolioCheckoutGate _folioGate;
    private readonly IFolioCancelFeePoster _cancelFee;
    private readonly IReservationInvoiceGate _invoiceGate;   // GATE-12 (4) — MOD-09 cài đặt (A-146)
    private readonly IFolioDepositPoster? _deposit;   // cọc lúc tạo đơn (R-06-02-36…39) — Folio cài đặt; null ⇒ có nhập cọc thì BINDING_MISSING

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ đơn đặt phòng. Tham số: các phụ thuộc DI — repository có phạm vi, khoá hàng, bộ cấp số, VW-02 / VW-08 / VW-09, CMD-04 / CMD-09, sự kiện, nhật ký, giao dịch; đợt 2: lịch sử đổi phòng, VW-06 / VW-22, GATE-03 / GATE-04, phí huỷ của Folio; cọc lúc tạo đơn qua <see cref="IFolioDepositPoster"/> (tuỳ chọn — rig cũ không truyền).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    public ReservationService(
        ILogger<ReservationService> logger,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IReservationRoomPriceRepository prices,
        IReservationRoomCustomerRepository guests,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IRoomRepository rooms,
        IRoomTypeRepository roomTypes,
        IFloorRepository floors,
        IZoneRepository zones,
        IRoomConnectionRepository connections,
        IPaymentRepository payments,
        IBookingStatusRepository bookingStatuses,
        IGuestClassRepository guestClasses,
        IHotelRepository hotels,
        IHotelServiceBindingRepository bindings,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICommandRequestRepository commandRequests,
        IReservationRowLock rowLock,
        IBookingReferenceSequence sequence,
        IReservationAvailability availability,
        IDayPriceLookup dayPrices,
        IHourPriceLookup hourPrices,
        ICustomerDirectory customers,
        ICustomerCommands customerCommands,
        IEventPublisher events,
        ILogService logService,
        IExportService export,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        IRoomMoveHistoryRepository moves,
        IFolioBalanceView folioBalance,
        IFolioCheckoutGate folioGate,
        IFolioCancelFeePoster cancelFee,
        IReservationInvoiceGate invoiceGate,
        IFolioDepositPoster? depositPoster = null)
    {
        _logger = logger;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _prices = prices;
        _guests = guests;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _rooms = rooms;
        _roomTypes = roomTypes;
        _floors = floors;
        _zones = zones;
        _connections = connections;
        _payments = payments;
        _bookingStatuses = bookingStatuses;
        _guestClasses = guestClasses;
        _hotels = hotels;
        _bindings = bindings;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _rowLock = rowLock;
        _sequence = sequence;
        _availability = availability;
        _dayPrices = dayPrices;
        _hourPrices = hourPrices;
        _customers = customers;
        _customerCommands = customerCommands;
        _events = events;
        _logService = logService;
        _export = export;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _moves = moves;
        _folioBalance = folioBalance;
        _folioGate = folioGate;
        _cancelFee = cancelFee;
        _invoiceGate = invoiceGate;
        _deposit = depositPoster;
    }
}
