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
/// Dịch vụ PHIẾU NHẬP KHO (<c>StockReceipt</c>; MOD-12 · F-12-03, A-197) — K57 <c>ReceiveStock</c>, K81 <c>CancelStockReceipt</c> và các đường đọc của màn. THEO KHÁCH SẠN (H1, A-83 / A-84): mọi đọc / ghi qua repository có phạm vi; <c>HotelId</c> suy từ vai trò.
/// Chống gửi trùng bằng <c>RequestId</c> qua <see cref="CommandRequestGuard"/> (R-12-03-15); khoá TX-13 qua <see cref="IStockTransferRowLock"/> — MỘT chỗ SQL khoá của MOD-12 (R-12-03-13); EV-13 qua <see cref="IEventPublisher"/> (R-12-03-17);
/// ngày hệ thống ngoài khoá đọc qua VW-01 <see cref="ITimeSystemView"/>. Chia partial: <c>.Read</c> (danh sách · đếm · ô lọc · ngữ cảnh · chi tiết) · <c>.Write</c> (lập phiếu · huỷ phiếu).
/// </summary>
public partial class StockReceiptService : IStockReceiptService
{
    private static readonly string[] _sortableFields = ["Id", "Date", "CreatedDate"];

    private readonly ILogger _logger;
    private readonly IStockReceiptRepository _repository;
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
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ phiếu nhập kho. Tham số: các phụ thuộc DI — repository phiếu / khoá hàng / sổ kho / sản phẩm / kho / đơn vị / khách sạn / chống trùng, ngữ cảnh khách sạn, ngày hệ thống, bộ phát sự kiện, nhật ký, người dùng, giao dịch, ánh xạ người.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository phiếu nhập kho (có phạm vi khách sạn).</param>
    /// <param name="rowLock">Khoá hàng của TX-13 (dùng lại khoá của chuyển kho).</param>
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
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ người lập / người huỷ.</param>
    public StockReceiptService(
        ILogger<StockReceiptService> logger,
        IStockReceiptRepository repository,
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
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Kho chính của khách sạn (so mã, không phân biệt hoa thường).</summary>
    private static bool IsMainWarehouse(Warehouse warehouse) => string.Equals(warehouse.Code, Warehouse.MainWarehouseCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Tên đơn vị tính theo Id cho một tập sản phẩm (MỘT truy vấn).</summary>
    private async Task<Dictionary<int, string>> UnitNamesAsync(IEnumerable<Product> products, CancellationToken ct)
    {
        var unitIds = products.Select(x => x.UnitId).Distinct().ToList();
        return unitIds.Count == 0 ? [] : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
    }

    /// <summary>Phần nghiệp vụ của phiếu (chưa kèm tên kho / sản phẩm / người) — dùng làm DTO trả về và bản lưu theo <c>RequestId</c>.</summary>
    private static StockReceiptDTO ToDto(StockReceipt receipt) => new()
    {
        Id = receipt.Id, Date = receipt.Date, WarehouseId = receipt.WarehouseId, SupplierName = receipt.SupplierName, Note = receipt.Note, Status = receipt.Status,
        CreatedDate = receipt.CreatedDate, CreatedUser = receipt.CreatedUser,
        CancelledDate = receipt.CancelledDate, CancelledUser = receipt.CancelledUser, CancelReason = receipt.CancelReason,
    };

    /// <summary>
    /// Hàm làm gì: gắn tên + cờ Sử dụng của kho, SỐ DÒNG, tên hai sản phẩm đầu (theo thứ tự dòng sổ) và người lập / người huỷ cho các phiếu — bằng truy vấn GỘP (một truy vấn dòng sổ, một sản phẩm, một kho, một người dùng; không N+1).
    /// Tham số: các DTO; token huỷ. Trả về: không. Tác dụng phụ: sửa DTO tại chỗ; chỉ đọc CSDL.
    /// </summary>
    private async Task HydrateAsync<TDto>(List<TDto>? rows, CancellationToken ct) where TDto : StockReceiptDTO
    {
        if (rows is not { Count: > 0 })
            return;

        var receiptIds = rows.Select(x => x.Id).Distinct().ToList();
        var lines = await _movements.SearchAsync(
            predicate: x => x.StockReceiptId != null && receiptIds.Contains(x.StockReceiptId.Value) && x.Type == EStockMovementType.Import,
            orderBy: q => q.OrderBy(x => x.Id),
            select: x => new StockMovement { Id = x.Id, StockReceiptId = x.StockReceiptId, ProductId = x.ProductId },
            cancellationToken: ct);
        var productsOf = lines.GroupBy(x => x.StockReceiptId!.Value).ToDictionary(g => g.Key, g => g.Select(x => x.ProductId).ToList());

        var nameIds = productsOf.Values.SelectMany(x => x.Take(StockReceiptRules.ListProductNames)).Distinct().ToList();
        var names = nameIds.Count == 0 ? [] : (await _products.GetAllAsync(x => nameIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var warehouseIds = rows.Select(x => x.WarehouseId).Distinct().ToList();
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);

        foreach (var row in rows)
        {
            if (warehouses.TryGetValue(row.WarehouseId, out var warehouse))
            {
                row.WarehouseName = warehouse.Name;
                row.WarehouseActive = warehouse.IsActive;
            }

            var productIds = productsOf.GetValueOrDefault(row.Id) ?? [];
            row.LineCount = productIds.Count;
            row.ProductNames = productIds.Take(StockReceiptRules.ListProductNames).Select(x => names.GetValueOrDefault(x, string.Empty)).ToList();
        }

        await MapUsersAsync(rows.Cast<StockReceiptDTO>().ToList());
    }

    /// <summary>
    /// Hàm làm gì: gắn người lập (<c>CreatedUserObject</c>) và người huỷ (<c>CancelledUserObject</c>) bằng MỘT lần đọc người dùng. Bộ ánh xạ của lõi chỉ biết cặp <c>CreatedUser</c> / <c>CreatedUserObject</c>, nên người huỷ đi qua DTO phụ mang Id ở <c>CreatedUser</c>.
    /// Tham số: các DTO. Trả về: không. Tác dụng phụ: sửa DTO tại chỗ; đọc tên người dùng.
    /// </summary>
    private async Task MapUsersAsync(List<StockReceiptDTO> rows)
    {
        var holders = rows.Where(x => x.CancelledUser != null).Select(x => (Row: x, Holder: new StockReceiptDTO { CreatedUser = x.CancelledUser!.Value })).ToList();
        var all = rows.Concat(holders.Select(x => x.Holder)).ToList();
        await _userMapping.MapUserObjectsAsync<StockReceiptDTO, MinApplicationUserDTO>(all);
        foreach (var (row, holder) in holders)
            row.CancelledUserObject = holder.CreatedUserObject;
    }
}
