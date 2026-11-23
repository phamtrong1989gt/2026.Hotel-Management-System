using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel loại phòng (MOD-02 · F-02-04 — api.yaml <c>Import</c>, A1-31) qua khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>: MỘT spec (năm cột Mã · Tên · Sức chứa · Thứ tự · Trạng thái ↔ <see cref="CreateRoomTypeCommand"/>) + <c>Create</c> của
/// <see cref="IRoomTypeService"/> — mọi guard (miền Sức chứa 1..20 / Thứ tự 0..9999, trùng Mã / Tên TRONG khách sạn, nhật ký + CreatedDate / CreatedUser; việc cắt khoảng trắng đầu / cuối của Mã, Tên làm ở setter của lệnh) đi CÙNG MỘT đường với hộp Thêm. CHỈ THÊM mới, không cập nhật bản ghi có sẵn.
/// <para><b>Đi qua H1 (phạm vi khách sạn):</b> tệp KHÔNG có cột khách sạn; mỗi dòng ghi bằng <c>IRoomTypeService.Create</c> ⇒ <c>HotelScopedRepository.AddAsync</c> gán <c>HotelId</c> từ vai trò (A-83); lượt «Kiểm tra» kiểm trùng bằng <see cref="IRoomTypeRepository"/> CÓ PHẠM VI ⇒ so trong khách sạn đang làm việc.
/// Test <c>Modules.RoomType/RoomTypeImportScopeTests</c> khoá điều này (không cần chế đường ghi ngoài H1; prep-prompt quyết định 2).</para>
/// <para>Thứ tự (<c>Order</c>) BẮT BUỘC trong tệp, KHÔNG có giá trị mặc định (R-02-04-9 «không tự điền lại»); Sức chứa trống = 2 (<c>DefaultValue "2"</c> — [AI-PROPOSED: prep-prompt điểm 3; chờ coder chốt nghiệp vụ]); Trạng thái trống = 1 = Sử dụng.</para>
/// Đăng ký keyed <c>"RoomType"</c> (= tên controller) ở <c>PmsModule</c>, controller nhận bằng <c>[FromKeyedServices("RoomType")]</c>. Quyền Edit (nhập = thêm dòng; khung không có quyền Import riêng — DEVIATION D4 như #3). Trần số dòng = mặc định khung (2000).
/// Khung nhập từng dòng hợp lệ khi <c>dryRun = false</c>, bỏ qua dòng lỗi.
/// </summary>
public sealed class RoomTypeImportService : CatalogImportBase<CreateRoomTypeCommand>
{
    private readonly IRoomTypeService _service;
    private readonly IRoomTypeRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập với dịch vụ Excel của lõi, dịch vụ loại phòng (đường ghi từng dòng) và repository có phạm vi (kiểm trùng ở lượt mô phỏng). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Dịch vụ đọc / ghi Excel nhập của lõi.</param>
    /// <param name="service">Dịch vụ loại phòng — <c>Create</c> là đường ghi mỗi dòng.</param>
    /// <param name="repository">Repository loại phòng (có phạm vi khách sạn) — để lượt «Kiểm tra» báo trùng Mã / Tên như lượt «Nhập» (RD-76 / R85).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public RoomTypeImportService(IExcelImportService excel, IRoomTypeService service, IRoomTypeRepository repository, ILogger<RoomTypeImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>
    /// Hàm làm gì: khai mẫu nhập — năm cột Mã · Tên · Sức chứa (trống = 2) · Thứ tự (BẮT BUỘC) · Trạng thái (trống = 1 = Sử dụng). Trả về: spec dùng cho cả tệp mẫu lẫn đọc tệp. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Spec nhập của loại phòng.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Loại phòng",
        TemplateFileName = "mau-nhap-loai-phong",
        Notes =
        [
            "Mẫu nhập Loại phòng — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; mã và tên không được trùng loại phòng đã có của khách sạn (kể cả loại phòng đang ngừng sử dụng). Loại phòng được thêm vào khách sạn đang làm việc.",
            "Sức chứa: số nguyên 1–20, bỏ trống = 2. Thứ tự: số nguyên 0–9999, BẮT BUỘC (không tự điền). Trạng thái: 1 = Sử dụng, 0 = Ngừng sử dụng; bỏ trống = 1.",
        ],
        Columns =
        [
            new() { Header = "Mã", Property = nameof(CreateRoomTypeCommand.Code), Required = true, Example = "STD", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Tên", Property = nameof(CreateRoomTypeCommand.Name), Required = true, Example = "Phòng tiêu chuẩn", Note = "Tối đa 200 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Sức chứa", Property = nameof(CreateRoomTypeCommand.GuestNumber), Example = "2", Note = "Số nguyên 1–20 · trống = 2", DefaultValue = "2" },
            new() { Header = "Thứ tự", Property = nameof(CreateRoomTypeCommand.Order), Required = true, Example = "1", Note = "Số nguyên 0–9999, bắt buộc" },
            new() { Header = "Trạng thái", Property = nameof(CreateRoomTypeCommand.Status), Example = "1", Note = "1/0 · trống = 1", DefaultValue = "1" },
        ],
    };

    /// <summary>RD-76 / R85: lượt «Kiểm tra» (dryRun) cũng báo Mã / Tên trùng CSDL (TRONG khách sạn của vai trò — repository có phạm vi) và trùng giữa các dòng trong tệp, như lượt «Nhập».</summary>
    /// <param name="dryRun">true = lượt mô phỏng, không ghi.</param>
    /// <returns>Spec của lượt này.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository,
                (nameof(CreateRoomTypeCommand.Code), "Mã loại phòng", x => x.Code),
                (nameof(CreateRoomTypeCommand.Name), "Tên loại phòng", x => x.Name))
            : GetImportSpec();

    /// <summary>Hàm làm gì: ghi MỘT dòng hợp lệ qua <c>Create</c> của dịch vụ (cùng guard với hộp Thêm; <c>HotelId</c> từ vai trò). Trả về: <c>null</c> khi thành công, hoặc câu báo lỗi của dòng.</summary>
    /// <param name="command">Lệnh thêm dựng từ dòng Excel.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = thành công; ngược lại thông báo lỗi dòng.</returns>
    protected override async Task<string?> CreateAsync(CreateRoomTypeCommand command, CancellationToken ct)
        => Outcome(await _service.Create(command, ct));
}
