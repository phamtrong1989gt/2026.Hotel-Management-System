using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KIỂM KÊ (module #39): <c>.Read</c> (M1 · M3 · M4 · M5, ngữ cảnh, ô chọn) · <c>.Draft</c> (K60 Lập phiếu, thao tác con, K62 Xoá) · <c>.Post</c> (K61 Ghi phiếu, Xác nhận tồn mới, K63 Duyệt, K64 Từ chối)
/// · <c>.Setting</c> (CF-21). THEO KHÁCH SẠN (H1, A-83 / A-84): mọi đọc / ghi qua repository có phạm vi; KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>.
/// Ghi kho QUA đường ghi sổ dùng chung của #38 (DEV CHỐT 4, A-132): <see cref="IStockMovementRepository"/> (chỉ ghi thêm — INV-01) + <see cref="IStockTransferRowLock"/> (khoá S TimeSystem · X Product);
/// khoá X phiếu qua <see cref="IStockCountRowLock"/>. Thứ tự khoá TimeSystem → StockCount → Product (A-125, R-12-04-36).
/// </summary>
public partial class StockCountService : IStockCountService
{
    private readonly ILogger _logger;
    private readonly IStockCountRepository _counts;
    private readonly IStockCountLineRepository _lines;
    private readonly IStockCountRowLock _countLock;
    private readonly IStockTransferRowLock _rowLock;
    private readonly IStockMovementRepository _movements;
    private readonly IStockSettingRepository _settings;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly IUnitRepository _units;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ kiểm kê. Tham số: các phụ thuộc DI (repository có phạm vi, khoá hàng MOD-12, VW-01, nhật ký, người dùng, giao dịch, ánh xạ tên người dùng).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="counts">Phiếu kiểm kê.</param>
    /// <param name="lines">Dòng phiếu.</param>
    /// <param name="countLock">Khoá X hàng phiếu.</param>
    /// <param name="rowLock">Khoá S TimeSystem / X Product (đường ghi sổ của #38 / #40).</param>
    /// <param name="movements">Sổ biến động kho (#38).</param>
    /// <param name="settings">Cấu hình kho (CF-21).</param>
    /// <param name="products">Sản phẩm.</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="units">Đơn vị tính.</param>
    /// <param name="hotels">Khách sạn (CF-31).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public StockCountService(
        ILogger<StockCountService> logger,
        IStockCountRepository counts,
        IStockCountLineRepository lines,
        IStockCountRowLock countLock,
        IStockTransferRowLock rowLock,
        IStockMovementRepository movements,
        IStockSettingRepository settings,
        IProductRepository products,
        IWarehouseRepository warehouses,
        IUnitRepository units,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICommandRequestRepository commandRequests,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _counts = counts;
        _lines = lines;
        _countLock = countLock;
        _rowLock = rowLock;
        _movements = movements;
        _settings = settings;
        _products = products;
        _warehouses = warehouses;
        _units = units;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Ngày hệ thống (VW-01); null khi khách sạn chưa có dòng <c>TimeSystem</c>.</summary>
    private async Task<DateTime?> SystemDateAsync(CancellationToken ct) => (await _timeSystem.GetAsync(ct))?.Date.Date;

    /// <summary>CF-21 hiện tại của khách sạn (null = không dùng ngưỡng — CR-07).</summary>
    private async Task<decimal?> ThresholdAsync(CancellationToken ct)
        => (await _settings.FirstOrDefaultAsync(x => true, cancellationToken: ct))?.CountApprovalThreshold;

    /// <summary>Thời hạn chờ khoá (R-12-04-37): CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống = 60) cộng 5 giây.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + StockTransferRules.LockGraceSeconds);
    }

    /// <summary>
    /// Hàm làm gì: nạp phiếu ĐANG THEO DÕI rồi đọc lại từ CSDL (lệnh nhiều giao dịch nạp cùng phiếu nhiều lần trong MỘT DbContext — giá trị phải là giá trị dưới khoá vừa lấy, không phải bản cũ).
    /// Tham số: <paramref name="id"/> — số phiếu. Trả về: phiếu hoặc null. Tác dụng phụ: một / hai lần đọc; khách sạn khác ⇒ <see cref="HotelAccessDeniedException"/>.
    /// </summary>
    private async Task<StockCount?> LoadTrackedCountAsync(int id, CancellationToken ct)
    {
        var row = await _counts.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
        if (row is not null)
            await _counts.ReloadEntityAsync(row, ct);
        return row;
    }

    /// <summary>Như <see cref="LoadTrackedCountAsync"/> cho một dòng phiếu.</summary>
    private async Task<StockCountLine?> LoadTrackedLineAsync(int id, CancellationToken ct)
    {
        var row = await _lines.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
        if (row is not null)
            await _lines.ReloadEntityAsync(row, ct);
        return row;
    }

    /// <summary>Đặt mốc sửa của phiếu: mới &gt; cũ (R-12-04-35) + người sửa.</summary>
    private void Stamp(StockCount count)
    {
        count.UpdatedDate = StockCountRules.NextStamp(AppClock.Now, count.UpdatedDate);
        count.UpdatedUser = _currentUser.UserId;
    }

    /// <summary>Đặt mốc sửa của một dòng.</summary>
    private void Stamp(StockCountLine line)
    {
        line.UpdatedDate = StockCountRules.NextStamp(AppClock.Now, line.UpdatedDate);
        line.UpdatedUser = _currentUser.UserId;
    }

    /// <summary>Lệnh còn khớp phiếu dưới khoá (R-12-04-35): trạng thái + mốc sửa tới mili-giây.</summary>
    private static bool Matches(StockCount count, EStockCountStatus expectedStatus, DateTime? expectedUpdatedDate)
        => count.Status == expectedStatus && StockCountRules.SameStamp(count.UpdatedDate, expectedUpdatedDate);

    /// <summary>Tên đơn vị theo Id cho một tập sản phẩm (một truy vấn).</summary>
    private async Task<Dictionary<int, string>> UnitNamesAsync(IEnumerable<Product> products, CancellationToken ct)
    {
        var unitIds = products.Select(x => x.UnitId).Distinct().ToList();
        return unitIds.Count == 0 ? [] : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
    }

    /// <summary>Tồn của MỌI sản phẩm có dòng sổ ở một kho tại một ngày (MỘT câu GROUP BY — LF-M12-02); thiếu khoá = 0.</summary>
    private async Task<Dictionary<int, decimal>> WarehouseStockAsync(int warehouseId, DateTime day, CancellationToken ct)
        => (await _movements.GetStockTotalsAsync([warehouseId], day, byWarehouse: true, ct))
            .Where(x => x.WarehouseId == warehouseId)
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Stock));

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Status = false</c> + <c>Data.ResultCode</c> = mã.</summary>
    private static APIResponse<StockCountSaveResultDTO> Fail(string code, string message, string? field = null, int id = 0, DateTime? systemDate = null)
    {
        var response = field is null
            ? APIResponseWith<StockCountSaveResultDTO>.WithMessage(false, message)
            : APIResponseWith<StockCountSaveResultDTO>.WithMessage(false, message, field);
        response.Data = new StockCountSaveResultDTO { Id = id, ResultCode = code, SystemDate = systemDate };
        return response;
    }

    /// <summary>«Dữ liệu không tồn tại» (phiếu / dòng / sản phẩm không còn hoặc khách sạn khác — không lộ, HOTEL_MISMATCH).</summary>
    private static APIResponse<StockCountSaveResultDTO> NotFound(int id = 0) => Fail(StockCountRules.CodeNotFound, ResponseMessages.NotFound, id: id);

    /// <summary>ERR-DAY kèm ngày mới (R-12-04-37).</summary>
    private static APIResponse<StockCountSaveResultDTO> DayChanged(DateTime expected, DateTime actual)
        => Fail(StockTransferRules.CodeErrDay, StockTransferRules.DayChangedMessage(expected, actual), systemDate: actual);

    /// <summary>Lưu ERR-STATE theo <c>RequestId</c> (giao dịch riêng — GỌI NGOÀI giao dịch ghi) rồi trả lỗi; lần gửi song song đã thắng ⇒ phát lại kết quả của nó.</summary>
    private Task<APIResponse<StockCountSaveResultDTO>> StateChangedAsync(string requestId, int countId, EStockCountStatus current, CancellationToken ct)
        => _guard.RejectStateAsync<StockCountSaveResultDTO>(requestId, StockCountRules.ReasonStateChanged, StockCountRules.StateChangedMessage(countId, current), ct, result => RebuildAsync(result, ct));

    /// <summary>Phát lại kết quả đã lưu (ERR-DUP): dựng lại tên sản phẩm của bảng kết quả (không lưu ở CommandRequest).</summary>
    private async Task RebuildAsync(StockCountSaveResultDTO result, CancellationToken ct)
    {
        var ids = result.Lines.Select(x => x.ProductId).Distinct().ToList();
        if (ids.Count == 0)
            return;
        var names = (await _products.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        foreach (var line in result.Lines)
            line.ProductName = names.GetValueOrDefault(line.ProductId);
    }

    /// <summary>Bản «mỏng» để lưu ở <c>ResultJson</c>: bỏ tên sản phẩm (dựng lại khi phát lại).</summary>
    private static string Slim(StockCountSaveResultDTO result)
        => CommandRequestGuard.Serialize(new StockCountSaveResultDTO
        {
            Id = result.Id, Status = result.Status, UpdatedDate = result.UpdatedDate, ResultCode = result.ResultCode, SystemDate = result.SystemDate, MovedToPending = result.MovedToPending,
            AddedCount = result.AddedCount, PostedCount = result.PostedCount, MatchedCount = result.MatchedCount, StockChangedCount = result.StockChangedCount, SkippedCount = result.SkippedCount,
            NotPostedCount = result.NotPostedCount,
            Lines = result.Lines.Select(x => new StockCountLineResultDTO
            {
                LineId = x.LineId, ProductId = x.ProductId, Result = x.Result, StockAtPosting = x.StockAtPosting, Difference = x.Difference, StockMovementId = x.StockMovementId, Message = x.Message,
            }).ToList(),
        });

    /// <summary>Kết quả Thành công của một lệnh trên phiếu (trạng thái + mốc sửa mới).</summary>
    private static StockCountSaveResultDTO Saved(StockCount count) => new() { Id = count.Id, Status = count.Status, UpdatedDate = count.UpdatedDate };

    /// <summary>Trang hợp lệ (1-based) và cỡ trang đã kẹp (DC-14).</summary>
    private static (int Page, int Size) Paging(int pageIndex, int pageSize)
        => (Math.Max(1, pageIndex), ListStandard.ClampPageSize(pageSize, StockCountRules.DefaultPageSize, StockCountRules.MaxPageSize));
}
