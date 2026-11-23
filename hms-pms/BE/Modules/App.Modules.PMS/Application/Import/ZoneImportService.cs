using System.Globalization;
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
/// Nhập Excel khu vực (MOD-02 · F-02-02 — api.yaml <c>Import</c>, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (bốn cột Mã · Tên · Loại · Trạng thái ↔ <see cref="CreateZoneCommand"/>) + <c>Create</c> của
/// <see cref="IZoneService"/> — mọi guard (cắt khoảng trắng, miền Loại, trùng Mã / Tên TRONG khách sạn, nhật ký + CreatedDate / CreatedUser) đi CÙNG MỘT đường với hộp Thêm. CHỈ THÊM mới, không cập nhật bản ghi có sẵn.
/// <para><b>Đi qua H1 (phạm vi khách sạn):</b> tệp KHÔNG có cột khách sạn; mỗi dòng ghi bằng <c>IZoneService.Create</c> ⇒ <c>HotelScopedRepository.AddAsync</c> gán <c>HotelId</c> từ vai trò (A-83); lượt «Kiểm tra» kiểm trùng bằng <see cref="IZoneRepository"/> CÓ PHẠM VI ⇒ so trong khách sạn đang làm việc.
/// Test <c>Modules.Zone/ZoneImportScopeTests</c> khoá điều này (không cần chế đường ghi ngoài H1).</para>
/// Đăng ký keyed <c>"Zone"</c> (= tên controller) ở <c>PmsModule</c>, controller nhận bằng <c>[FromKeyedServices("Zone")]</c>. Quyền Edit (nhập = thêm dòng; khung không có quyền Import riêng — DEVIATION D4). Trần số dòng = mặc định khung (2000).
/// Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi.
/// </summary>
public sealed class ZoneImportService : CatalogImportBase<CreateZoneCommand>
{
    private readonly IZoneService _service;
    private readonly IZoneRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ khu vực (đường ghi từng dòng) và repository có phạm vi (kiểm trùng ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ khu vực — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository khu vực (có phạm vi khách sạn) — để lượt «Kiểm tra» báo trùng Mã / Tên như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ZoneImportService(IExcelImportService excel, IZoneService service, IZoneRepository repository, ILogger<ZoneImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — bốn cột Mã · Tên · Loại (trống = 3 = Khác) · Trạng thái (trống = 1 = Sử dụng). Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của khu vực.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Khu vực",
        TemplateFileName = "mau-nhap-khu-vuc",
        Notes =
        [
            "Mẫu nhập Khu vực — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng khu vực đã có của khách sạn (kể cả khu vực đang ngừng sử dụng). Khu vực được thêm vào khách sạn đang làm việc.",
            "Loại: " + ImportHints.EnumChoices(typeof(EZoneType)) + " — nhập tên, nhãn hoặc số 0–3; bỏ trống = Khác. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateZoneCommand.Code), Required = true, Example = "KV01", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreateZoneCommand.Name), Required = true, Example = "Khu phòng nghỉ A", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Loại", Property = nameof(CreateZoneCommand.Type), Example = "Hotel", Note = "Hotel / Kitchen / SPA / Other hoặc 0–3 · trống = Khác", DefaultValue = "3", Resolver = ResolveType },
            new() { Header = "Trạng thái", Property = nameof(CreateZoneCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: quy đổi ô Loại thành <see cref="EZoneType"/> — nhận SỐ 0–3, TÊN (Hotel · Kitchen · SPA · Other) hoặc NHÃN (Khu phòng nghỉ · Bếp · SPA · Khác) không phân biệt hoa thường / dấu (PRD 5.13).
    /// Vì sao KHÔNG dùng quy đổi enum mặc định của khung: <c>ExcelImportService.Convert</c> gọi <c>Enum.IsDefined(Type, int)</c> nên enum nền <c>byte</c> (như <see cref="EZoneType"/>) bị ném <c>ArgumentException</c> khi ô là SỐ ⇒ «giá trị không hợp lệ» (kể cả giá trị mặc định "3" khi ô trống) [GAP khung — nhận tên / nhãn vẫn đúng]. Tham số: <paramref name="raw"/> — chữ trong ô (hoặc giá trị mặc định khi ô trống); <paramref name="ct"/> — token huỷ.
    /// Trả về: (loại, null) hoặc (null, câu báo lỗi nêu các giá trị hợp lệ). Tác dụng phụ: không.
    /// </summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại đã quy đổi hoặc lỗi.</returns>
    private static Task<(object? Value, string? Error)> ResolveType(string raw, CancellationToken ct)
    {
        var text = raw.Trim();
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return Task.FromResult<(object?, string?)>(number is >= 0 and <= byte.MaxValue && Enum.IsDefined(typeof(EZoneType), (byte)number) ? ((EZoneType)(byte)number, null) : (null, BadType()));

        var key = Fold(text);
        foreach (var type in Enum.GetValues<EZoneType>())
        {
            if (key.Length > 0 && (Fold(type.ToString()) == key || Fold(type.ToDisplayName()) == key))   // nhãn [Display] lấy bằng ToDisplayName của lõi
                return Task.FromResult<(object?, string?)>((type, null));
        }
        return Task.FromResult<(object?, string?)>((null, BadType()));
    }

    /// <summary>Hàm làm gì: câu báo ô Loại không hợp lệ, nêu các giá trị nhận được (R-02-02-7, TYPE_INVALID). Trả về: câu báo.</summary>
    /// <returns>Câu báo lỗi dòng.</returns>
    private static string BadType() => ResponseMessages.Import.BadEnum("Loại", ImportHints.EnumChoices(typeof(EZoneType)));

    /// <summary>RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo Mã / Tên trùng CSDL (TRONG khách sạn của vai trò — repository có phạm vi) và trùng giữa các dòng trong tệp, như lượt «Nhập».</summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateZoneCommand.Code), "Mã khu vực", x => x.Code),
                (nameof(CreateZoneCommand.Name), "Tên khu vực", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm; <c>HotelId</c> từ vai trò). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreateZoneCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
