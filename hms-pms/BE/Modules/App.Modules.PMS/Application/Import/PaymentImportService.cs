using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel hình thức thanh toán (MOD-01 · F-01-07 — R-01-07-20, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (ba cột Mã · Tên · Trạng thái ↔ <see cref="CreatePaymentCommand"/>) + <c>Create</c> của
/// <see cref="IPaymentService"/> — mọi guard (cắt khoảng trắng, tập ký tự Mã, trùng Mã / Tên với CSDL, nhật ký + CreatedDate / CreatedUser) đi CÙNG MỘT đường với hộp Thêm (api.yaml <c>Import</c>). CHỈ THÊM mới vào khách sạn của vai trò (tệp không có cột khách sạn; kiểm trùng qua repository có phạm vi nên chỉ trong khách sạn đó — R-01-07-20, A-97), không cập nhật bản ghi có sẵn.
/// <para>Đăng ký keyed <c>"PaymentMethod"</c> (= tên CONTROLLER, như <c>"Users"</c> ở lõi Identity và <c>"Department"</c> ở lõi Category — không theo tên entity <c>Payment</c>) ở <c>PmsModule</c>; controller nhận bằng <c>[FromKeyedServices("PaymentMethod")]</c> [AI-PROPOSED — GAP G2].
/// Quyền Edit (nhập = thêm dòng). Trần số dòng = mặc định khung (2000). Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi (Q3: mặc định (A-81), chờ dev xác nhận).</para>
/// </summary>
public sealed class PaymentImportService : CatalogImportBase<CreatePaymentCommand>
{
    private readonly IPaymentService _service;
    private readonly IPaymentRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ hình thức thanh toán (đường ghi từng dòng) và repository (kiểm trùng ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ hình thức thanh toán — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository hình thức thanh toán — để lượt «Kiểm tra» báo trùng Mã / Tên như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public PaymentImportService(IExcelImportService excel, IPaymentService service, IPaymentRepository repository, ILogger<PaymentImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — ba cột Mã · Tên · Trạng thái (trống = 1 = Sử dụng). Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của hình thức thanh toán.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Hình thức thanh toán",
        TemplateFileName = "mau-nhap-hinh-thuc-thanh-toan",
        Notes =
        [
            "Mẫu nhập Hình thức thanh toán — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng dòng đã có của khách sạn đang mở (kể cả hình thức đang ngừng sử dụng).",
            "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreatePaymentCommand.Code), Required = true, Example = "VI_DIEN_TU", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreatePaymentCommand.Name), Required = true, Example = "Ví điện tử", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Trạng thái", Property = nameof(CreatePaymentCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo Mã / Tên trùng CSDL và trùng giữa các dòng trong tệp, như lượt «Nhập».</summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreatePaymentCommand.Code), "Mã hình thức thanh toán", x => x.Code),
                (nameof(CreatePaymentCommand.Name), "Tên hình thức thanh toán", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreatePaymentCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
