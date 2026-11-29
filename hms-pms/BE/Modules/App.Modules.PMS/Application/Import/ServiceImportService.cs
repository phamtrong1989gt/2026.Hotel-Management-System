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
/// Nhập Excel dịch vụ (R-02-10; dev: «buộc phải có nhập xuất excel»): khung lõi <see cref="CatalogImportBase{TCommand}"/>, đăng ký keyed <c>"Service"</c> (= tên controller). CHỈ THÊM mới — mỗi dòng đi qua <see cref="IServiceService.Create"/>
/// (cùng guard, HotelId từ vai trò — tệp KHÔNG có cột khách sạn). Mã loại dịch vụ / Mã đơn vị tra theo Mã trong khách sạn (không dùng Id). Dòng Payment điền cột «Vào tiền mặt» (bắt buộc với Thanh toán / Đặt cọc / Hoàn tiền — R-02-10-24).
/// </summary>
public sealed class ServiceImportService : CatalogImportBase<CreateServiceCommand>
{
    private readonly IServiceService _service;
    private readonly IServiceRepository _repository;
    private readonly IServiceTypeRepository _serviceTypeRepository;
    private readonly IUnitRepository _unitRepository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với khung nhập Excel của lõi, dịch vụ (đường ghi mỗi dòng), repository dịch vụ có phạm vi (kiểm trùng ở chế độ chạy thử) và hai repository tra Mã loại / Mã đơn vị.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Bộ đọc / dựng tệp Excel của lõi.</param>
    /// <param name="service">Dịch vụ nghiệp vụ — gọi <c>Create</c> cho từng dòng hợp lệ.</param>
    /// <param name="repository">Repository dịch vụ CÓ PHẠM VI khách sạn — kiểm trùng Mã / Tên (R85).</param>
    /// <param name="serviceTypeRepository">Repository loại dịch vụ có phạm vi — tra Mã loại.</param>
    /// <param name="unitRepository">Repository đơn vị tính của khách sạn (có phạm vi — A-97) — tra Mã đơn vị.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ServiceImportService(IExcelImportService excel, IServiceService service, IServiceRepository repository, IServiceTypeRepository serviceTypeRepository, IUnitRepository unitRepository, ILogger<ServiceImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
        _serviceTypeRepository = serviceTypeRepository;
        _unitRepository = unitRepository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — các cột Mã · Tên · Mã loại dịch vụ · Mã đơn vị · Giá · Thuế (%) · Phí dịch vụ (%) · Giá đã gồm thuế phí · Vào tiền mặt · Trạng thái, kèm ví dụ / ghi chú. Trạng thái trống = 1 (Sử dụng); Giá đã gồm thuế phí trống = 0 [AI-PROPOSED].
    /// Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.
    /// </summary>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Dịch vụ",
        TemplateFileName = "mau-nhap-dich-vu",
        Notes =
        [
            "Mẫu nhập Dịch vụ — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng dịch vụ đã có của khách sạn (kể cả dịch vụ đang ngừng sử dụng). Dịch vụ được thêm vào khách sạn đang làm việc.",
            "Dịch vụ doanh thu: điền Mã đơn vị, Giá (số nguyên đồng), Thuế (%), Phí dịch vụ (%) (0–100, tối đa 2 chữ số thập phân). Dịch vụ thanh toán: để trống các cột giá / thuế / phí / đơn vị và điền «Vào tiền mặt» (1 = Có, 0 = Không; bỏ trống với loại Ghi công nợ).",
            "Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1. Giá đã gồm thuế phí: 1 / 0; bỏ trống = 0.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateServiceCommand.Code), Required = true, Example = "TP_NGAY", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreateServiceCommand.Name), Required = true, Example = "Tiền phòng theo ngày", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Mã loại dịch vụ", Property = nameof(CreateServiceCommand.ServiceTypeId), Required = true, Example = "PHONG", Note = "Mã của loại dịch vụ ĐANG Sử dụng trong khách sạn", Resolver = ResolveServiceTypeAsync },
            new() { Header = "Mã đơn vị", Property = nameof(CreateServiceCommand.UnitId), Example = "DEM", Note = "Mã đơn vị tính đang Sử dụng của khách sạn (dịch vụ doanh thu)", Resolver = ResolveUnitAsync },
            new() { Header = "Giá", Property = nameof(CreateServiceCommand.Price), Example = "500000", Note = "Số nguyên đồng 0 – 9.999.999.999.999 (dịch vụ doanh thu)" },
            new() { Header = "Thuế (%)", Property = nameof(CreateServiceCommand.TaxRate), Example = "10", Note = "0 – 100, tối đa 2 chữ số thập phân (dịch vụ doanh thu)" },
            new() { Header = "Phí dịch vụ (%)", Property = nameof(CreateServiceCommand.ServiceCharge), Example = "5", Note = "0 – 100, tối đa 2 chữ số thập phân (dịch vụ doanh thu)" },
            new() { Header = "Giá đã gồm thuế phí", Property = nameof(CreateServiceCommand.IsNET), Example = "1", Note = "1/0 · trống = 0", DefaultValue = "0" },
            new() { Header = "Vào tiền mặt", Property = nameof(CreateServiceCommand.IsCash), Example = "1", Note = "1/0 — dịch vụ thanh toán (không điền sẵn)" },
            new() { Header = "Trạng thái", Property = nameof(CreateServiceCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>Hàm làm gì: tra Mã loại dịch vụ → Id TRONG khách sạn của vai trò (repository có phạm vi). Mã không có / loại khách sạn khác ⇒ lỗi dòng. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<(object? Value, string? Error)> ResolveServiceTypeAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var type = await _serviceTypeRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        return type == null ? (null, $"Mã loại dịch vụ '{code}' không tồn tại trong khách sạn") : (type.Id, null);
    }

    /// <summary>Hàm làm gì: tra Mã đơn vị → Id TRONG khách sạn của vai trò (repository có phạm vi — R-02-10-8, A-97). Mã không có / chỉ có ở khách sạn khác / đã Ngừng sử dụng ⇒ lỗi dòng — lọc ngay ở bước tra để «Kiểm tra» và «Nhập» cùng kết quả (như nhập sản phẩm). Tác dụng phụ: đọc CSDL.</summary>
    private async Task<(object? Value, string? Error)> ResolveUnitAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var unit = await _unitRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        return unit is { Status: true } ? (unit.Id, null) : (null, $"Mã đơn vị '{code}' không tồn tại trong khách sạn hoặc đã ngừng sử dụng");
    }

    /// <summary>
    /// Hàm làm gì: ở chế độ chạy thử (<paramref name="dryRun"/> = true) thêm kiểm trùng Mã / Tên với CSDL CỦA KHÁCH SẠN vai trò VÀ giữa các dòng trong tệp (R85 / RD-76 — <see cref="CatalogImportBase{TCommand}.WithDuplicateCheck"/> trên repository có phạm vi); chế độ ghi thật dùng mẫu thường.
    /// Tham số: <paramref name="dryRun"/> — chạy thử hay ghi thật. Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.
    /// </summary>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateServiceCommand.Code), "Mã dịch vụ", x => x.Code),
                (nameof(CreateServiceCommand.Name), "Tên dịch vụ", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <see cref="IServiceService.Create"/> (cùng guard, HotelId từ vai trò, nhật ký + CreatedDate / CreatedUser như thêm tay). Trả về: null khi ghi được, ngược lại câu lỗi của dòng. Tác dụng phụ: ghi CSDL.</summary>
    protected override async Task<string?> CreateAsync(CreateServiceCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
