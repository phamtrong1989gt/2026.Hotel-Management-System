using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel đối tác (R-03-02-34 · api.yaml <c>Import</c>) trên khung lõi <see cref="CatalogImportBase{TCommand}"/>: cột Mã · Tên · Mã nhóm nguồn khách · Mã số thuế · Điện thoại · Email · Địa chỉ · Trạng thái; CHỈ THÊM mới vào khách sạn của vai trò (tệp KHÔNG có cột khách sạn), mỗi dòng ghi bằng
/// <see cref="IPartnerService.Create"/> (cùng luật với «Thêm»). Đăng ký keyed <c>"Partner"</c>. Trùng Mã (CSDL của khách sạn hoặc dòng trên của tệp) và các lỗi cứng = LỖI dòng.
/// <para>CẢNH BÁO mềm (trùng Tên / MST / Điện thoại, thiếu MST / Địa chỉ, MST không đủ 10 hoặc 13 chữ số) vẫn nhập: khung nhập KHÔNG có mức cảnh báo riêng nên bộ nhập NỐI cảnh báo vào lời nhắn của dòng hợp lệ
/// (cài lại <see cref="IImportService.ImportAsync"/>). Lượt Kiểm tra và lượt Nhập dùng CHUNG bộ giải ô và <see cref="ValidateRowAsync"/> nên cho cùng kết quả trên cùng tệp.</para>
/// </summary>
public sealed class PartnerImportService : CatalogImportBase<CreatePartnerCommand>, IImportService
{
    // RD-76-OPTOUT: trùng Mã kiểm ở ValidateRowAsync cho CẢ lượt Kiểm tra và lượt Nhập (CSDL của khách sạn + dòng HỢP LỆ phía trên). Bộ bọc WithDuplicateCheck ghi nhớ cả mã của dòng bị loại
    // vì lỗi khác (vd KHACH_LE đang Ngừng) nên lượt Kiểm tra lệch lượt Nhập (lessons #15; ca ImportConsistency).
    /// <summary>Tiền tố của phần cảnh báo trong lời nhắn của một dòng hợp lệ.</summary>
    public const string WarningPrefix = "Cảnh báo: ";

    private readonly IPartnerService _service;
    private readonly IPartnerRepository _repository;
    private readonly IPartnerGroupRepository _groupRepository;

    // ── Trạng thái của MỘT lượt nhập (đặt lại ở ImportAsync) ──
    private List<PartnerGroup>? _groups;
    private bool _loaded;
    private bool _hotelHasDefault;
    private readonly Dictionary<string, int> _codes = new(StringComparer.OrdinalIgnoreCase);     // 0 = đã có ở CSDL; > 0 = dòng của tệp
    private readonly Dictionary<string, int> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _taxCodes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _phones = new(StringComparer.Ordinal);
    private readonly Dictionary<int, string> _warnings = [];

    /// <summary>Hàm làm gì: khởi tạo bộ nhập. Tác dụng phụ: không.</summary>
    /// <param name="excel">Dịch vụ đọc Excel của lõi.</param>
    /// <param name="service">Dịch vụ đối tác (đường ghi từng dòng).</param>
    /// <param name="repository">Repository đối tác (có phạm vi) — trùng Mã, ảnh chụp để cảnh báo.</param>
    /// <param name="groupRepository">Repository nhóm nguồn khách (có phạm vi) — giải mã nhóm.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public PartnerImportService(IExcelImportService excel, IPartnerService service, IPartnerRepository repository, IPartnerGroupRepository groupRepository, ILogger<PartnerImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
        _groupRepository = groupRepository;
    }

    /// <inheritdoc />
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Đối tác",
        TemplateFileName = "mau-nhap-doi-tac",
        Notes =
        [
            "Mẫu nhập Đối tác — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã không được trùng đối tác đã có của khách sạn (kể cả đang ngừng sử dụng). Đối tác được thêm vào khách sạn đang làm việc.",
            "Mã nhóm nguồn khách: nhóm đang Sử dụng của khách sạn. Trạng thái: 1 = Sử dụng, 0 = Không sử dụng; bỏ trống = 1. Nên định dạng ô Mã số thuế và Điện thoại là Văn bản (Text) để không mất số 0 đầu.",
            "Trùng tên / mã số thuế / điện thoại hoặc thiếu mã số thuế / địa chỉ chỉ cảnh báo, dòng vẫn được nhập.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreatePartnerCommand.Code), Required = true, Example = "DL01", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreatePartnerCommand.Name), Required = true, Example = "Công ty ABC", Note = "Tối đa 200 ký tự" },
            new() { Header = "Mã nhóm nguồn khách", Property = nameof(CreatePartnerCommand.PartnerGroupId), Required = true, Example = "DAI_LY", Note = "Mã nhóm đang Sử dụng", Resolver = ResolveGroupAsync },
            new() { Header = "Mã số thuế", Property = nameof(CreatePartnerCommand.TaxCode), Example = "0101234567", Note = "Tối đa 20 ký tự" },
            new() { Header = "Điện thoại", Property = nameof(CreatePartnerCommand.Phone), Example = "0901234567", Note = "Tối đa 20 ký tự" },
            new() { Header = "Email", Property = nameof(CreatePartnerCommand.Email), Example = "lienhe@congty.vn", Note = "Tối đa 100 ký tự" },
            new() { Header = "Địa chỉ", Property = nameof(CreatePartnerCommand.Address), Example = "1 Lê Lợi, Hà Nội", Note = "Tối đa 200 ký tự" },
            new() { Header = "Trạng thái", Property = nameof(CreatePartnerCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: nhập tệp (kiểm tra hoặc ghi) rồi nối cảnh báo mềm vào lời nhắn của các dòng hợp lệ (R-03-02-34). Cài lại <see cref="IImportService.ImportAsync"/> trên lớp nền (lớp nền không cho ghi đè). Tham số: <paramref name="xlsx"/> — tệp; <paramref name="dryRun"/> — true = chỉ kiểm tra; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả theo số dòng. Tác dụng phụ: lượt ghi thêm đối tác qua <c>Create</c>.
    /// </summary>
    /// <param name="xlsx">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập.</returns>
    public new async Task<APIResponse<ImportResultDTO>> ImportAsync(Stream xlsx, bool dryRun, CancellationToken ct = default)
    {
        ResetRun();
        var response = await base.ImportAsync(xlsx, dryRun, ct);
        foreach (var row in response.Data?.Rows ?? [])
            if (row.Ok && _warnings.TryGetValue(row.Row, out var warning))
                row.Message = $"{row.Message}. {WarningPrefix}{warning}";
        return response;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chạy ở CẢ hai lượt: email đúng dạng (R-03-02-12) → trùng Mã với CSDL của khách sạn hoặc dòng HỢP LỆ phía trên (R-03-02-5) → mã mặc định KHACH_LE khi khách sạn chưa có đối tác mặc định phải Sử dụng (R-03-02-24) → gom cảnh báo mềm so với CSDL (ảnh chụp ĐẦU lượt) và các dòng hợp lệ phía trên (R-03-02-8/13/34).
    /// </remarks>
    protected override async Task<string?> ValidateRowAsync(CreatePartnerCommand command, ImportRowContext row, CancellationToken ct)
    {
        await LoadSnapshotAsync(ct);

        // [Guard] Lỗi cứng giống «Thêm» để lượt Kiểm tra báo y như lượt Nhập.
        if (!PartnerRules.IsEmailAcceptable(command.Email))
            return PartnerRules.EmailInvalidMessage;
        if (_codes.TryGetValue(command.Code, out var codeRow))
            return codeRow == 0 ? PartnerRules.DuplicateCodeMessage : $"{PartnerRules.DuplicateCodeMessage} (trùng dòng {codeRow} trong tệp)";
        var isDefault = !_hotelHasDefault && PartnerRules.IsDefaultCode(command.Code);
        if (isDefault && !command.Status)
            return PartnerRules.DefaultCannotDeactivateMessage;

        var warnings = new List<string>();
        Similar(_names, command.Name, "tên");
        Similar(_taxCodes, command.TaxCode, "mã số thuế");
        Similar(_phones, command.Phone, "điện thoại");
        if (!isDefault)
        {
            if (command.TaxCode == null) warnings.Add("thiếu mã số thuế (sẽ phải nhập tay khi lập hoá đơn)");
            if (command.Address == null) warnings.Add("thiếu địa chỉ (sẽ phải nhập tay khi lập hoá đơn)");
            if (command.TaxCode != null && !HotelRules.IsPlausibleTaxCode(command.TaxCode)) warnings.Add("mã số thuế không đủ 10 hoặc 13 chữ số");
        }
        if (warnings.Count > 0)
            _warnings[row.Row] = string.Join("; ", warnings);

        _codes.TryAdd(command.Code, row.Row);
        _names.TryAdd(command.Name, row.Row);
        if (command.TaxCode != null) _taxCodes.TryAdd(command.TaxCode, row.Row);
        if (command.Phone != null) _phones.TryAdd(command.Phone, row.Row);
        return null;

        void Similar(Dictionary<string, int> seen, string? value, string label)
        {
            if (value != null && seen.TryGetValue(value, out var at))
                warnings.Add(at == 0 ? $"trùng {label} với đối tác đã có" : $"trùng {label} với dòng {at} trong tệp");
        }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cảnh báo trùng mềm đã được báo ở lời nhắn dòng nên ghi với <c>ConfirmWarnings = true</c> (nhập không dừng vì cảnh báo — R-03-02-34).</remarks>
    protected override async Task<string?> CreateAsync(CreatePartnerCommand command, CancellationToken ct)
    {
        command.ConfirmWarnings = true;
        return Outcome(await _service.Create(command, ct));
    }

    /// <summary>Hàm làm gì: bộ giải cột «Mã nhóm nguồn khách» → Id; nhóm phải thuộc khách sạn của vai trò và đang Sử dụng (R-03-02-3). Bảng nhóm nạp MỘT lần mỗi lượt.</summary>
    /// <param name="raw">Giá trị ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Id nhóm, lỗi).</returns>
    private async Task<(object? Value, string? Error)> ResolveGroupAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        _groups ??= await _groupRepository.GetAllAsync(ct);
        var group = _groups.FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));
        if (group == null)
            return (null, $"Mã nhóm nguồn khách '{code}' không tồn tại trong khách sạn");
        return group.Status ? (group.Id, null) : (null, $"Nhóm nguồn khách '{code}' đã ngừng sử dụng");
    }

    /// <summary>Hàm làm gì: chụp MỘT lần các giá trị dùng để so của đối tác đang có (của khách sạn vai trò, kể cả Ngừng sử dụng) — TRƯỚC dòng ghi đầu tiên.</summary>
    private async Task LoadSnapshotAsync(CancellationToken ct)
    {
        if (_loaded) return;
        var rows = await _repository.SearchAsync(select: x => new { x.Code, x.Name, x.TaxCode, x.Phone, x.IsDefault }, cancellationToken: ct);
        foreach (var x in rows)
        {
            _codes[x.Code] = 0;
            _names[x.Name] = 0;
            if (PartnerRules.Clean(x.TaxCode) is { } tax) _taxCodes[tax] = 0;
            if (PartnerRules.Clean(x.Phone) is { } phone) _phones[phone] = 0;
            _hotelHasDefault |= x.IsDefault;
        }
        _loaded = true;
    }

    /// <summary>Hàm làm gì: đặt lại trạng thái của lượt nhập.</summary>
    private void ResetRun()
    {
        _groups = null;
        _loaded = false;
        _hotelHasDefault = false;
        _codes.Clear();
        _names.Clear();
        _taxCodes.Clear();
        _phones.Clear();
        _warnings.Clear();
    }
}
