using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Application.Import;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Import;

/// <summary>
/// Nhập Excel danh mục ca (khung lõi <see cref="CatalogImportBase{TCreateCmd}"/>; prep-prompt mục 5): bốn cột Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự. Mỗi dòng gọi <see cref="IShiftDefinitionService.CreateShiftDefinition"/> với <c>RequestId</c> sinh MỚI
/// ⇒ CÙNG kiểm đầu vào (R-10-09-4…9), cùng nhật ký, <c>HotelId</c> do repository có phạm vi gán từ vai trò (tệp KHÔNG có cột khách sạn). Lượt «Kiểm tra» (<c>dryRun</c>) báo trùng Tên trên repository có phạm vi (kể cả ca Ngừng dùng) và giữa các dòng trong tệp (R85 / RD-76).
/// </summary>
public sealed class ShiftDefinitionImportService : CatalogImportBase<ShiftDefinitionImportRow>
{
    private readonly IShiftDefinitionService _service;
    private readonly IShiftDefinitionRepository _repository;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhập ca. Tham số: <paramref name="excel"/> — bộ đọc / dựng mẫu Excel của lõi; <paramref name="service"/> — dịch vụ ca (đường ghi MỖI DÒNG); <paramref name="repository"/> — repository có phạm vi (kiểm trùng ở lượt Kiểm tra); <paramref name="logger"/> — log.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="excel">Bộ nhập Excel của lõi.</param>
    /// <param name="service">Dịch vụ ca.</param>
    /// <param name="repository">Repository ca (có phạm vi khách sạn).</param>
    /// <param name="logger">Log.</param>
    public ShiftDefinitionImportService(IExcelImportService excel, IShiftDefinitionService service, IShiftDefinitionRepository repository, ILogger<ShiftDefinitionImportService> logger) : base(excel, logger)
    {
        _service = service;
        _repository = repository;
    }

    /// <summary>Hàm làm gì: khai mẫu nhập (bốn cột, chú thích, ví dụ). Tham số: không. Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.</summary>
    /// <returns>Mẫu nhập.</returns>
    public override ImportSpec GetImportSpec() => new()
    {
        SheetName = "Ca làm việc",
        TemplateFileName = "mau-nhap-ca-lam-viec",
        Notes =
        [
            "Mẫu nhập Ca làm việc — giữ nguyên dòng tiêu đề; cột (*) bắt buộc; tên không được trùng ca đã có của khách sạn (kể cả ca đang ngừng dùng, không phân biệt hoa thường). Ca được tạo ở trạng thái Đang dùng.",
            "Giờ nhập dạng HH:mm (00:00–23:59), giờ kết thúc phải khác giờ bắt đầu; giờ kết thúc nhỏ hơn giờ bắt đầu là ca qua nửa đêm. Thứ tự là số nguyên 0–9999; bỏ trống = số lớn nhất hiện có + 1.",
        ],
        Columns =
        [
            new() { Header = "Tên ca", Property = nameof(ShiftDefinitionImportRow.Name), Required = true, Example = "Ca sáng", Note = "1–100 ký tự, duy nhất trong khách sạn" },
            new() { Header = "Giờ bắt đầu", Property = nameof(ShiftDefinitionImportRow.StartTime), Required = true, Example = "06:00", Note = "HH:mm", Resolver = ResolveTime },
            new() { Header = "Giờ kết thúc", Property = nameof(ShiftDefinitionImportRow.EndTime), Required = true, Example = "14:00", Note = "HH:mm, khác giờ bắt đầu", Resolver = ResolveTime },
            new() { Header = "Thứ tự", Property = nameof(ShiftDefinitionImportRow.Order), Example = "1", Note = "0–9999 · trống = lớn nhất + 1" },
        ],
    };

    /// <summary>
    /// Hàm làm gì: quy đổi ô giờ về «HH:mm» — nhận «H:mm» / «HH:mm» / «HH:mm:ss» (giây phải 0) / «6:00 AM» / số thập phân của Excel (phần ngày, vd 0,25 = 06:00); ngoài ra ⇒ lỗi «Giờ phải từ 00:00 đến 23:59.». Tham số: <paramref name="raw"/> — chữ trong ô; <paramref name="ct"/> — token huỷ.
    /// Trả về: (chuỗi chuẩn «HH:mm», null) hoặc (null, lỗi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="raw">Chữ trong ô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giá trị đã chuẩn hoá hoặc lỗi.</returns>
    private static Task<(object? Value, string? Error)> ResolveTime(string raw, CancellationToken ct)
    {
        _ = ct;
        var text = raw.Trim();
        if (ShiftDefinitionRules.TryParseTime(text, out var time))
            return Task.FromResult<(object?, string?)>((ShiftDefinitionRules.FormatTime(time), null));
        if (TimeOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) && parsed.Second == 0 && parsed.Millisecond == 0)
            return Task.FromResult<(object?, string?)>((ShiftDefinitionRules.FormatTime(new TimeOnly(parsed.Hour, parsed.Minute)), null));
        if (double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var fraction) && fraction is >= 0 and < 1)
        {
            var minutes = (int)Math.Round(fraction * 24 * 60);
            if (minutes is >= 0 and < 24 * 60)
                return Task.FromResult<(object?, string?)>((ShiftDefinitionRules.FormatTime(new TimeOnly(minutes / 60, minutes % 60)), null));
        }
        return Task.FromResult<(object?, string?)>((null, ShiftDefinitionRules.MsgTimeInvalid));
    }

    /// <summary>Hàm làm gì: mẫu nhập của lượt thật hoặc lượt Kiểm tra — lượt Kiểm tra thêm kiểm trùng Tên (R85). Tham số: <paramref name="dryRun"/> — chạy thử hay không. Trả về: <see cref="ImportSpec"/>. Tác dụng phụ: không.</summary>
    /// <param name="dryRun">Chạy thử hay không.</param>
    /// <returns>Mẫu nhập.</returns>
    protected override ImportSpec BuildImportSpec(bool dryRun)
        => dryRun
            ? WithDuplicateCheck(GetImportSpec(), _repository, (nameof(ShiftDefinitionImportRow.Name), "Tên ca", x => x.Name))
            : GetImportSpec();

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng qua <see cref="IShiftDefinitionService.CreateShiftDefinition"/> với <c>RequestId</c> sinh mới (mỗi dòng một ý định). Tham số: <paramref name="command"/> — dòng đã kiểm; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>null</c> khi thành công, hoặc câu lỗi của luật vi phạm. Tác dụng phụ: ghi ca + nhật ký + <c>CommandRequest</c> <c>OK</c> (xem dịch vụ).
    /// </summary>
    /// <param name="command">Dòng nhập.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Null hoặc câu lỗi.</returns>
    protected override async Task<string?> CreateAsync(ShiftDefinitionImportRow command, CancellationToken ct)
        => Outcome(await _service.CreateShiftDefinition(
            new CreateShiftDefinitionCommand
            {
                Name = command.Name, StartTime = command.StartTime, EndTime = command.EndTime, Order = command.Order, RequestId = Guid.NewGuid().ToString("N"),
            }, ct));
}
