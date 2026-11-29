using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel loại khiếu nại (MOD-01 · F-01-06 — R-01-06-17, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (ba cột Mã · Tên · Trạng thái ↔ <see cref="CreateComplaintCategoryCommand"/>) + <c>Create</c> của
/// <see cref="IComplaintCategoryService"/> — mọi guard (cắt khoảng trắng, tập ký tự Mã, trùng Mã / Tên với CSDL, nhật ký + CreatedDate / CreatedUser) đi CÙNG MỘT đường với hộp Thêm (api.yaml <c>Import</c>). CHỈ THÊM mới vào khách sạn của vai trò (tệp không có cột khách sạn; kiểm trùng qua repository có phạm vi nên chỉ trong khách sạn đó — R-01-06-17, A-97), không cập nhật bản ghi có sẵn.
/// <para>Đăng ký keyed <c>"ComplaintCategory"</c> (= tên controller) ở <c>PmsModule</c>, controller nhận bằng <c>[FromKeyedServices("ComplaintCategory")]</c>. Quyền Edit (nhập = thêm dòng). Trần số dòng = mặc định khung (2000). Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi (Q4 mặc định (A-81), chờ dev xác nhận).</para>
/// </summary>
public sealed class ComplaintCategoryImportService : CatalogImportBase<CreateComplaintCategoryCommand>
{
    private readonly IComplaintCategoryService _service;
    private readonly IComplaintCategoryRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ loại khiếu nại (đường ghi từng dòng) và repository (kiểm trùng ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ loại khiếu nại — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository loại khiếu nại — để lượt «Kiểm tra» báo trùng Mã / Tên như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ComplaintCategoryImportService(IExcelImportService excel, IComplaintCategoryService service, IComplaintCategoryRepository repository, ILogger<ComplaintCategoryImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — ba cột Mã · Tên · Trạng thái (trống = 1 = Sử dụng). Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của loại khiếu nại.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Loại khiếu nại",
        TemplateFileName = "mau-nhap-loai-khieu-nai",
        Notes =
        [
            "Mẫu nhập Loại khiếu nại — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng dòng đã có (kể cả loại đang ngừng sử dụng).",
            "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateComplaintCategoryCommand.Code), Required = true, Example = "THAI_DO_NHAN_VIEN", Note = "Tối đa 50 ký tự, duy nhất" },
            new() { Header = "Tên", Property = nameof(CreateComplaintCategoryCommand.Name), Required = true, Example = "Thái độ nhân viên", Note = "Tối đa 200 ký tự, duy nhất" },
            new() { Header = "Trạng thái", Property = nameof(CreateComplaintCategoryCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo Mã / Tên trùng CSDL và trùng giữa các dòng trong tệp, như lượt «Nhập».</summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateComplaintCategoryCommand.Code), "Mã loại khiếu nại", x => x.Code),
                (nameof(CreateComplaintCategoryCommand.Name), "Tên loại khiếu nại", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreateComplaintCategoryCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
