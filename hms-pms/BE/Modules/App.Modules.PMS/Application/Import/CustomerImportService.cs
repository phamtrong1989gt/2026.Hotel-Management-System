using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel khách (R-03-03-63 · api.yaml <c>Import</c>) trên khung lõi <see cref="CatalogImportBase{TCommand}"/>: chỉ THÊM mới vào khách sạn của vai trò, MỖI dòng ghi bằng đúng đường <see cref="ICustomerService.CreateCustomer"/>
/// (không có «Vẫn tạo mới», không nhập đồng ý). Đăng ký keyed <c>"Customer"</c>. Dòng trùng số giấy tờ hoặc điện thoại (chuẩn hoá) với khách đã có HOẶC với dòng hợp lệ phía trên trong tệp = LỖI dòng.
/// <para>Lượt Kiểm tra và lượt Nhập dùng CHUNG bộ giải ô và <see cref="ValidateRowAsync"/> nên cho cùng kết quả trên cùng tệp (lessons #15). Lời nhắn dòng KHÔNG chứa số giấy tờ / điện thoại / email.</para>
/// </summary>
public sealed class CustomerImportService : CatalogImportBase<CreateCustomerCommand>, IImportService
{
    // RD-76-OPTOUT: trùng theo hai cột CHUẨN HOÁ (số giấy tờ, điện thoại) trong khách sạn, không phải cột duy nhất — kiểm ở ValidateRowAsync cho CẢ hai lượt (CSDL + dòng hợp lệ phía trên).

    /// <summary>Câu từ chối ô kiểu SỐ ở cột chữ số (mất số 0 đầu) [AI-PROPOSED].</summary>
    public const string NumericCellMessage = "hãy định dạng ô kiểu Văn bản (Text) để giữ nguyên chữ số";

    /// <summary>Câu lỗi trùng với khách đã có.</summary>
    public const string ExistingDuplicateMessage = "Trùng số giấy tờ hoặc điện thoại với khách đã có; nếu vẫn muốn tạo, hãy thêm bằng hộp Thêm khách";

    private readonly ICustomerService _service;
    private readonly ICustomerRepository _repository;
    private readonly CustomerInputValidator _validator;
    private readonly INationalityRepository _nationalities;
    private readonly IGuestClassRepository _guestClasses;

    // ── Trạng thái của MỘT lượt nhập (đặt lại ở ImportAsync) ──
    private readonly Dictionary<string, int> _cards = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _phones = new(StringComparer.Ordinal);

    /// <summary>Hàm làm gì: khởi tạo bộ nhập. Tác dụng phụ: không.</summary>
    /// <param name="excel">Dịch vụ đọc Excel của lõi.</param>
    /// <param name="service">Dịch vụ khách (đường ghi từng dòng).</param>
    /// <param name="repository">Repository khách (có phạm vi) — so trùng.</param>
    /// <param name="validator">Bộ kiểm hồ sơ dùng chung.</param>
    /// <param name="nationalities">Danh mục quốc tịch.</param>
    /// <param name="guestClasses">Danh mục hạng khách.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public CustomerImportService(
        IExcelImportService excel,
        ICustomerService service,
        ICustomerRepository repository,
        CustomerInputValidator validator,
        INationalityRepository nationalities,
        IGuestClassRepository guestClasses,
        ILogger<CustomerImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
        _validator = validator;
        _nationalities = nationalities;
        _guestClasses = guestClasses;
    }

    /// <inheritdoc />
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Khách hàng",
        TemplateFileName = "mau-nhap-khach-hang",
        Notes =
        [
            "Mẫu nhập Khách hàng — giữ nguyên dòng tiêu đề; cột (*) bắt buộc. Khách được thêm mới vào khách sạn đang mở; dòng trùng số giấy tờ hoặc điện thoại bị báo lỗi.",
            "Định dạng ô Số giấy tờ và Điện thoại là Văn bản (Text) trước khi gõ để giữ số 0 đầu. Có Số giấy tờ thì phải có Loại giấy tờ.",
            "Không nhập đồng ý nhận thông báo (bật ở hộp Đồng ý nhận thông báo).",
        ],
        Columns =
        [
            new() { Header = "Họ tên", Property = nameof(CreateCustomerCommand.FullName), Required = true, Example = "Nguyễn Văn A", Note = "Tối đa 100 ký tự" },
            new() { Header = "Giới tính", Property = nameof(CreateCustomerCommand.Sex), Required = true, Example = "Nam", Note = ImportHints.EnumChoices(typeof(ESex)) },
            new() { Header = "Quốc tịch", Property = nameof(CreateCustomerCommand.NationalityId), Required = true, Example = "Việt Nam", Note = "Mã hoặc tên quốc tịch đang Sử dụng",
                Resolver = Lookup("Quốc tịch", ct => _nationalities.GetAllAsync(x => x.Status, ct), x => x.Id, x => x.Name, x => x.Code) },
            new() { Header = "Loại giấy tờ", Property = nameof(CreateCustomerCommand.IdentificationType), Example = "Căn cước công dân", Note = ImportHints.EnumChoices(typeof(EIdentificationType)) },
            new() { Header = "Số giấy tờ", Property = nameof(CreateCustomerCommand.IdentificationCard), Example = "079123456789", Note = "Ô Văn bản; tối đa 50 ký tự", CellResolver = ReadDigitsAsync("Số giấy tờ") },
            new() { Header = "Điện thoại", Property = nameof(CreateCustomerCommand.Phone), Example = "0901000111", Note = "Ô Văn bản; tối đa 20 ký tự", CellResolver = ReadDigitsAsync("Điện thoại") },
            new() { Header = "Email", Property = nameof(CreateCustomerCommand.Email), Example = "khach@vidu.vn", Note = "Tối đa 100 ký tự" },
            new() { Header = "Địa chỉ", Property = nameof(CreateCustomerCommand.Address), Example = "1 Lê Lợi, Hà Nội", Note = "Tối đa 200 ký tự" },
            new() { Header = "Ngày sinh", Property = nameof(CreateCustomerCommand.Birthday), Example = "20/11/1990", Note = "dd/MM/yyyy" },
            new() { Header = "Hạng khách", Property = nameof(CreateCustomerCommand.GuestClassId), Example = "VIP", Note = "Mã hoặc tên hạng khách đang Sử dụng của khách sạn đang mở",
                // Repository có phạm vi ⇒ chỉ khớp hạng của khách sạn đang mở: cùng Mã / Tên ở khách sạn khác không bị nhận nhầm (R-03-03-16/63).
                Resolver = Lookup("Hạng khách", ct => _guestClasses.GetAllAsync(x => x.Status, ct), x => x.Id, x => x.Name, x => x.Code) },
            new() { Header = "Ghi chú", Property = nameof(CreateCustomerCommand.Note), Example = "Thích tầng cao", Note = "Tối đa 2000 ký tự" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: nhập tệp (kiểm tra hoặc ghi) với trạng thái trùng của RIÊNG lượt này. Cài lại <see cref="IImportService.ImportAsync"/> trên lớp nền.
    /// Trả về: kết quả theo số dòng. Tác dụng phụ: lượt ghi thêm khách qua <c>CreateCustomer</c>.
    /// </summary>
    /// <param name="xlsx">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập.</returns>
    public new async Task<APIResponse<ImportResultDTO>> ImportAsync(Stream xlsx, bool dryRun, CancellationToken ct = default)
    {
        _cards.Clear();
        _phones.Clear();
        return await base.ImportAsync(xlsx, dryRun, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chạy ở CẢ hai lượt: luật của thao tác Thêm (giá trị + danh mục đang Sử dụng) → trùng với dòng hợp lệ phía trên → trùng với khách đang có (chưa ẩn danh / gộp). Trong tệp, dòng ĐẦU được giữ, dòng sau lỗi [AI-PROPOSED].
    /// </remarks>
    protected override async Task<string?> ValidateRowAsync(CreateCustomerCommand command, ImportRowContext row, CancellationToken ct)
    {
        var invalid = CustomerInputValidator.ValidateValues(command)
            ?? await _validator.ValidateReferencesAsync(command, existing: null, requireActive: true, ct);
        if (invalid is { } bad)
            return bad.Message;

        var card = command.IdentificationCard;
        var phone = CustomerRules.NormalizePhone(command.Phone);
        if (card != null && _cards.TryGetValue(card, out var cardRow))
            return $"Trùng số giấy tờ với dòng {cardRow} trong tệp";
        if (phone != null && _phones.TryGetValue(phone, out var phoneRow))
            return $"Trùng điện thoại với dòng {phoneRow} trong tệp";
        if (CustomerQueries.Duplicates(card, phone) is { } predicate && await _repository.AnyAsync(predicate, ct))
            return ExistingDuplicateMessage;

        if (card != null) _cards.TryAdd(card, row.Row);
        if (phone != null) _phones.TryAdd(phone, row.Row);
        return null;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Không đặt <c>ConfirmWarnings</c>: trùng (kể cả mức «Vẫn tạo mới» của form) bị đường Thêm từ chối (R-03-03-63).</remarks>
    protected override async Task<string?> CreateAsync(CreateCustomerCommand command, CancellationToken ct)
    {
        command.ConfirmWarnings = null;
        command.AllowNotification = false;
        return Outcome(await _service.CreateCustomer(command, ct));
    }

    /// <summary>Hàm làm gì: bộ đọc ô cho cột chữ số — ô kiểu SỐ / ngày bị từ chối vì Excel đã cắt số 0 đầu hoặc đổi sang dạng mũ; ô chữ giữ nguyên văn.</summary>
    private static Func<ImportCell, CancellationToken, Task<(object? Value, string? Error)>> ReadDigitsAsync(string header)
        => (cell, _) => Task.FromResult(cell.Value is null or string
            ? ((object?)cell.Text, (string?)null)
            : (null, $"{header}: {NumericCellMessage}"));
}
