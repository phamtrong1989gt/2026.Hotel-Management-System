using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ CHUYỂN KHO (<c>StockTransfer</c>; MOD-12 · F-12-07, module #40) — K58 <c>TransferStock</c> (Quản lý kho) và các đường đọc của màn.
/// THEO KHÁCH SẠN (H1, A-83 / A-84): mọi đọc / ghi qua repository có phạm vi; <c>HotelId</c> suy từ vai trò. Chống gửi trùng bằng <c>RequestId</c> qua <see cref="CommandRequestGuard"/> (R-12-07-19);
/// khoá TX-28 qua <see cref="IStockTransferRowLock"/> (R-12-07-17); EV-13 qua <see cref="IEventPublisher"/> (R-12-07-22); ngày hệ thống ngoài khoá đọc qua VW-01 <see cref="ITimeSystemView"/>.
/// Chia partial: <c>.Read</c> (danh sách · chi tiết · ô chọn · tồn) · <c>.Write</c> (lệnh chuyển kho).
/// </summary>
public partial class StockTransferService : IStockTransferService
{
    private const int DefaultPageSize = 50;

    private const int MaxPageSize = 100;

    private const int MaxLookupItems = 20;

    private static readonly string[] _sortableFields = ["Id", "Date", "Quantity", "CreatedDate"];

    private readonly ILogger _logger;
    private readonly IStockTransferRepository _repository;
    private readonly IStockTransferRowLock _rowLock;
    private readonly IStockMovementRepository _movements;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly IUnitRepository _units;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ chuyển kho. Tham số: các phụ thuộc DI — repository phiếu / khoá hàng / sổ kho / sản phẩm / kho / đơn vị / khách sạn / chống trùng, ngữ cảnh khách sạn, ngày hệ thống, bộ phát sự kiện, nhật ký, phản hồi, người dùng, giao dịch.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository phiếu chuyển kho (có phạm vi khách sạn).</param>
    /// <param name="rowLock">Khoá hàng của TX-28.</param>
    /// <param name="movements">Repository sổ biến động kho.</param>
    /// <param name="products">Repository sản phẩm.</param>
    /// <param name="warehouses">Repository kho.</param>
    /// <param name="units">Repository đơn vị tính.</param>
    /// <param name="hotels">Repository khách sạn (đọc CF-31).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="timeSystem">VW-01 — ngày hệ thống.</param>
    /// <param name="commandRequests">Repository khoá chống gửi trùng.</param>
    /// <param name="events">Bộ phát sự kiện EV-13.</param>
    /// <param name="logService">Dịch vụ nhật ký lõi.</param>
    /// <param name="response">Dịch vụ phản hồi lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ người tạo.</param>
    public StockTransferService(
        ILogger<StockTransferService> logger,
        IStockTransferRepository repository,
        IStockTransferRowLock rowLock,
        IStockMovementRepository movements,
        IProductRepository products,
        IWarehouseRepository warehouses,
        IUnitRepository units,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICommandRequestRepository commandRequests,
        IEventPublisher events,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _rowLock = rowLock;
        _movements = movements;
        _products = products;
        _warehouses = warehouses;
        _units = units;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _events = events;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Tên đơn vị tính của một sản phẩm (VW-10); không còn ⇒ rỗng.</summary>
    private async Task<string> UnitNameAsync(int unitId, CancellationToken ct)
        => (await _units.FirstOrDefaultAsync(x => x.Id == unitId, cancellationToken: ct))?.Name ?? string.Empty;

    /// <summary>Tồn của MỘT (kho, sản phẩm) tại ngày hệ thống (LF-M12-02); chưa có dòng nào ⇒ 0.</summary>
    private async Task<decimal> StockAsync(int productId, int warehouseId, DateTime businessDate, CancellationToken ct)
        => (await _movements.GetStockByWarehouseAsync(productId, [warehouseId], businessDate, ct)).GetValueOrDefault(warehouseId);
}
