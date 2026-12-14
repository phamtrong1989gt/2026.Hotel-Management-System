using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KHO (module #38): <c>.Inventory</c> (F-12-01) · <c>.Ledger</c> (F-12-02 + ô chọn + ngữ cảnh) · <c>.Receive</c> (F-12-03, K57) · <c>.Reconciliation</c> (F-12-05 M5 / M6) · <c>.Integrity</c> (F-12-05 M7).
/// THEO KHÁCH SẠN (H1, A-83 / A-84): mọi đọc / ghi qua repository có phạm vi; <c>HotelId</c> suy từ vai trò. KHÔNG tiêm <c>IPmsDbContext</c>; KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (sổ chỉ ghi thêm).
/// </summary>
public partial class StockService : IStockService
{
    private readonly ILogger _logger;
    private readonly IStockMovementRepository _movements;
    private readonly IStockTransferRowLock _rowLock;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly IUnitRepository _units;
    private readonly IHotelRepository _hotels;
    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _items;
    private readonly IServiceRepository _services;
    private readonly INightAuditLogRepository _nightAuditLogs;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly StockIntegrityCollector _integrity;
    private readonly IStockCountLineRepository _countLines;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ kho. Tham số: các phụ thuộc DI (repository có phạm vi, khoá hàng MOD-12, VW-01, bộ phát sự kiện, nhật ký, người dùng, giao dịch, bộ thu vướng).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="movements">Sổ biến động kho.</param>
    /// <param name="rowLock">Khoá hàng TX-13 (dùng lại khoá của MOD-12 #40).</param>
    /// <param name="products">Sản phẩm.</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="units">Đơn vị tính.</param>
    /// <param name="hotels">Khách sạn (CF-31).</param>
    /// <param name="transactions">Giao dịch (MOD-08, chỉ đọc).</param>
    /// <param name="items">Dòng chi tiết giao dịch (MOD-08, chỉ đọc).</param>
    /// <param name="services">Dịch vụ (tên, chỉ đọc).</param>
    /// <param name="nightAuditLogs">Nhật ký đóng ngày (dòng Close, chỉ đọc).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="events">Bộ phát EV-13.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    /// <param name="integrity">Bộ thu vướng (dùng chung với kiểm GATE-05).</param>
    /// <param name="countLines">Dòng phiếu kiểm kê (MOD-12 #39, CHỈ ĐỌC — số phiếu ở cột Chứng từ).</param>
    public StockService(
        ILogger<StockService> logger,
        IStockMovementRepository movements,
        IStockTransferRowLock rowLock,
        IProductRepository products,
        IWarehouseRepository warehouses,
        IUnitRepository units,
        IHotelRepository hotels,
        ITransactionRepository transactions,
        ITransactionItemRepository items,
        IServiceRepository services,
        INightAuditLogRepository nightAuditLogs,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICommandRequestRepository commandRequests,
        IEventPublisher events,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        StockIntegrityCollector integrity,
        IStockCountLineRepository countLines)
    {
        _logger = logger;
        _movements = movements;
        _rowLock = rowLock;
        _products = products;
        _warehouses = warehouses;
        _units = units;
        _hotels = hotels;
        _transactions = transactions;
        _items = items;
        _services = services;
        _nightAuditLogs = nightAuditLogs;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _events = events;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _integrity = integrity;
        _countLines = countLines;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Ngày hệ thống (VW-01); null khi khách sạn chưa có dòng <c>TimeSystem</c>.</summary>
    private async Task<DateTime?> SystemDateAsync(CancellationToken ct) => (await _timeSystem.GetAsync(ct))?.Date;

    /// <summary>Tên đơn vị tính (VW-10); không còn ⇒ rỗng.</summary>
    private async Task<string> UnitNameAsync(int unitId, CancellationToken ct)
        => (await _units.FirstOrDefaultAsync(x => x.Id == unitId, cancellationToken: ct))?.Name ?? string.Empty;

    /// <summary>Tên đơn vị theo Id cho một tập sản phẩm (một truy vấn).</summary>
    private async Task<Dictionary<int, string>> UnitNamesAsync(IEnumerable<Product> products, CancellationToken ct)
    {
        var unitIds = products.Select(x => x.UnitId).Distinct().ToList();
        return unitIds.Count == 0 ? [] : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
    }

    /// <summary>
    /// Hàm làm gì: kiểm danh sách kho của bộ lọc (R-12-01-2, R-12-01-10, R-12-02-3): Id &gt; 0, ≤ 100 kho, MỌI kho thuộc khách sạn đang làm việc (truy vấn theo điều kiện có phạm vi — kho khách sạn khác không thấy).
    /// Trả về: true khi hợp lệ (rỗng / null = mọi kho). Tác dụng phụ: một lần đọc khi có kho.
    /// </summary>
    private async Task<bool> WarehousesValidAsync(List<int>? warehouseIds, CancellationToken ct)
    {
        if (warehouseIds is not { Count: > 0 })
            return true;
        if (warehouseIds.Any(x => x <= 0) || warehouseIds.Distinct().Count() > StockRules.MaxWarehouseFilter)
            return false;
        var ids = warehouseIds.Distinct().ToList();
        return await _warehouses.CountAsync(x => ids.Contains(x.Id), ct) == ids.Count;
    }

    /// <summary>Sản phẩm của bộ lọc phải thuộc khách sạn đang làm việc (R-12-02-3); null = không lọc.</summary>
    private async Task<bool> ProductValidAsync(int? productId, CancellationToken ct)
        => productId is not { } id || (id > 0 && await _products.AnyAsync(x => x.Id == id, ct));

    /// <summary>Gắn mã / tên sản phẩm, tên + cờ kho, người ghi, Nghiệp vụ và chứng từ (giao dịch nguồn, phiếu kiểm kê) cho các dòng sổ (một truy vấn mỗi bảng).</summary>
    private async Task HydrateMovementsAsync<TDto>(List<TDto>? rows, CancellationToken ct) where TDto : StockMovementDTO
    {
        if (rows is not { Count: > 0 })
            return;
        var productIds = rows.Select(x => x.ProductId).Distinct().ToList();
        var warehouseIds = rows.Select(x => x.WarehouseId).Distinct().ToList();
        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        foreach (var row in rows)
        {
            if (products.TryGetValue(row.ProductId, out var product))
            {
                row.ProductCode = product.Code;
                row.ProductName = product.Name;
            }

            if (warehouses.TryGetValue(row.WarehouseId, out var warehouse))
            {
                row.WarehouseName = warehouse.Name;
                row.WarehouseActive = warehouse.IsActive;
            }
        }

        await HydrateOriginAsync(rows, ct);
        await _userMapping.MapUserObjectsAsync<TDto, MinApplicationUserDTO>(rows);
    }

    /// <summary>
    /// Hàm làm gì: gắn giao dịch nguồn (dòng tự sinh), số phiếu kiểm kê (dòng Điều chỉnh) và Nghiệp vụ (R-12-02-25, 26). Chỉ đọc; không dòng tự sinh / Điều chỉnh thì không truy vấn bảng tương ứng;
    /// dòng khách sạn khác không thấy (repository có phạm vi) ⇒ trống.
    /// </summary>
    private async Task HydrateOriginAsync<TDto>(List<TDto> rows, CancellationToken ct) where TDto : StockMovementDTO
    {
        var itemIds = rows.Where(x => x.ReferenceTransactionItemId != null).Select(x => x.ReferenceTransactionItemId!.Value).Distinct().ToList();
        var items = itemIds.Count == 0 ? [] : (await _items.GetAllAsync(x => itemIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var countedIds = rows.Where(x => x.Type == EStockMovementType.Adjustment).Select(x => x.Id).ToList();
        var slips = countedIds.Count == 0 ? [] : (await _countLines.GetAllAsync(x => x.StockMovementId != null && countedIds.Contains(x.StockMovementId.Value), ct))
            .GroupBy(x => x.StockMovementId!.Value).ToDictionary(x => x.Key, x => x.First().StockCountId);
        foreach (var row in rows)
        {
            decimal? itemQuantity = null;
            if (row.ReferenceTransactionItemId is { } itemId && items.TryGetValue(itemId, out var item))
            {
                row.TransactionId = item.TransactionId;
                itemQuantity = item.Quantity;
            }

            row.Operation = StockRules.Operation(row.Type, row.IsAuto, row.TransferId, itemQuantity);
            if (slips.TryGetValue(row.Id, out var slip))
                row.StockCountId = slip;
        }
    }

    /// <summary>Dòng sổ → DTO (Thay đổi tồn, Nguồn tính ra — R-12-02-6, 7).</summary>
    private static TDto ToMovementDto<TDto>(StockMovement x) where TDto : StockMovementDTO, new() => new()
    {
        Id = x.Id, Date = x.Date, ProductId = x.ProductId, WarehouseId = x.WarehouseId, Type = x.Type, Quantity = x.Quantity,
        StockChange = StockTransferRules.StockChange(x.Type, x.Quantity), IsAuto = x.ReferenceTransactionItemId != null,
        ReferenceTransactionItemId = x.ReferenceTransactionItemId, TransferId = x.TransferId, Note = x.Note, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
    };

    /// <summary>Trang hợp lệ (1-based) và cỡ trang đã kẹp (DC-14).</summary>
    private static (int Page, int Size) Paging(int pageIndex, int pageSize)
        => (Math.Max(1, pageIndex), PTCore.Common.ListStandard.ClampPageSize(pageSize, StockRules.DefaultPageSize, StockRules.MaxPageSize));
}
