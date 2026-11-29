using System.Text.RegularExpressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel danh mục Sản phẩm (R-02-11-26) — CHỈ THÊM mới vào khách sạn của request. Mỗi dòng hợp lệ ghi qua <see cref="IProductService.Create"/>; luật nghiệp vụ của Thêm được kiểm ở CẢ lượt «Kiểm tra» lẫn lượt «Nhập» bằng cùng hàm
/// (<see cref="IProductService.ValidateNewAsync"/>). Ô tham chiếu tra theo Mã (đơn vị tính, dịch vụ — nhiều mã cách nhau «;»); ô số đọc bằng một bộ đọc chung, chữ số không rõ nghìn / thập phân bị từ chối (bài học #15).
/// </summary>
public sealed partial class ProductImportService : CatalogImportBase<CreateProductCommand>
{
    private const char ServiceCodeSeparator = ';';

    private readonly IProductService _service;
    private readonly IProductRepository _repository;
    private readonly IUnitRepository _unitRepository;
    private readonly IServiceRepository _serviceRepository;

    /// <summary>Hàm làm gì: nhận phụ thuộc của bộ nhập. Tác dụng phụ: không.</summary>
    /// <param name="excel">Bộ đọc / dựng Excel của lõi.</param>
    /// <param name="service">Dịch vụ sản phẩm (đường ghi và bộ kiểm).</param>
    /// <param name="repository">Sản phẩm (kiểm trùng ở lượt kiểm tra, trong khách sạn).</param>
    /// <param name="unitRepository">Đơn vị tính của khách sạn (có phạm vi — A-97).</param>
    /// <param name="serviceRepository">Dịch vụ (trong khách sạn).</param>
    /// <param name="logger">Ghi log.</param>
    public ProductImportService(IExcelImportService excel, IProductService service, IProductRepository repository, IUnitRepository unitRepository, IServiceRepository serviceRepository, ILogger<ProductImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
        _unitRepository = unitRepository;
        _serviceRepository = serviceRepository;
    }

    /// <inheritdoc />
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Sản phẩm",
        TemplateFileName = "mau-nhap-san-pham",
        Notes =
        [
            "Mẫu nhập Sản phẩm — giữ nguyên dòng tiêu đề; mã và tên không được trùng sản phẩm đã có của khách sạn (kể cả sản phẩm đang ngừng sử dụng). Sản phẩm được thêm vào khách sạn đang làm việc.",
            "Bắt buộc: Mã, Tên, Mã đơn vị, Giá bán, Giá nhập, Theo dõi tồn kho (1 = Có, 0 = Không — không điền sẵn), Mã dịch vụ (ít nhất một dịch vụ ghi bill theo từng sản phẩm đang sử dụng; nhiều mã cách nhau bằng dấu «;»).",
            "Giá là số nguyên đồng; nên để ô kiểu Số hoặc gõ liền không dấu phân cách. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateProductCommand.Code), Required = true, Example = "BIA33", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreateProductCommand.Name), Required = true, Example = "Bia lon 330", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Mã đơn vị", Property = nameof(CreateProductCommand.UnitId), Required = true, Example = "LON", Note = "Mã đơn vị tính đang Sử dụng của khách sạn đang làm việc", Resolver = ResolveUnitAsync },
            new() { Header = "Giá bán", Property = nameof(CreateProductCommand.Price), Required = true, Example = "25000", Note = "Số nguyên đồng 0 – 9.999.999.999.999", CellResolver = (cell, _) => Task.FromResult(ReadNumber("Giá bán", cell, isMoney: true)) },
            new() { Header = "Giá nhập", Property = nameof(CreateProductCommand.ImportPrice), Required = true, Example = "18000", Note = "Số nguyên đồng 0 – 9.999.999.999.999", CellResolver = (cell, _) => Task.FromResult(ReadNumber("Giá nhập", cell, isMoney: true)) },
            new() { Header = "Theo dõi tồn kho", Property = nameof(CreateProductCommand.UseWarehouse), Example = "1", Note = "Bắt buộc: 1 = Có, 0 = Không" },
            new() { Header = "Tồn tối thiểu", Property = nameof(CreateProductCommand.MinimumInventory), Example = "10", Note = "Tuỳ chọn, tối đa 2 chữ số thập phân", CellResolver = (cell, _) => Task.FromResult(ReadNumber(ProductRules.LabelMinimumInventory, cell, isMoney: false)) },
            new() { Header = "Tồn tối đa", Property = nameof(CreateProductCommand.MaximumInventory), Example = "200", Note = "Tuỳ chọn, không nhỏ hơn tồn tối thiểu", CellResolver = (cell, _) => Task.FromResult(ReadNumber(ProductRules.LabelMaximumInventory, cell, isMoney: false)) },
            new() { Header = "Mã dịch vụ", Property = nameof(CreateProductCommand.ServiceIds), Example = "MINIBAR;BAR", Note = "Bắt buộc; nhiều mã cách nhau «;»", Resolver = ResolveServicesAsync },
            new() { Header = "Trạng thái", Property = nameof(CreateProductCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: đọc một ô số (giá hoặc ngưỡng tồn) — ô số thật lấy GIÁ TRỊ; ô chữ đọc theo quy ước số của lõi, nhưng TỪ CHỐI chữ «một dấu phân cách + đúng 3 chữ số» vì đọc được hai nghĩa (giá: chỉ dấu «.», ngưỡng tồn: «.» hoặc «,»).
    /// Tham số: <paramref name="header"/> — tên cột; <paramref name="cell"/> — ô; <paramref name="isMoney"/> — cột tiền. Trả về: (số, lỗi). Tác dụng phụ: không.
    /// </summary>
    private static (object? Value, string? Error) ReadNumber(string header, ImportCell cell, bool isMoney)
    {
        var text = cell.Text.Trim();
        var isNumericCell = cell.Value is double or float or decimal or int or long or short or byte;
        var ambiguous = isMoney ? DotThousands() : SingleSeparatorThreeDigits();
        if (!isNumericCell && ambiguous.IsMatch(text))
            return (null, $"{header} '{text}' không rõ là phân cách nghìn hay thập phân — gõ số liền, không dùng dấu phân cách");
        return NumberTextRules.TryParseDecimal(cell.Value, text, out var value) ? (value, null) : (null, ResponseMessages.Import.BadNumber(header));
    }

    /// <summary>Chữ kiểu «24.000» ở ô giá: không rõ dấu chấm là phân cách nghìn hay thập phân.</summary>
    [GeneratedRegex(@"^-?\d+\.\d{3}$")]
    private static partial Regex DotThousands();

    /// <summary>Chữ kiểu «1.000» / «1,000» ở ô ngưỡng tồn: một dấu phân cách theo sau đúng ba chữ số.</summary>
    [GeneratedRegex(@"^-?\d+[.,]\d{3}$")]
    private static partial Regex SingleSeparatorThreeDigits();

    /// <summary>Hàm làm gì: tra Mã đơn vị → Id TRONG khách sạn của vai trò (repository có phạm vi — R-02-11-5 / 26, A-97). Mã không có / chỉ có ở khách sạn khác / đã ngừng ⇒ lỗi dòng. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<(object? Value, string? Error)> ResolveUnitAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var unit = await _unitRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        return unit is { Status: true } ? (unit.Id, null) : (null, $"Mã đơn vị '{code}' không tồn tại hoặc đã ngừng sử dụng");
    }

    /// <summary>Hàm làm gì: tra các Mã dịch vụ (cách «;») thành Id TRONG khách sạn của vai trò (R-02-11-26). Trả về: danh sách Id, hoặc lỗi dòng nêu mã không có. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<(object? Value, string? Error)> ResolveServicesAsync(string raw, CancellationToken ct)
    {
        var codes = raw.Split(ServiceCodeSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var ids = new List<int>(codes.Count);
        var missing = new List<string>();
        foreach (var code in codes)
        {
            // Chỉ thấy dịch vụ của khách sạn đang làm việc (repository có phạm vi); điều kiện BillType 1 / đang Sử dụng do bộ kiểm của thao tác Thêm xét.
            var service = await _serviceRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
            if (service == null) missing.Add(code);
            else ids.Add(service.Id);
        }
        return missing.Count > 0 ? (null, $"Mã dịch vụ '{string.Join(", ", missing)}' không tồn tại trong khách sạn") : (ids, null);
    }

    /// <inheritdoc />
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateProductCommand.Code), "Mã sản phẩm", x => x.Code),
                (nameof(CreateProductCommand.Name), "Tên sản phẩm", x => x.Name))
            : GetImportSpec();

    /// <inheritdoc />
    protected override async Task<string?> ValidateRowAsync(CreateProductCommand command, ImportRowContext row, CancellationToken ct)
        => await _service.ValidateNewAsync(command, ct);

    /// <inheritdoc />
    protected override async Task<string?> CreateAsync(CreateProductCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
