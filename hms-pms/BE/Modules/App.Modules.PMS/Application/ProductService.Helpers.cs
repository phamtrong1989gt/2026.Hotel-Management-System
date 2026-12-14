using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần dùng chung của <see cref="ProductService"/>: kiểm luật (Thêm / Sửa / Đổi giá / Nhập Excel), Kho chính dự phòng, đếm tham chiếu, gắn dữ liệu tra cứu và dựng dòng nhật ký.
/// </summary>
public partial class ProductService
{
    private const string TextActive = "Sử dụng";
    private const string TextInactive = "Ngừng sử dụng";
    private const string TextYes = "Có";
    private const string TextNo = "Không";
    private const string TextNoService = "Chưa gắn dịch vụ";

    private const string MSG_CODE_REQUIRED = "Mã không được để trống";
    private const string MSG_NAME_REQUIRED = "Tên không được để trống";
    private const string MSG_UNIT_REQUIRED = "Đơn vị tính không được để trống";
    private const string MSG_UNIT_INVALID = "Đơn vị tính không tồn tại hoặc đã ngừng sử dụng";
    private const string MSG_PRICE_REQUIRED = "Giá bán không được để trống";
    private const string MSG_IMPORT_PRICE_REQUIRED = "Giá nhập không được để trống";
    private const string MSG_USE_WAREHOUSE_REQUIRED = "Chọn Có hoặc Không cho ô Theo dõi tồn kho";
    private const string MSG_SERVICE_REQUIRED = "Chọn ít nhất một dịch vụ cho sản phẩm";

    private const string MainWarehouseLogLine = $"Tạo kho «{Warehouse.MainWarehouseName}» ({Warehouse.MainWarehouseCode}) cho khách sạn chưa có kho";

    /// <summary>Câu chặn xoá khi sản phẩm còn <paramref name="count"/> bản ghi tham chiếu (IN_USE — R-02-11-19).</summary>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Câu chặn đổi đơn vị tính khi còn tham chiếu, kèm bảng và số lượng <paramref name="detail"/> (UNIT_LOCKED — R-02-11-6).</summary>
    private static string UnitLockedMessage(int count, string detail) => $"Không thể đổi vì đã có {count} bản ghi khác sử dụng ({detail})";

    /// <summary>Câu từ chối dịch vụ liên kết không hợp lệ, nêu mã các dịch vụ <paramref name="codes"/> (SERVICE_INVALID — R-02-11-12).</summary>
    private static string ServiceInvalidMessage(string codes)
        => $"Dịch vụ liên kết không hợp lệ: {codes}. Chỉ chọn dịch vụ ghi bill theo từng sản phẩm, đang Sử dụng, của khách sạn đang làm việc";

    /// <summary>Phong bì lỗi nghiệp vụ; <paramref name="field"/> (tên thuộc tính của lệnh) để giao diện đặt lỗi dưới đúng ô.</summary>
    private static APIResponse<ProductDTO> Fail(string message, string? field = null)
        => APIResponseWith<ProductDTO>.WithMessage(false, message, field);

    /// <summary>Số trong dòng nhật ký: bỏ số 0 thừa, tối đa 2 chữ số thập phân, kiểu Việt Nam («1.234,5»).</summary>
    private static string FormatNumber(decimal value) => value.ToString("#,##0.##", FolioRules.VietnameseNumbers);

    /// <summary>Như <see cref="FormatNumber(decimal)"/>; giá trị trống ghi bằng chữ trống chuẩn của lõi.</summary>
    private static string FormatNumber(decimal? value) => value is { } number ? FormatNumber(number) : ChangeLogText.Empty;

    // ──────────────────────────────────────────
    // ── KIỂM LUẬT (thứ tự theo F-02-11 Luồng chính)
    // ──────────────────────────────────────────

    /// <inheritdoc />
    public async Task<string?> ValidateNewAsync(CreateProductCommand model, CancellationToken ct = default)
        => (await CheckNewAsync(model, ct)).Error?.Message;

    /// <summary>
    /// Hàm làm gì: kiểm mọi luật của thao tác Thêm trừ trùng Mã / Tên (R-02-11-2, 5, 7, 8, 9, 12). Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/>.
    /// Trả về: lỗi đầu tiên (hoặc null) kèm danh sách dịch vụ đã nạp khi đạt. Tác dụng phụ: đọc CSDL.
    /// </summary>
    private async Task<(APIResponse<ProductDTO>? Error, List<Service> Services)> CheckNewAsync(CreateProductCommand model, CancellationToken ct)
    {
        var required = CheckRequired(model.Code, model.Name, model.UnitId);
        if (required != null) return (required, []);
        var unit = await CheckUnitHotelAsync(model.UnitId!.Value, ct) ?? await CheckUnitActiveAsync(model.UnitId.Value, ct);
        if (unit != null) return (unit, []);
        var invalid = CheckPrices(model.Price, model.ImportPrice)
                      ?? CheckInventory(model.MinimumInventory, model.MaximumInventory)
                      ?? CheckUseWarehouse(model.UseWarehouse);
        if (invalid != null) return (invalid, []);
        return await CheckServicesAsync(model.ServiceIds, ct);
    }

    /// <summary>Mã, Tên, Đơn vị tính bắt buộc (R-02-11-2 / 5). Trả về: lỗi đầu tiên hoặc null.</summary>
    private static APIResponse<ProductDTO>? CheckRequired(string code, string name, int? unitId)
    {
        // [Guard] Mã / Tên rỗng sau khi cắt khoảng trắng và đơn vị chưa chọn (R-02-11-2 / 5).
        if (string.IsNullOrWhiteSpace(code)) return Fail(MSG_CODE_REQUIRED, nameof(CreateProductCommand.Code));
        if (string.IsNullOrWhiteSpace(name)) return Fail(MSG_NAME_REQUIRED, nameof(CreateProductCommand.Name));
        if (unitId is not > 0) return Fail(MSG_UNIT_REQUIRED, nameof(CreateProductCommand.UnitId));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: đơn vị tính gắn vào sản phẩm PHẢI thuộc khách sạn đang làm việc (R-02-11-1 / 5, R-01-03-18; A-84 mục 2) — chạy ở MỌI lần ghi mang đơn vị (Thêm · Sửa kể cả khi giữ nguyên · Nhập Excel).
    /// Tham số: <paramref name="unitId"/> — Id đơn vị trong lệnh; <paramref name="ct"/>. Trả về: lỗi dưới ô Đơn vị khi Id không tồn tại, null khi cùng khách sạn. Tác dụng phụ: đọc CSDL; đơn vị của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> (403).
    /// </summary>
    private async Task<APIResponse<ProductDTO>?> CheckUnitHotelAsync(int unitId, CancellationToken ct)
        // [Guard] Khoá ngoại tới danh mục THEO KHÁCH SẠN: không có khoá ngoại vật lý nên kiểm cùng khách sạn trước khi lưu.
        => await _unitRepository.ExistsInSameHotelAsync(unitId, ct) ? null : Fail(MSG_UNIT_INVALID, nameof(CreateProductCommand.UnitId));

    /// <summary>Đơn vị tính mới gắn phải đang Sử dụng (R-02-11-5). Trả về: lỗi dưới ô Đơn vị hoặc null. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<APIResponse<ProductDTO>?> CheckUnitActiveAsync(int unitId, CancellationToken ct)
    {
        var unit = await _unitRepository.GetByIdAsync(unitId, cancellationToken: ct);
        // [Guard] Chỉ nhận đơn vị tính đang Sử dụng (R-02-11-5) — chỉ khi đặt đơn vị MỚI.
        return unit is not { Status: true } ? Fail(MSG_UNIT_INVALID, nameof(CreateProductCommand.UnitId)) : null;
    }

    /// <summary>Giá bán và Giá nhập bắt buộc, số nguyên đồng trong miền (R-02-11-7). Trả về: lỗi đầu tiên hoặc null.</summary>
    private static APIResponse<ProductDTO>? CheckPrices(decimal? price, decimal? importPrice)
    {
        // [Guard] Bắt buộc + số nguyên đồng trong miền (R-02-11-7, PRICE_RANGE).
        if (price is not { } sell) return Fail(MSG_PRICE_REQUIRED, nameof(CreateProductCommand.Price));
        if (importPrice is not { } buy) return Fail(MSG_IMPORT_PRICE_REQUIRED, nameof(CreateProductCommand.ImportPrice));
        if (!ProductRules.IsValidPrice(sell)) return Fail(ProductRules.MsgPriceRange, nameof(CreateProductCommand.Price));
        if (!ProductRules.IsValidPrice(buy)) return Fail(ProductRules.MsgPriceRange, nameof(CreateProductCommand.ImportPrice));
        return null;
    }

    /// <summary>Miền hai ngưỡng tồn và quan hệ tối đa không nhỏ hơn tối thiểu (R-02-11-8). Trả về: lỗi đầu tiên hoặc null.</summary>
    private static APIResponse<ProductDTO>? CheckInventory(decimal? minimum, decimal? maximum)
    {
        // [Guard] Mỗi ngưỡng ≥ 0, tối đa 2 chữ số thập phân; có cả hai thì tối đa ≥ tối thiểu (R-02-11-8).
        if (ProductRules.InventoryError(minimum, ProductRules.LabelMinimumInventory) is { } minError)
            return Fail(minError, nameof(CreateProductCommand.MinimumInventory));
        if (ProductRules.InventoryError(maximum, ProductRules.LabelMaximumInventory) is { } maxError)
            return Fail(maxError, nameof(CreateProductCommand.MaximumInventory));
        if (minimum is { } min && maximum is { } max && max < min)
            return Fail(ProductRules.MsgMaxLessThanMin, nameof(CreateProductCommand.MaximumInventory));
        return null;
    }

    /// <summary>Cờ theo dõi tồn kho phải được chọn Có hoặc Không (R-02-11-9). Trả về: lỗi hoặc null.</summary>
    private static APIResponse<ProductDTO>? CheckUseWarehouse(bool? useWarehouse)
        // [Guard] Cờ kho phải được CHỌN — không mặc định (R-02-11-9).
        => useWarehouse is null ? Fail(MSG_USE_WAREHOUSE_REQUIRED, nameof(CreateProductCommand.UseWarehouse)) : null;

    /// <summary>Danh sách dịch vụ liên kết: ít nhất một, mọi dịch vụ ghi bill theo sản phẩm, đang Sử dụng, cùng khách sạn (R-02-11-12). Trả về: lỗi, hoặc các dịch vụ xếp theo Mã. Tác dụng phụ: đọc CSDL; dịch vụ khách sạn khác ⇒ 403.</summary>
    private async Task<(APIResponse<ProductDTO>? Error, List<Service> Services)> CheckServicesAsync(List<int>? serviceIds, CancellationToken ct)
    {
        var ids = (serviceIds ?? []).Distinct().ToList();
        // [Guard] SERVICE_REQUIRED (R-02-11-12).
        if (ids.Count == 0)
            return (Fail(MSG_SERVICE_REQUIRED, nameof(CreateProductCommand.ServiceIds)), []);

        // Đọc THEO ID qua repository có phạm vi: dịch vụ khách sạn khác ⇒ HotelAccessDeniedException (403) — khoá liên kết phải cùng khách sạn (R-02-11-1, A-84 mục 2 / 3).
        var services = await _serviceRepository.GetByIdsAsync(ids, ct);
        var found = services.ToDictionary(x => x.Id);
        var invalid = ids
            .Where(id => !found.TryGetValue(id, out var s) || !s.Status || s.BillType != EBillType.BillItems)
            .Select(id => found.TryGetValue(id, out var s) ? s.Code : $"#{id}")
            .ToList();
        // [Guard] SERVICE_INVALID: không tồn tại, không đang Sử dụng hoặc không phải BillType 1 (R-02-11-12).
        if (invalid.Count > 0)
            return (Fail(ServiceInvalidMessage(string.Join(", ", invalid)), nameof(CreateProductCommand.ServiceIds)), []);
        return (null, services.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase).ToList());
    }

    /// <summary>Mã rồi Tên không trùng bản ghi khác của khách sạn (R-02-11-3 / 4); <paramref name="excludeId"/> = bản ghi đang sửa. Trả về: lỗi dưới đúng ô hoặc null.</summary>
    private async Task<APIResponse<ProductDTO>?> CheckDuplicateAsync(string code, string name, int? excludeId)
    {
        var dup = await DuplicateValidator.ValidateFields<Product>(
            _repository,
            (x => x.Code, code, "Mã", excludeId, _ => "Mã đã tồn tại"),
            (x => x.Name, name, "Tên", excludeId, _ => "Tên đã tồn tại"));
        return dup == null ? null : APIResponseWith<ProductDTO>.WithMessage(dup.Status, dup.Message, dup.Field);
    }

    // ──────────────────────────────────────────
    // ── KHO CHÍNH DỰ PHÒNG (R-02-11-11) · ĐẾM THAM CHIẾU (DC-12)
    // ──────────────────────────────────────────

    /// <summary>Có cần tạo Kho chính dự phòng không: sản phẩm theo dõi tồn kho và khách sạn chưa có kho nào (R-02-11-11). Tác dụng phụ: đọc CSDL.</summary>
    private async Task<bool> NeedsMainWarehouseAsync(bool useWarehouse, CancellationToken ct)
        => useWarehouse && !await _warehouseRepository.AnyAsync(x => x.Id > 0, ct);

    /// <summary>
    /// Hàm làm gì: tìm các kho của khách sạn mà sản phẩm CÒN tồn khác 0 (R-02-11-30, dev 2026-12-09). Tồn = Σ Nhập − Σ Xuất + Σ Điều chỉnh có dấu của <c>StockMovement</c> MỌI ngày (kể cả dòng ngày tương lai), mọi kho kể cả kho đã Ngừng sử dụng; tồn ÂM cũng là khác 0.
    /// Tác dụng phụ: một lần đọc kho + một câu GROUP BY tồn (không ghi); gọi TRONG giao dịch ghi SERIALIZABLE của Đổi giá. Trả về: danh sách (tên kho, tồn) sắp theo tên kho; rỗng = không còn tồn.
    /// </summary>
    /// <param name="productId">Sản phẩm đang tắt theo dõi tồn kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các kho còn tồn khác 0.</returns>
    private async Task<List<(string WarehouseName, decimal Stock)>> FindRemainingStockAsync(int productId, CancellationToken ct)
    {
        var warehouses = await _warehouseRepository.GetAllAsync(ct);   // mọi kho của khách sạn (có phạm vi), kể cả kho Ngừng sử dụng
        if (warehouses.Count == 0)
            return [];
        var stock = await _stockMovementRepository.GetStockByWarehouseAsync(productId, warehouses.Select(w => w.Id).ToList(), DateTime.MaxValue, ct);   // asOf = ngày lớn nhất ⇒ cộng mọi dòng
        return warehouses
            .Where(w => stock.TryGetValue(w.Id, out var qty) && qty != 0m)
            .OrderBy(w => w.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(w => w.Id)
            .Select(w => (w.Name, stock[w.Id]))
            .ToList();
    }

    /// <summary>Hàm làm gì: dựng câu báo STOCK_REMAINS (R-02-11-30) — [AI-PROPOSED] câu chữ; nhiều kho thì liệt kê «kho A (5), kho B (-2)». Số lượng in kiểu bất biến văn hoá, bỏ số 0 thừa.</summary>
    /// <param name="remaining">Các kho còn tồn khác 0.</param>
    /// <returns>Câu báo kèm tên kho và số lượng.</returns>
    private static string StockRemainsMessage(IReadOnlyList<(string WarehouseName, decimal Stock)> remaining)
    {
        var parts = remaining.Select(x => $"{x.WarehouseName} ({x.Stock.ToString("#,##0.####", FolioRules.VietnameseNumbers)})");
        return $"Còn tồn ở kho {string.Join(", ", parts)}; hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho";
    }

    /// <summary>
    /// Hàm làm gì: sản phẩm theo dõi tồn kho ở khách sạn CHƯA có dòng kho nào ⇒ thêm Kho chính vào cùng giao dịch của lần lưu (R-02-11-11). Trả về: true khi đã thêm.
    /// Tác dụng phụ: đọc kho của khách sạn; thêm (chưa lưu) một dòng <see cref="Warehouse"/> — người gọi lưu cùng giao dịch.
    /// </summary>
    private async Task<bool> EnsureMainWarehouseAsync(bool useWarehouse, CancellationToken ct)
    {
        if (!await NeedsMainWarehouseAsync(useWarehouse, ct)) return false;
        await _warehouseRepository.AddAsync(new Warehouse
        {
            Code = Warehouse.MainWarehouseCode,
            Name = Warehouse.MainWarehouseName,
            IsActive = true,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        }, ct);
        return true;
    }

    /// <summary>Đếm tham chiếu của một lô sản phẩm ở bốn bảng giao dịch và kho (DC-12, R-02-11-19), một truy vấn mỗi bảng. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<ProductReferenceCounts> CountAllReferencesAsync(IReadOnlyCollection<int> productIds, CancellationToken ct)
    {
        var ids = productIds.Distinct().ToList();
        var items = await _transactionItemRepository.CountByProductAsync(ids, ct);
        var movements = await _stockMovementRepository.CountByProductAsync(ids, ct);
        var countLines = await _stockCountLineRepository.CountByProductAsync(ids, ct);
        var transfers = await _stockTransferRepository.CountByProductAsync(ids, ct);
        return new ProductReferenceCounts(items, movements, countLines, transfers);
    }

    // ──────────────────────────────────────────
    // ── TRA CỨU
    // ──────────────────────────────────────────

    /// <summary>Bản ghi đọc đầy đủ của một sản phẩm: ánh xạ, gắn đơn vị / dịch vụ liên kết và người tạo / sửa. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<ProductDTO> ToDtoAsync(Product entity, CancellationToken ct)
    {
        var dto = _mapper.Map<ProductDTO>(entity);
        await HydrateAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<ProductDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Một dịch vụ ở ô chọn / danh sách liên kết; tên hiện là «Mã - Tên».</summary>
    private static ProductServiceOptionDTO ToOption(Service service) => new()
    {
        Id = service.Id,
        Code = service.Code,
        Name = service.Name,
        DisplayName = $"{service.Code} - {service.Name}",
        BillType = service.BillType,
        Status = service.Status,
    };

    /// <summary>Hàm làm gì: gắn tên đơn vị + dịch vụ liên kết + nhãn «Chưa gắn dịch vụ» cho MỘT lô dòng bằng ba truy vấn gom (không N+1) — R-02-11-21 / 25. Tác dụng phụ: đọc CSDL, sửa DTO tại chỗ.</summary>
    private async Task HydrateAsync(List<ProductDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0) return;

        var unitIds = items.Select(x => x.UnitId).Where(x => x > 0).Distinct().ToList();
        // Truy vấn THEO ĐIỀU KIỆN (lọc theo khách sạn): đơn vị lạc khách sạn (dữ liệu chưa chuyển theo A-97) để trống tên, không làm cả danh sách bị 403.
        Dictionary<int, string> units = unitIds.Count == 0 ? [] : (await _unitRepository.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        var productIds = items.Select(x => x.Id).Distinct().ToList();
        var links = await _linkRepository.GetAllAsync(x => productIds.Contains(x.ProductId), ct);
        var serviceIds = links.Select(x => x.ServiceId).Distinct().ToList();
        // Truy vấn THEO ĐIỀU KIỆN (lọc theo khách sạn): dữ liệu nối lạc loài không làm cả danh sách bị 403.
        Dictionary<int, Service> services = serviceIds.Count == 0
            ? []
            : (await _serviceRepository.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var byProduct = links.ToLookup(x => x.ProductId, x => x.ServiceId);

        foreach (var item in items)
        {
            if (units.TryGetValue(item.UnitId, out var unitName))
                item.UnitName = unitName;
            item.Services = byProduct[item.Id]
                .Where(services.ContainsKey)
                .Select(id => ToOption(services[id]))
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .ToList();
            item.ServiceIds = item.Services.Select(x => x.Id).ToList();
            item.HasNoService = item.Services.Count == 0;
            item.ServiceNames = item.HasNoService ? TextNoService : string.Join(", ", item.Services.Select(x => x.Name));
        }
    }

    // ──────────────────────────────────────────
    // ── NHẬT KÝ (A-67)
    // ──────────────────────────────────────────

    /// <summary>Tên đơn vị tính trong dòng nhật ký; không thấy trong khách sạn thì ghi Id. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<string> UnitTextAsync(int unitId, CancellationToken ct)
    {
        var unit = await _unitRepository.FirstOrDefaultAsync(x => x.Id == unitId, cancellationToken: ct);   // lọc theo khách sạn: đơn vị cũ lạc khách sạn ghi Id, không chặn lần sửa
        return ChangeLogText.Quote(unit?.Name ?? unitId.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Danh sách tên dịch vụ trong dòng nhật ký, xếp theo tên; rỗng ghi bằng chữ trống chuẩn của lõi.</summary>
    private static string ServiceListText(IEnumerable<string> names)
    {
        var text = string.Join(", ", names.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        return text.Length == 0 ? ChangeLogText.Empty : ChangeLogText.Quote(text);
    }

    /// <summary>MỘT dòng nhật ký của thao tác Thêm nêu đủ giá trị ban đầu (R-02-11-23). Tác dụng phụ: đọc CSDL.</summary>
    private async Task<string> BuildCreateLogLineAsync(Product data, List<Service> services, CancellationToken ct)
        => $"Thêm sản phẩm: {ChangeLogText.Quote(data.Name)} (mã {ChangeLogText.Quote(data.Code)}); đơn vị {await UnitTextAsync(data.UnitId, ct)}; giá bán {FormatNumber(data.Price)}; giá nhập {FormatNumber(data.ImportPrice)}; "
           + $"theo dõi tồn kho {ChangeLogText.FlagText(data.UseWarehouse, TextYes, TextNo)}; tồn tối thiểu {FormatNumber(data.MinimumInventory)}; tồn tối đa {FormatNumber(data.MaximumInventory)}; "
           + $"dịch vụ liên kết {ServiceListText(services.Select(x => x.Name))}; trạng thái {ChangeLogText.FlagText(data.Status, TextActive, TextInactive)}";

    /// <summary>Hàm làm gì: MỘT dòng «trường: cũ → mới» cho mỗi trường đổi của lệnh Sửa, kể cả danh sách dịch vụ liên kết (R-02-11-23, A-67). Gọi TRƯỚC khi ghi đè bản ghi cũ.</summary>
    private async Task<List<string>> BuildChangeLinesAsync(Product before, EditProductCommand after, List<int> oldServiceIds, List<Service> newServices, CancellationToken ct)
    {
        var lines = new List<string>();
        if (before.Code != after.Code)
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (before.Name != after.Name)
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (before.UnitId != after.UnitId!.Value)
            lines.Add($"Đơn vị tính: {await UnitTextAsync(before.UnitId, ct)} → {await UnitTextAsync(after.UnitId.Value, ct)}");
        if (before.MinimumInventory != after.MinimumInventory)
            lines.Add($"Tồn tối thiểu: {FormatNumber(before.MinimumInventory)} → {FormatNumber(after.MinimumInventory)}");
        if (before.MaximumInventory != after.MaximumInventory)
            lines.Add($"Tồn tối đa: {FormatNumber(before.MaximumInventory)} → {FormatNumber(after.MaximumInventory)}");
        if (!oldServiceIds.ToHashSet().SetEquals(newServices.Select(x => x.Id)))
        {
            var oldServices = oldServiceIds.Count == 0 ? [] : await _serviceRepository.GetAllAsync(x => oldServiceIds.Contains(x.Id), ct);
            lines.Add($"Dịch vụ liên kết: {ServiceListText(oldServices.Select(x => x.Name))} → {ServiceListText(newServices.Select(x => x.Name))}");
        }
        if (before.Status != after.Status!.Value)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, TextActive, TextInactive)} → {ChangeLogText.FlagText(after.Status.Value, TextActive, TextInactive)}");
        return lines;
    }

    /// <summary>Một dòng «trường: cũ → mới» cho mỗi trường đổi của thao tác Đổi giá (R-02-11-17). Trả về: rỗng khi không đổi gì.</summary>
    private static List<string> BuildPricingChangeLines(Product before, decimal price, decimal importPrice, bool useWarehouse)
    {
        var lines = new List<string>();
        if (before.Price != price)
            lines.Add($"Giá bán: {FormatNumber(before.Price)} → {FormatNumber(price)}");
        if (before.ImportPrice != importPrice)
            lines.Add($"Giá nhập: {FormatNumber(before.ImportPrice)} → {FormatNumber(importPrice)}");
        if (before.UseWarehouse != useWarehouse)
            lines.Add($"Theo dõi tồn kho: {ChangeLogText.FlagText(before.UseWarehouse, TextYes, TextNo)} → {ChangeLogText.FlagText(useWarehouse, TextYes, TextNo)}");
        return lines;
    }
}
