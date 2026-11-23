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
/// Nhập Excel loại dịch vụ (MOD-02 · F-02-09 — PRD §5.14, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (sáu cột Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái ↔ <see cref="CreateServiceTypeCommand"/>) + <c>Create</c> của
/// <see cref="IServiceTypeService"/> — mọi guard (cắt khoảng trắng, luật chéo Bản chất ↔ Loại thanh toán, trùng Mã / Tên TRONG khách sạn, <c>HotelId</c> từ ngữ cảnh khách sạn của request, nhật ký + CreatedDate / CreatedUser) đi CÙNG MỘT đường với hộp Thêm.
/// CHỈ THÊM mới, không cập nhật bản ghi có sẵn. Tệp KHÔNG có cột khách sạn: <c>HotelId</c> của dòng nhập luôn là khách sạn của vai trò đang dùng (do repository có phạm vi đặt) — đi QUA lớp H1 nên KHÔNG đặt <c>listStandard.exclude: [import]</c>.
/// <para>Đăng ký keyed <c>"ServiceType"</c> (= tên controller) ở <c>PmsModule</c>, controller nhận bằng <c>[FromKeyedServices("ServiceType")]</c>. Quyền Edit (nhập = thêm dòng). Trần số dòng = mặc định khung (2000). Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi.</para>
/// <para>Luật chéo trường chạy ở <see cref="CreateServiceTypeCommand.Validate"/> — khung chạy <c>Validator.TryValidateObject</c> CẢ ở lượt «Kiểm tra» (dryRun) nên lỗi Loại thanh toán thiếu / thừa hiện ngay ở lượt đó. Ô Gắn phòng để <c>Required</c> vì ô trống kiểu bool bị khung quy thành «Không».</para>
/// </summary>
public sealed class ServiceTypeImportService : CatalogImportBase<CreateServiceTypeCommand>
{
    private readonly IServiceTypeService _service;
    private readonly IServiceTypeRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ loại dịch vụ (đường ghi từng dòng) và repository có phạm vi (kiểm trùng ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ loại dịch vụ — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository loại dịch vụ (có phạm vi) — để lượt «Kiểm tra» báo trùng Mã / Tên TRONG khách sạn như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ServiceTypeImportService(IExcelImportService excel, IServiceTypeService service, IServiceTypeRepository repository, ILogger<ServiceTypeImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — sáu cột Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái (trống = 1 = Sử dụng). Bản chất nhận tên enum / nhãn / số (<see cref="ImportHints.EnumChoices"/>); Gắn phòng BẮT BUỘC Có / Không;
    /// Loại thanh toán BẮT BUỘC khi Bản chất = Thanh toán và PHẢI trống khi Doanh thu. Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của loại dịch vụ.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Loại dịch vụ",
        TemplateFileName = "mau-nhap-loai-dich-vu",
        Notes =
        [
            "Mẫu nhập Loại dịch vụ — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng loại đã có của khách sạn đang làm việc (kể cả loại đang ngừng sử dụng). Tệp không có cột khách sạn: dữ liệu nhập vào khách sạn của vai trò đang dùng.",
            "Bản chất: " + ImportHints.EnumChoices(typeof(EServiceTypeNature)) + ". Gắn phòng: Có / Không (bắt buộc chọn). Loại thanh toán: bắt buộc khi Bản chất = Thanh toán (" + ImportHints.EnumChoices(typeof(EServiceTypePaymentKind)) + "), để TRỐNG khi Doanh thu. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateServiceTypeCommand.Code), Required = true, Example = "PHONG", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreateServiceTypeCommand.Name), Required = true, Example = "Phòng", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Bản chất", Property = nameof(CreateServiceTypeCommand.Nature), Required = true, Example = "Doanh thu", Note = "Doanh thu / Thanh toán (hoặc 0 / 1)", Resolver = EnumResolver<EServiceTypeNature>("Bản chất") },
            new() { Header = "Gắn phòng", Property = nameof(CreateServiceTypeCommand.RequireRoom), Required = true, Example = "Có", Note = "Có / Không (bắt buộc chọn)" },
            new() { Header = "Loại thanh toán", Property = nameof(CreateServiceTypeCommand.PaymentKind), Example = "", Note = "Chỉ khi Bản chất = Thanh toán: Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ đối tác (hoặc 0–3)", Resolver = EnumResolver<EServiceTypePaymentKind>("Loại thanh toán") },
            new() { Header = "Trạng thái", Property = nameof(CreateServiceTypeCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: dựng bộ quy đổi ô enum cho một cột — nhận SỐ, TÊN (Revenue · Payment · Deposit …) hoặc NHÃN tiếng Việt (Doanh thu · Đặt cọc · Ghi công nợ đối tác …) không phân biệt hoa thường / dấu.
    /// Vì sao KHÔNG dùng quy đổi enum mặc định của khung: <c>ExcelImportService.Convert</c> gọi <c>Enum.IsDefined(Type, int)</c> nên enum nền <c>byte</c> (cả <see cref="EServiceTypeNature"/> lẫn <see cref="EServiceTypePaymentKind"/>) bị ném <c>ArgumentException</c> khi ô là SỐ
    /// ⇒ «giá trị không hợp lệ» [GAP khung — nhận tên / nhãn vẫn đúng; cùng cách xử lý của <c>ZoneImportService.ResolveType</c>]. Tham số: <paramref name="header"/> — tiêu đề cột (cho câu báo lỗi). Trả về: bộ quy đổi cho <see cref="ImportColumn.Resolver"/>. Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TEnum">Kiểu enum của cột.</typeparam>
    /// <param name="header">Tiêu đề cột.</param>
    /// <returns>Bộ quy đổi ô → enum.</returns>
    private static Func<string, CancellationToken, Task<(object? Value, string? Error)>> EnumResolver<TEnum>(string header) where TEnum : struct, Enum
        => (raw, _) => Task.FromResult(ResolveEnum<TEnum>(header, raw));

    /// <summary>
    /// Hàm làm gì: quy đổi chữ trong ô thành giá trị enum — SỐ khớp giá trị của enum, hoặc TÊN / NHÃN <c>[Display(Name)]</c> (so sau khi bỏ dấu / hoa thường / khoảng trắng bằng <c>Fold</c> của khung).
    /// Tham số: <paramref name="header"/> — tiêu đề cột; <paramref name="raw"/> — chữ trong ô (đã cắt, KHÔNG rỗng — khung không gọi bộ quy đổi cho ô rỗng). Trả về: (giá trị, null) hoặc (null, câu báo lỗi nêu các giá trị hợp lệ). Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TEnum">Kiểu enum của cột.</typeparam>
    /// <param name="header">Tiêu đề cột.</param>
    /// <param name="raw">Chữ trong ô.</param>
    /// <returns>Giá trị đã quy đổi hoặc lỗi.</returns>
    private static (object? Value, string? Error) ResolveEnum<TEnum>(string header, string raw) where TEnum : struct, Enum
    {
        var text = raw.Trim();
        var bad = (Value: (object?)null, Error: (string?)ResponseMessages.Import.BadEnum(header, ImportHints.EnumChoices(typeof(TEnum))));
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            foreach (var value in Enum.GetValues<TEnum>())
                if (Convert.ToInt32(value, CultureInfo.InvariantCulture) == number) return (value, null);
            return bad;
        }

        var key = Fold(text);
        if (key.Length == 0) return bad;
        foreach (var value in Enum.GetValues<TEnum>())
        {
            if (Fold(value.ToString()) == key || Fold(value.ToDisplayName()) == key) return (value, null);
        }
        return bad;
    }

    /// <summary>RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo Mã / Tên trùng CSDL (CÙNG khách sạn — repository có phạm vi) và trùng giữa các dòng trong tệp, như lượt «Nhập».</summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateServiceTypeCommand.Code), "Mã loại dịch vụ", x => x.Code),
                (nameof(CreateServiceTypeCommand.Name), "Tên loại dịch vụ", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm; <c>HotelId</c> do repository có phạm vi đặt). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreateServiceTypeCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
