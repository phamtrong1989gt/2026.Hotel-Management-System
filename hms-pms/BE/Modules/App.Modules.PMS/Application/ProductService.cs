using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ module Sản phẩm (F-02-11, R-02-11-1…28) — hàng hoá bán kèm của MỘT khách sạn, gắn dịch vụ <c>BillType</c> 1 qua <see cref="ProductsService"/>. Phần ghi đơn ở tệp này; đọc ở <c>.Read.cs</c>, hàng loạt ở <c>.Batch.cs</c>, kiểm luật / nhật ký / tra cứu ở <c>.Helpers.cs</c>.
/// <para>Phạm vi khách sạn (R-02-11-1, A-83 / A-84): mọi truy vấn đi qua repository có phạm vi — bản ghi / dịch vụ khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403); đơn vị chưa gán khách sạn ⇒ fail-closed. <c>ProductsService</c> không có <c>HotelId</c> nên chỉ đụng sau khi đã nạp sản phẩm.</para>
/// <para>Ghi: <c>Product</c> + <c>ProductsService</c> (+ Kho chính nếu thiếu — R-02-11-11) + nhật ký <c>adm.Log</c> (A-67) trong MỘT giao dịch (R-02-11-13 / 23).</para>
/// Phụ thuộc: các repository ở trên và bảng đếm tham chiếu (DC-12), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>.
/// </summary>
public partial class ProductService : IProductService, IExportRowsEnricher<ProductDTO>
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("TransactionItem", "ProductId"), new("StockMovement", "ProductId"), new("StockCountLine", "ProductId"), new("StockTransfer", "ProductId")];

    private const int DefaultPageSize = 50;

    private const int MaxPageSize = 100;

    private const int MaxBatchSize = 100;

    private const int MaxLookupItems = 50;

    private const string MSG_DUPLICATE = "Mã hoặc Tên sản phẩm đã tồn tại";

    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Price", "ImportPrice", "MinimumInventory", "MaximumInventory", "UseWarehouse", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IProductRepository _repository;
    private readonly IProductsServiceRepository _linkRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IUnitRepository _unitRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly ITransactionItemRepository _transactionItemRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IStockCountLineRepository _stockCountLineRepository;
    private readonly IStockTransferRepository _stockTransferRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: nhận mọi phụ thuộc của module. Tham số: logger, repository của <see cref="Product"/> / bảng nối / dịch vụ / đơn vị / kho / bốn bảng tham chiếu, dịch vụ nhật ký, phản hồi, người dùng, ánh xạ, giao dịch, hàng loạt, ánh xạ người dùng.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Ghi log kỹ thuật.</param>
    /// <param name="repository">Sản phẩm (phạm vi khách sạn).</param>
    /// <param name="linkRepository">Bảng nối sản phẩm - dịch vụ.</param>
    /// <param name="serviceRepository">Dịch vụ (phạm vi khách sạn).</param>
    /// <param name="unitRepository">Đơn vị tính của khách sạn (có phạm vi — A-97).</param>
    /// <param name="warehouseRepository">Kho (phạm vi khách sạn).</param>
    /// <param name="transactionItemRepository">Dòng bán (đếm).</param>
    /// <param name="stockMovementRepository">Sổ kho (đếm).</param>
    /// <param name="stockCountLineRepository">Dòng kiểm kê (đếm).</param>
    /// <param name="stockTransferRepository">Phiếu chuyển kho (đếm).</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="response">Dựng phản hồi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="mapper">Ánh xạ DTO.</param>
    /// <param name="transaction">Giao dịch.</param>
    /// <param name="batchExecutor">Thực thi hàng loạt.</param>
    /// <param name="userMapping">Gắn tên người tạo / sửa.</param>
    public ProductService(
        ILogger<ProductService> logger,
        IProductRepository repository,
        IProductsServiceRepository linkRepository,
        IServiceRepository serviceRepository,
        IUnitRepository unitRepository,
        IWarehouseRepository warehouseRepository,
        ITransactionItemRepository transactionItemRepository,
        IStockMovementRepository stockMovementRepository,
        IStockCountLineRepository stockCountLineRepository,
        IStockTransferRepository stockTransferRepository,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _linkRepository = linkRepository;
        _serviceRepository = serviceRepository;
        _unitRepository = unitRepository;
        _warehouseRepository = warehouseRepository;
        _transactionItemRepository = transactionItemRepository;
        _stockMovementRepository = stockMovementRepository;
        _stockCountLineRepository = stockCountLineRepository;
        _stockTransferRepository = stockTransferRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <inheritdoc />
    public async Task<APIResponse<ProductDTO>> Create(CreateProductCommand model, CancellationToken ct = default)
    {
        try
        {
            Product? data = null;
            // Kiểm + ghi trong MỘT giao dịch: dịch vụ liên kết được đọc lại trong giao dịch ghi nên không đổi BillType / Status giữa lúc kiểm và lúc ghi (R-02-11-12 / 13).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ProductDTO>?>(async () =>
            {
                // [Guard] Mọi luật của thao tác Thêm (bắt buộc, đơn vị, giá, ngưỡng tồn, cờ kho, dịch vụ) — dùng CHUNG với Nhập Excel (R-02-11-26).
                var (invalid, services) = await CheckNewAsync(model, ct);
                if (invalid != null)
                    return invalid;

                // [Guard] Trùng Mã rồi Tên trong khách sạn (kể cả Ngừng sử dụng, không phân biệt hoa thường) → lỗi dưới đúng ô, không ghi (R-02-11-3 / 4).
                var dup = await CheckDuplicateAsync(model.Code, model.Name, null);
                if (dup != null)
                    return dup;

                var entity = new Product
                {
                    Code = model.Code,
                    Name = model.Name,
                    UnitId = model.UnitId!.Value,
                    Price = model.Price!.Value,
                    ImportPrice = model.ImportPrice!.Value,
                    MinimumInventory = model.MinimumInventory,
                    MaximumInventory = model.MaximumInventory,
                    UseWarehouse = model.UseWarehouse!.Value,
                    Status = model.Status,
                    CreatedDate = AppClock.Now,
                    CreatedUser = _currentUser.UserId,
                };
                var line = await BuildCreateLogLineAsync(entity, services, ct);

                await _repository.AddAsync(entity, ct);   // HotelId do repository đóng dấu (A-83)
                await _repository.SaveChangesAsync(ct);   // lấy Id
                foreach (var service in services)
                    await _linkRepository.AddAsync(new ProductsService { ProductId = entity.Id, ServiceId = service.Id }, ct);
                var warehouseAdded = await EnsureMainWarehouseAsync(entity.UseWarehouse, ct);   // R-02-11-11

                await _logService.AddLogAsync(entity.Id, line);
                if (warehouseAdded)
                    await _logService.AddLogAsync(entity.Id, MainWarehouseLogLine);
                await _repository.SaveChangesAsync(ct);
                data = entity;
                return null;
            }, cancellationToken: ct);
            if (blocked != null)
                return blocked;

            return APIResponseWith<ProductDTO>.StatusOk(await ToDtoAsync(data!, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ProductDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ProductDTO>> Edit(EditProductCommand model, CancellationToken ct = default)
    {
        try
        {
            Product? data = null;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ProductDTO>?>(async () =>
            {
                // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng: khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại".
                var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED, nạp TRONG giao dịch SERIALIZABLE (giữ khoá tới khi commit)
                if (existing == null)
                    return Fail(ResponseMessages.NotFound);

                // [Guard] Khoá lạc quan (A-140 C2 / A-141 — dev chốt theo đề xuất reviewer 2026-12-03, A-142): thiếu mốc / mốc lệch (người khác đã sửa, bật / tắt hàng loạt, đổi giá sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
                if (model.ExpectedUpdatedDate is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                    return CatalogEditStamp.StateChanged<ProductDTO>();

                // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-11-29, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
                var codeLocked = CatalogCodeLock.Check<ProductDTO>(existing.Code, model.Code);
                if (codeLocked != null)
                    return codeLocked;

                // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa: thiếu ⇒ từ chối, KHÔNG ánh xạ null → false lặng lẽ (che đường gọi trực tiếp dịch vụ — API đã chặn bằng [Required]).
                if (model.Status is null)
                    return Fail("Trạng thái không được để trống", nameof(EditProductCommand.Status));

                var required = CheckRequired(model.Code, model.Name, model.UnitId);
                if (required != null)
                    return required;
                var unitId = model.UnitId!.Value;

                // [Guard] Đơn vị phải cùng khách sạn ở MỌI lần Lưu, kể cả khi giữ nguyên (R-02-11-5, A-84 mục 2): khách sạn khác ⇒ 403.
                var unitHotelError = await CheckUnitHotelAsync(unitId, ct);
                if (unitHotelError != null)
                    return unitHotelError;

                // [Guard] UNIT_LOCKED: đổi đơn vị khi sản phẩm còn tham chiếu → chặn, nêu bảng và số lượng (R-02-11-6).
                if (unitId != existing.UnitId)
                {
                    var counts = await CountAllReferencesAsync([existing.Id], ct);
                    var total = counts.Total(existing.Id);
                    if (total > 0)
                        return Fail(UnitLockedMessage(total, counts.Describe(existing.Id)), nameof(EditProductCommand.UnitId));
                    // [Guard] Đơn vị MỚI phải đang Sử dụng (R-02-11-5). Đơn vị không đổi thì không kiểm lại trạng thái (PRD §6).
                    var unitError = await CheckUnitActiveAsync(unitId, ct);
                    if (unitError != null)
                        return unitError;
                }

                var inventory = CheckInventory(model.MinimumInventory, model.MaximumInventory);
                if (inventory != null)
                    return inventory;

                // [Guard] Mọi dịch vụ trong danh sách phải hợp lệ ở MỌI lần Lưu, còn ít nhất một (R-02-11-12 / 14 / 21).
                var (serviceError, services) = await CheckServicesAsync(model.ServiceIds, ct);
                if (serviceError != null)
                    return serviceError;

                // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-11-4).
                var dup = await CheckDuplicateAsync(model.Code, model.Name, existing.Id);
                if (dup != null)
                    return dup;

                var links = await _linkRepository.SearchAsync(asNoTracking: false, x => x.ProductId == existing.Id, cancellationToken: ct);   // TRACKED
                var wanted = services.Select(x => x.Id).ToHashSet();
                var removed = links.Where(x => !wanted.Contains(x.ServiceId)).ToList();
                var added = wanted.Except(links.Select(x => x.ServiceId)).OrderBy(x => x).ToList();

                var changeLines = await BuildChangeLinesAsync(existing, model, links.Select(x => x.ServiceId).ToList(), services, ct);
                var needsWarehouse = await NeedsMainWarehouseAsync(existing.UseWarehouse, ct);
                // [Guard] Không trường / liên kết nào đổi và không cần tạo Kho chính → không ghi CSDL / nhật ký, trả bản ghi hiện có.
                data = existing;
                if (changeLines.Count == 0 && !needsWarehouse)
                    return null;

                if (changeLines.Count > 0)
                {
                    existing.Code = model.Code;
                    existing.Name = model.Name;
                    existing.UnitId = unitId;
                    existing.MinimumInventory = model.MinimumInventory;
                    existing.MaximumInventory = model.MaximumInventory;
                    existing.Status = model.Status.Value;
                    existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn TĂNG dù đồng hồ lùi (khoá lạc quan)
                    existing.UpdatedUser = _currentUser.UserId;
                    // Bản ghi đang được theo dõi ⇒ chỉ cột đổi mới ghi: Price / ImportPrice / UseWarehouse không bị ghi đè (R-02-11-16).
                    foreach (var link in removed)
                        _linkRepository.Delete(link);
                    foreach (var serviceId in added)
                        await _linkRepository.AddAsync(new ProductsService { ProductId = existing.Id, ServiceId = serviceId }, ct);
                }
                if (await EnsureMainWarehouseAsync(existing.UseWarehouse, ct))
                    changeLines.Add(MainWarehouseLogLine);   // R-02-11-11

                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3 / A-142, lessons #26): khoá khoảng của phép đếm UNIT_LOCKED + bản đọc lại dịch vụ liên kết tới khi commit — tham chiếu / dịch vụ đổi chen vào phải chờ (hoặc bế tắc ⇒ ConcurrentWrite)
            if (blocked != null)
                return blocked;

            return APIResponseWith<ProductDTO>.StatusOk(await ToDtoAsync(data!, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (ProductConfiguration): UPDATE chạm 0 dòng = người khác đã sửa / đổi giá / bật-tắt hàng loạt / xoá giữa lúc nạp và lúc lưu (A-140 C2):
            // hàng CÒN ⇒ ERR-STATE (giao diện nạp lại); hàng MẤT ⇒ «Dữ liệu không tồn tại».
            return await ConcurrencyFailureAsync(model.Id, "sửa", ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("sửa");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ProductDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ProductDTO>> EditPricing(EditProductPricingCommand model, CancellationToken ct = default)
    {
        try
        {
            Product? data = null;
            var needsOpeningStock = false;
            // Lệnh xin TẮT theo dõi tồn kho ⇒ giao dịch SERIALIZABLE: phép đếm tồn bên dưới khoá khoảng đọc của StockMovement tới khi commit, phiếu nhập / xuất chen vào sau lần đếm phải chờ (R-02-11-30, dev 2026-12-09; lessons #26).
            // Các lệnh còn lại giữ mức mặc định của bộ chạy giao dịch.
            var isolation = model.UseWarehouse == false ? System.Data.IsolationLevel.Serializable : System.Data.IsolationLevel.RepeatableRead;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ProductDTO>?>(async () =>
            {
                var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED, nạp TRONG giao dịch; khách sạn khác ⇒ 403
                if (existing == null)
                    return Fail(ResponseMessages.NotFound);

                // [Guard] Khoá lạc quan của Đổi giá (giá / cờ kho là tiền — dev chốt Q1 theo đề xuất reviewer 2026-12-03, A-142): thiếu / lệch mốc ⇒ ERR-STATE, KHÔNG ghi — không đè giá người khác vừa đổi.
                if (model.ExpectedUpdatedDate is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                    return CatalogEditStamp.StateChanged<ProductDTO>();

                // [Guard] Ba ô bắt buộc + miền giá (R-02-11-7 / 9) — che cả đường gọi trực tiếp dịch vụ.
                var invalid = CheckPrices(model.Price, model.ImportPrice) ?? CheckUseWarehouse(model.UseWarehouse);
                if (invalid != null)
                    return invalid;
                var price = model.Price!.Value;
                var importPrice = model.ImportPrice!.Value;
                var useWarehouse = model.UseWarehouse!.Value;

                var changeLines = BuildPricingChangeLines(existing, price, importPrice, useWarehouse);
                data = existing;
                // [Guard] Không giá trị nào đổi → không ghi CSDL / nhật ký (R-02-11-17).
                if (changeLines.Count == 0)
                    return null;

                // [Guard] Tắt theo dõi tồn kho (true → false) khi còn tồn khác 0 ở BẤT KỲ kho nào ⇒ STOCK_REMAINS dưới ô UseWarehouse, KHÔNG ghi gì (R-02-11-30, dev 2026-12-09). Đếm TRONG giao dịch ghi này.
                if (existing.UseWarehouse && !useWarehouse)
                {
                    var remaining = await FindRemainingStockAsync(existing.Id, ct);
                    if (remaining.Count > 0)
                        return Fail(StockRemainsMessage(remaining), nameof(EditProductPricingCommand.UseWarehouse));
                }

                needsOpeningStock = !existing.UseWarehouse && useWarehouse;   // R-02-11-18: chỉ nhắc khi Không → Có
                existing.Price = price;
                existing.ImportPrice = importPrice;
                existing.UseWarehouse = useWarehouse;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn TĂNG (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;
                if (await EnsureMainWarehouseAsync(useWarehouse, ct))
                    changeLines.Add(MainWarehouseLogLine);   // R-02-11-11

                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);   // MỘT dòng mỗi trường đổi (R-02-11-17, A-67)
                await _repository.SaveChangesAsync(ct);
                return null;
            }, isolation, ct);
            if (blocked != null)
                return blocked;

            var dto = await ToDtoAsync(data!, ct);
            dto.NeedsOpeningStock = needsOpeningStock;
            return APIResponseWith<ProductDTO>.StatusOk(dto);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Concurrency token UpdatedDate: hàng còn ⇒ ERR-STATE (người khác vừa đổi), hàng mất ⇒ «Dữ liệu không tồn tại».
            return await ConcurrencyFailureAsync(model.Id, "đổi giá", ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("đổi giá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ProductDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ProductDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            Product? entity = null;
            // Nạp + đếm lại + xoá trong MỘT giao dịch SERIALIZABLE: còn tham chiếu thì trả lỗi, không ghi gì.
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ProductDTO>?>(async () =>
            {
                entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED, nạp lại TRONG giao dịch (giữ khoá tới khi commit); khách sạn khác ⇒ 403
                // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
                if (entity == null)
                    return Fail(ResponseMessages.NotFound);

                var total = (await CountAllReferencesAsync([id], ct)).Total(id);
                // [Guard] IN_USE: còn tham chiếu → chặn xoá, giữ bản ghi; người dùng chỉ Ngừng sử dụng được (R-02-11-19).
                if (total > 0)
                    return Fail(InUseMessage(total));

                foreach (var link in await _linkRepository.SearchAsync(asNoTracking: false, x => x.ProductId == id, cancellationToken: ct))
                    _linkRepository.Delete(link);   // R-02-11-13 / 19
                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa sản phẩm: {ChangeLogText.Quote(entity.Name)} (mã {ChangeLogText.Quote(entity.Code)})");
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3 / A-142, lessons #26): khoá khoảng của 4 phép đếm tham chiếu tới khi commit — tham chiếu chen vào giữa lúc đếm và lúc xoá phải chờ
            if (blocked != null)
                return blocked;

            return _response.StatusOk<ProductDTO>(entity!);   // Delete chỉ map — không gắn người dùng
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (⇒ «không còn» — mục tiêu đã đạt) HOẶC người khác vừa sửa nó (concurrency token ⇒ hàng còn ⇒ ERR-STATE, giao diện nạp lại rồi xoá lại).
            return await ConcurrencyFailureAsync(id, "xoá", ct);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("xoá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ProductDTO>(ex); }
    }
}
