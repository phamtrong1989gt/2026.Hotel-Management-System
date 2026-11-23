using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel PHÒNG (F-02-05 «Nhập từ file»; hộp Nhập Excel CHUẨN của lõi — A-90 mục 5, thay CSV UTF-8 tự viết của R-02-05-28/29/30): cột <c>Code · ZoneCode · FloorCode · RoomTypeCode · Order</c>, tối đa 1000 dòng (R-02-05-29).
/// Mỗi dòng đi qua <c>IRoomService.Create</c> ⇒ CÙNG luật với «Thêm» (phạm vi khách sạn, kiểm cha, trùng Mã không phân biệt hoa thường kể cả phòng Ngừng sử dụng, EV-31, nhật ký); quyền <c>Edit</c> (khung không có quyền <c>Import</c> riêng — như Zone).
/// <para><c>Order</c> TRỐNG ⇒ tự tăng theo tầng = lớn nhất cùng tầng + 1 (R-02-05-23); vượt 9999 ⇒ dòng lỗi «Thứ tự vượt 9999». Ba mã khu vực / tầng / loại phòng dịch sang Id bằng bộ giải riêng (chỉ trong khách sạn của vai trò — repository có phạm vi): khu vực phải loại Hotel + đang Sử dụng, tầng phải thuộc khu vực của CHÍNH dòng đó, loại phòng đang Sử dụng.</para>
/// </summary>
public sealed class RoomImportService : CatalogImportBase<RoomImportRow>
{
    private readonly IRoomService _service;
    private readonly IRoomRepository _repository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IFloorRepository _floorRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;

    /// <summary>Khu vực đã giải của DÒNG ĐANG XỬ LÝ — để bộ giải Tầng kiểm «tầng thuộc khu vực của dòng» ngay ở lượt chạy thử (cột khu vực đứng TRƯỚC cột tầng).</summary>
    private int? _rowZoneId;

    /// <summary>Hàm làm gì: khởi tạo bộ nhập. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="excel">Bộ đọc / dựng Excel của lõi.</param>
    /// <param name="service">Dịch vụ phòng — mỗi dòng đi qua <c>Create</c>.</param>
    /// <param name="repository">Repository phòng (kiểm trùng Mã ở lượt chạy thử; Thứ tự tự tăng).</param>
    /// <param name="zoneRepository">Repository khu vực (giải mã khu vực).</param>
    /// <param name="floorRepository">Repository tầng (giải mã tầng).</param>
    /// <param name="roomTypeRepository">Repository loại phòng (giải mã loại phòng).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public RoomImportService(
        IExcelImportService excel,
        IRoomService service,
        IRoomRepository repository,
        IZoneRepository zoneRepository,
        IFloorRepository floorRepository,
        IRoomTypeRepository roomTypeRepository,
        ILogger<RoomImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
        _zoneRepository = zoneRepository;
        _floorRepository = floorRepository;
        _roomTypeRepository = roomTypeRepository;
    }

    /// <inheritdoc />
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Phòng",
        TemplateFileName = "mau-nhap-phong",
        MaxRows = 1000,
        Notes =
        [
            "Mẫu nhập Phòng — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; tối đa 1000 dòng. Phòng được thêm vào khách sạn đang làm việc; mã phòng không được trùng phòng đã có (kể cả phòng đang ngừng sử dụng).",
            "Mã khu vực: khu vực loại Hotel đang Sử dụng; Mã tầng: tầng đang Sử dụng THUỘC khu vực đó; Mã loại phòng: loại phòng đang Sử dụng. Thứ tự (0–9999): để trống = tự tăng theo tầng (lớn nhất của tầng + 1).",
        ],
        Columns =
        [
            new() { Header = "Mã phòng", Property = nameof(RoomImportRow.Code), Required = true, Example = "201", Note = "Tối đa 50 ký tự, duy nhất trong khách sạn", Resolver = ResetRowAsync },
            new() { Header = "Mã khu vực", Property = nameof(RoomImportRow.ZoneId), Required = true, Example = "A", Note = "Mã khu vực loại Hotel đang Sử dụng", Resolver = ResolveZoneAsync },
            new() { Header = "Mã tầng", Property = nameof(RoomImportRow.FloorId), Required = true, Example = "T2", Note = "Mã tầng đang Sử dụng thuộc khu vực của dòng", Resolver = ResolveFloorAsync },
            new() { Header = "Mã loại phòng", Property = nameof(RoomImportRow.RoomTypeId), Required = true, Example = "DLX", Note = "Mã loại phòng đang Sử dụng", Resolver = ResolveRoomTypeAsync },
            new() { Header = "Thứ tự", Property = nameof(RoomImportRow.Order), Example = "1", Note = "0–9999 · trống = tự tăng theo tầng" },
        ],
    };

    /// <summary>Hàm làm gì: bộ giải của cột Mã phòng — chỉ để ĐẶT LẠI trạng thái của dòng mới (khu vực đã giải của dòng trước không được lọt sang dòng này). Trả về: mã đã cắt khoảng trắng.</summary>
    /// <param name="raw">Giá trị ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(mã, không lỗi).</returns>
    private Task<(object? Value, string? Error)> ResetRowAsync(string raw, CancellationToken ct)
    {
        _rowZoneId = null;
        return Task.FromResult(((object?)raw.Trim(), (string?)null));
    }

    /// <summary>Hàm làm gì: giải mã khu vực → Id; khu vực phải loại Hotel và đang Sử dụng (R-02-05-25). Trả về: (Id, lỗi).</summary>
    /// <param name="raw">Giá trị ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Id khu vực, thông báo lỗi).</returns>
    private async Task<(object? Value, string? Error)> ResolveZoneAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var zone = await _zoneRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        if (zone == null)
            return (null, $"Mã khu vực '{code}' không tồn tại trong khách sạn");
        if (zone.Type != EZoneType.Hotel)
            return (null, $"Khu vực '{code}' không phải loại Hotel");
        if (!zone.Status)
            return (null, $"Khu vực '{code}' đã ngừng sử dụng");
        _rowZoneId = zone.Id;
        return (zone.Id, null);
    }

    /// <summary>Hàm làm gì: giải mã tầng → Id; tầng phải đang Sử dụng và thuộc khu vực ĐÃ GIẢI của dòng (R-02-05-25). Trả về: (Id, lỗi).</summary>
    /// <param name="raw">Giá trị ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Id tầng, thông báo lỗi).</returns>
    private async Task<(object? Value, string? Error)> ResolveFloorAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var floor = await _floorRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        if (floor == null)
            return (null, $"Mã tầng '{code}' không tồn tại trong khách sạn");
        if (!floor.Status)
            return (null, $"Tầng '{code}' đã ngừng sử dụng");
        if (_rowZoneId is { } zoneId && floor.ZoneId != zoneId)
            return (null, $"Tầng '{code}' không thuộc khu vực đã chọn");
        return (floor.Id, null);
    }

    /// <summary>Hàm làm gì: giải mã loại phòng → Id; loại phòng phải đang Sử dụng (R-02-05-25). Trả về: (Id, lỗi).</summary>
    /// <param name="raw">Giá trị ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Id loại phòng, thông báo lỗi).</returns>
    private async Task<(object? Value, string? Error)> ResolveRoomTypeAsync(string raw, CancellationToken ct)
    {
        var code = raw.Trim();
        var type = await _roomTypeRepository.FirstOrDefaultAsync(x => x.Code == code, cancellationToken: ct);
        if (type == null)
            return (null, $"Mã loại phòng '{code}' không tồn tại trong khách sạn");
        if (!type.Status)
            return (null, $"Loại phòng '{code}' đã ngừng sử dụng");
        return (type.Id, null);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Lượt CHẠY THỬ báo trùng Mã trong khách sạn của vai trò (kể cả phòng Ngừng sử dụng) và trùng giữa các dòng của tệp, cùng điều kiện với <c>Create</c> (<c>DuplicateValidator</c> trên repository có phạm vi; probe r85).</remarks>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository, (nameof(RoomImportRow.Code), "Mã phòng", x => x.Code))
            : GetImportSpec();

    /// <inheritdoc />
    /// <remarks>[Rule] Order trống ⇒ lớn nhất cùng tầng + 1; &gt; 9999 ⇒ lỗi «Thứ tự vượt 9999». Mỗi dòng gọi <c>IRoomService.Create</c> (một giao dịch riêng; dòng lỗi không hoàn lại dòng khác).</remarks>
    protected override async Task<string?> CreateAsync(RoomImportRow command, CancellationToken ct)
    {
        var order = command.Order;
        if (order is null)
        {
            var next = ((await _repository.GetMaxOrderByFloorAsync(command.FloorId!.Value, ct)) ?? 0) + 1;
            if (next > 9999)
                return "Thứ tự vượt 9999";
            order = next;
        }

        return Outcome(await _service.Create(new CreateRoomCommand
        {
            Code = command.Code,
            ZoneId = command.ZoneId,
            FloorId = command.FloorId,
            RoomTypeId = command.RoomTypeId,
            Order = order,
            Status = true,
        }, ct));
    }
}
