using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel nhóm đối tác (F-03-01 · api.yaml <c>Import</c>) trên khung lõi <see cref="CatalogImportBase{TCommand}"/>: bốn cột Mã · Tên · Nhóm OTA · Trạng thái; CHỈ THÊM mới, mỗi dòng ghi bằng <see cref="IPartnerGroupService.Create"/> (cùng guard, cùng nhật ký, <c>HotelId</c> = khách sạn của vai trò — tệp KHÔNG có cột khách sạn).
/// Đăng ký keyed <c>"PartnerGroup"</c> (= tên controller) ở <c>PmsModule</c>. Lượt kiểm tra (<c>dryRun</c>) báo trùng Mã / Tên với CSDL CỦA KHÁCH SẠN vai trò (kể cả nhóm Ngừng sử dụng) VÀ giữa các dòng trong tệp qua repository CÓ PHẠM VI (R85, R-03-01-5/6/8).
/// </summary>
public sealed class PartnerGroupImportService : CatalogImportBase<CreatePartnerGroupCommand>
{
    private readonly IPartnerGroupService _service;
    private readonly IPartnerGroupRepository _repository;

    /// <summary>Hàm làm gì: khởi tạo bộ nhập. Tham số: <paramref name="excel"/> — dịch vụ đọc Excel của lõi; <paramref name="service"/> — dịch vụ nhóm (đường ghi từng dòng); <paramref name="repository"/> — repository có phạm vi (kiểm trùng); <paramref name="logger"/> — log kỹ thuật. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="excel">Dịch vụ đọc Excel của lõi.</param>
    /// <param name="service">Dịch vụ nhóm đối tác.</param>
    /// <param name="repository">Repository nhóm đối tác (có phạm vi khách sạn).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public PartnerGroupImportService(IExcelImportService excel, IPartnerGroupService service, IPartnerGroupRepository repository, ILogger<PartnerGroupImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>Hàm làm gì: khai báo mẫu nhập — tên trang tính, ghi chú, bốn cột (Mã, Tên bắt buộc; Nhóm OTA trống = 0; Trạng thái trống = 1). Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.</summary>
    /// <returns>Khai báo mẫu nhập.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Nhóm đối tác",
        TemplateFileName = "mau-nhap-nhom-doi-tac",
        Notes =
        [
            "Mẫu nhập Nhóm đối tác — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng nhóm đã có của khách sạn (kể cả nhóm đang ngừng sử dụng). Nhóm được thêm vào khách sạn đang làm việc.",
            "Nhóm OTA: 1 = nhóm OTA, 0 = không; bỏ trống = 0. Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreatePartnerGroupCommand.Code), Required = true, Example = "OTA", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreatePartnerGroupCommand.Name), Required = true, Example = "Khách đặt qua OTA", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Nhóm OTA", Property = nameof(CreatePartnerGroupCommand.IsOta), Example = "1", Note = "1/0 · trống = 0", DefaultValue = "0" },
            new() { Header = "Trạng thái", Property = nameof(CreatePartnerGroupCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: dựng mẫu nhập cho từng lượt — lượt Kiểm tra (<paramref name="dryRun"/> = true) bật kiểm trùng Mã và Tên với CSDL qua repository CÓ PHẠM VI (R85); lượt ghi dùng mẫu thường (trùng đã bị <c>Create</c> chặn từng dòng).
    /// Tham số: <paramref name="dryRun"/> — true = chỉ kiểm tra. Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="dryRun">true = lượt kiểm tra.</param>
    /// <returns>Khai báo mẫu nhập cho lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreatePartnerGroupCommand.Code), "Mã nhóm đối tác", x => x.Code),
                (nameof(CreatePartnerGroupCommand.Name), "Tên nhóm đối tác", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ bằng <see cref="IPartnerGroupService.Create"/>. Tham số: <paramref name="command"/> — lệnh thêm dựng từ dòng tệp; <paramref name="ct"/> — token huỷ. Trả về: null khi thành công, ngược lại câu lỗi của dòng. Tác dụng phụ: ghi CSDL + nhật ký (qua Create).</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng tệp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Câu lỗi của dòng hoặc null.</returns>
    protected override async Task<string?> CreateAsync(CreatePartnerGroupCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
