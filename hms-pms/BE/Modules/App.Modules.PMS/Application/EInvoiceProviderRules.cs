using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Common;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm THUẦN của cấu hình nhà cung cấp (F-09-04): chuẩn hoá chữ và mốc giờ Việt Nam, kiểm trường bắt buộc, địa chỉ <c>https://</c>, khoảng hiệu lực, và các câu thông báo của đặc tả.
/// </summary>
public static class EInvoiceProviderRules
{
    /// <summary>Câu <c>ERR-STATE</c> (câu của BR-M09-009 theo bảng lỗi F-09-04).</summary>
    public const string MsgStale = "Trạng thái hoá đơn đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.";

    /// <summary>Câu khi hai lệnh đồng thời xung đột [AI-PROPOSED].</summary>
    public const string MsgBusy = "Cấu hình vừa được người khác thay đổi, vui lòng thử lại.";

    /// <summary>Câu địa chỉ không phải https (R-09-04-4).</summary>
    public const string MsgEndpointNotHttps = "Địa chỉ kết nối phải bắt đầu bằng https://";

    /// <summary>Câu địa chỉ chứa thông tin đăng nhập [AI-PROPOSED].</summary>
    public const string MsgEndpointHasCredentials = "Địa chỉ kết nối không được chứa tên đăng nhập hoặc mật khẩu";

    /// <summary>Câu Hiệu lực đến không hợp lệ.</summary>
    public const string MsgEffectiveTo = "Hiệu lực đến phải sau Hiệu lực từ";

    /// <summary>Mã lý do lưu cùng <c>ERR-STATE</c>.</summary>
    public const string ReasonStale = "CONFIG_CHANGED";

    /// <summary>Số hoá đơn liệt kê tối đa trong cảnh báo (R-09-04-14).</summary>
    public const int UnissuedListMax = 20;

    private const string DateFormat = "dd/MM/yyyy HH:mm";

    /// <summary>Hàm làm gì: bỏ khoảng trắng đầu / cuối; rỗng ⇒ <c>null</c>. Tham số: <paramref name="value"/> — chữ thô. Trả về: chữ đã cắt hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="value">Chữ thô.</param>
    /// <returns>Chữ đã cắt hoặc null.</returns>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Hàm làm gì: kiểm một trường bắt buộc và độ dài (đã cắt khoảng trắng) (R-09-04-3). Tham số: giá trị đã cắt, tên hiển thị, tên ô, độ dài tối đa. Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị đã cắt.</param>
    /// <param name="label">Tên hiển thị.</param>
    /// <param name="field">Tên ô.</param>
    /// <param name="maxLength">Độ dài tối đa.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static EInvoiceInputError? CheckText(string? value, string label, string field, int maxLength)
    {
        if (value is null)
            return Required(label, field);
        return value.Length > maxLength ? new(EInvoiceCodes.Length, $"{label} tối đa {maxLength} ký tự", field) : null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm bắt buộc và độ dài của phần không bí mật rồi chuẩn hoá (R-09-04-3, -19, -35). Tham số: <paramref name="command"/> — lệnh; <paramref name="input"/> — giá trị chuẩn hoá khi hợp lệ.
    /// Trả về: lỗi đầu tiên theo thứ tự Nhà cung cấp → Mẫu số → Ký hiệu → Địa chỉ → Tên đăng nhập → Môi trường → Hiệu lực từ, hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="input">Giá trị chuẩn hoá.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static EInvoiceInputError? ValidateCommon(EInvoiceProviderCommandBase command, out EInvoiceProviderInput input)
    {
        var provider = Clean(command.ProviderCode);
        var template = Clean(command.TemplateNo);
        var series = Clean(command.SeriesSymbol);
        var endpoint = Clean(command.ApiEndpoint);
        var username = Clean(command.ApiUsername);
        input = new EInvoiceProviderInput(string.Empty, string.Empty, string.Empty, string.Empty, null, EInvoiceEnvironment.Thu, default);

        var error = CheckText(provider, "Nhà cung cấp", nameof(command.ProviderCode), EInvoiceProviderConfig.ProviderCodeMaxLength)
            ?? CheckText(template, "Mẫu số", nameof(command.TemplateNo), EInvoiceProviderConfig.TemplateNoMaxLength)
            ?? CheckText(series, "Ký hiệu", nameof(command.SeriesSymbol), EInvoiceProviderConfig.SeriesSymbolMaxLength)
            ?? CheckText(endpoint, "Địa chỉ kết nối", nameof(command.ApiEndpoint), EInvoiceProviderConfig.ApiEndpointMaxLength)
            ?? (username is null ? null : CheckText(username, "Tên đăng nhập", nameof(command.ApiUsername), EInvoiceProviderConfig.ApiUsernameMaxLength));
        if (error is not null)
            return error;
        if (command.EnvironmentLabel is not { } environment || !Enum.IsDefined(environment))
            return Required("Môi trường", nameof(command.EnvironmentLabel));
        if (command.EffectiveFrom is not { } from)
            return Required("Hiệu lực từ", nameof(command.EffectiveFrom));

        input = new EInvoiceProviderInput(provider!, template!, series!, endpoint!, username, environment, ToVietnamSecond(from));
        return null;
    }

    /// <summary>Hàm làm gì: lỗi «[Tên trường] không được để trống». Tham số: tên hiển thị, tên ô. Trả về: lỗi. Tác dụng phụ: không.</summary>
    /// <param name="label">Tên hiển thị.</param>
    /// <param name="field">Tên ô.</param>
    /// <returns>Lỗi REQUIRED.</returns>
    public static EInvoiceInputError Required(string label, string field) => new(EInvoiceCodes.Required, $"{label} không được để trống", field);

    /// <summary>
    /// Hàm làm gì: kiểm địa chỉ kết nối (R-09-04-4): tuyệt đối <c>https://</c>; ngoại lệ <c>http://localhost</c> / <c>http://127.0.0.1</c> CHỈ khi môi trường Thử (nhãn trống tính là Thử). [AI-PROPOSED] từ chối địa chỉ chứa <c>tên:mật khẩu@</c> vì địa chỉ hiện nguyên văn và ghi nhật ký.
    /// Tham số: <paramref name="endpoint"/> — địa chỉ đã cắt; <paramref name="environment"/> — nhãn. Trả về: lỗi hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="endpoint">Địa chỉ.</param>
    /// <param name="environment">Nhãn môi trường.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static EInvoiceInputError? CheckEndpoint(string endpoint, EInvoiceEnvironment? environment)
    {
        var secure = endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        var local = (environment ?? EInvoiceEnvironment.Thu) == EInvoiceEnvironment.Thu && endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        if ((!secure && !local) || endpoint.Any(char.IsWhiteSpace) || endpoint.Contains('\\')
            || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Host.Length == 0)
            return NotHttps();
        if (uri.UserInfo.Length > 0)
            return new(EInvoiceCodes.EndpointHasCredentials, MsgEndpointHasCredentials, "ApiEndpoint");
        // Máy cục bộ so đúng CHỮ của phần máy chủ trong địa chỉ gửi lên (http://localhost.example.com không phải máy cục bộ).
        if (local && !(IsLiteralHost(endpoint, "localhost") || IsLiteralHost(endpoint, "127.0.0.1")))
            return NotHttps();
        return null;
    }

    /// <summary>
    /// Hàm làm gì: đưa mốc giờ client gửi về giờ Việt Nam UTC+7 và cắt phần lẻ giây (R-09-04-35): <c>Utc</c> ⇒ cộng 7 giờ; <c>Local</c> ⇒ đổi sang UTC rồi cộng 7 giờ; không mang múi giờ ⇒ coi đã là giờ Việt Nam.
    /// Cắt giây để mốc đi qua trình duyệt (chỉ giữ mili giây) vẫn so khớp được. Tham số: <paramref name="value"/> — mốc. Trả về: mốc Kind không xác định. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Mốc.</param>
    /// <returns>Mốc giờ Việt Nam.</returns>
    public static DateTime ToVietnamSecond(DateTime value)
    {
        var vietnam = value.Kind switch
        {
            DateTimeKind.Utc => value.AddHours(7),
            DateTimeKind.Local => value.ToUniversalTime().AddHours(7),
            _ => value,
        };
        return DateTime.SpecifyKind(vietnam.AddTicks(-(vietnam.Ticks % TimeSpan.TicksPerSecond)), DateTimeKind.Unspecified);
    }

    /// <summary>Hàm làm gì: như <see cref="ToVietnamSecond(DateTime)"/> cho mốc cho phép trống.</summary>
    /// <param name="value">Mốc hoặc null.</param>
    /// <returns>Mốc hoặc null.</returns>
    public static DateTime? ToVietnamSecond(DateTime? value) => value is { } moment ? ToVietnamSecond(moment) : null;

    /// <summary>Hàm làm gì: hai mốc ĐÃ LƯU / gửi lên có cùng giây không (mốc đã lưu coi là giờ Việt Nam). Trả về: true khi cùng. Tác dụng phụ: không.</summary>
    /// <param name="stored">Mốc đang lưu.</param>
    /// <param name="sent">Mốc gửi lên (đã chuẩn hoá).</param>
    /// <returns>Cùng mốc.</returns>
    public static bool SameMoment(DateTime? stored, DateTime? sent)
        => stored is { } left ? sent is { } right && Truncate(left) == Truncate(right) : sent is null;

    /// <summary>Hàm làm gì: giờ hiện tại của đồng hồ ứng dụng (<c>AppClock.Now</c>; máy chủ PMS đặt UTC+7 — A-233; test đặt được).</summary>
    /// <returns>Giờ Việt Nam.</returns>
    public static DateTime VietnamNow() => DateTime.SpecifyKind(AppClock.Now, DateTimeKind.Unspecified);

    /// <summary>Hàm làm gì: hai khoảng nửa mở [from, to) có giao nhau không; <c>to</c> trống = vô hạn (R-09-04-11). Trả về: true khi giao. Tác dụng phụ: không.</summary>
    /// <param name="from">Đầu khoảng một.</param>
    /// <param name="to">Cuối khoảng một.</param>
    /// <param name="otherFrom">Đầu khoảng hai.</param>
    /// <param name="otherTo">Cuối khoảng hai.</param>
    /// <returns>Có giao.</returns>
    public static bool Overlaps(DateTime from, DateTime? to, DateTime otherFrom, DateTime? otherTo)
        => (otherTo is null || from < otherTo) && (to is null || otherFrom < to);

    /// <summary>Hàm làm gì: dòng có hiệu lực tại <paramref name="moment"/> không (R-09-04-11). Trả về: true khi hiệu lực. Tác dụng phụ: không.</summary>
    /// <param name="isActive">Đang hoạt động.</param>
    /// <param name="from">Hiệu lực từ.</param>
    /// <param name="to">Hiệu lực đến.</param>
    /// <param name="moment">Thời điểm.</param>
    /// <returns>Hiệu lực.</returns>
    public static bool IsEffective(bool isActive, DateTime from, DateTime? to, DateTime moment)
        => isActive && from <= moment && (to is null || moment < to);

    /// <summary>Câu «Khoảng hiệu lực trùng với cấu hình [mã]» (R-09-04-11).</summary>
    /// <param name="configId">Id dòng bị trùng.</param>
    /// <returns>Lỗi.</returns>
    public static EInvoiceInputError Overlap(int configId) => new(EInvoiceCodes.EffectiveRangeOverlap, $"Khoảng hiệu lực trùng với cấu hình {configId}", "EffectiveFrom");

    /// <summary>Câu «Nhà cung cấp [mã] chưa được cài bộ chuyển đổi» (R-09-04-5).</summary>
    /// <param name="providerCode">Mã.</param>
    /// <returns>Lỗi.</returns>
    public static EInvoiceInputError NotInstalled(string providerCode)
        => new(EInvoiceCodes.ProviderNotInstalled, $"Nhà cung cấp {providerCode} chưa được cài bộ chuyển đổi", "ProviderCode");

    /// <summary>Câu khi không đọc được khoá đã lưu lúc ghi (khoá mã hoá của hệ thống sai hoặc thiếu) [AI-PROPOSED câu chữ; đường nhập lại khoá chờ dev chốt].</summary>
    public const string MsgSecretUnreadable = "Không đọc được khoá đã lưu vì khoá mã hoá của hệ thống đã đổi hoặc thiếu; liên hệ quản trị hệ thống. Chưa có gì được ghi.";

    /// <summary>Câu hộp xác nhận đóng dòng cũ (R-09-04-12).</summary>
    /// <param name="configId">Dòng sẽ đóng.</param>
    /// <param name="closeAt">Mốc đóng.</param>
    /// <returns>Câu.</returns>
    public static string CloseMessage(int configId, DateTime closeAt) => $"Dòng cấu hình {configId} sẽ đóng tại {Show(closeAt)}";

    /// <summary>Câu cảnh báo hoá đơn đã ký chưa phát hành khi đổi nhà cung cấp (R-09-04-14); liệt kê tối đa 20 mã kèm tổng số.</summary>
    /// <param name="total">Tổng số.</param>
    /// <param name="ids">Mã liệt kê.</param>
    /// <param name="oldProviderCode">Nhà cung cấp cũ.</param>
    /// <returns>Câu.</returns>
    public static string UnissuedWarning(int total, IEnumerable<int> ids, string oldProviderCode)
        => $"Có {total} hoá đơn đã ký chưa phát hành: {string.Join(", ", ids.Select(x => $"Nháp số {x}"))} sẽ vẫn phát hành qua nhà cung cấp {oldProviderCode}; hãy giữ cấu hình cũ dùng được tới khi phát hành hoặc huỷ xong";

    /// <summary>Câu hộp xác nhận xoá giá trị của cấu hình đã được hoá đơn dùng (R-09-04-10).</summary>
    /// <param name="keyNames">Tên khoá.</param>
    /// <param name="usedCount">Số hoá đơn.</param>
    /// <returns>Câu.</returns>
    public static string RemoveMessage(IEnumerable<string> keyNames, int usedCount)
        => $"Xoá giá trị {string.Join(", ", keyNames)} của cấu hình đã có {usedCount} hoá đơn dùng? Hoá đơn đã ký không đổi, nhưng phát hành, tra cứu hoặc huỷ tiếp qua cấu hình này có thể không chạy được.";

    /// <summary>Câu từ chối sửa ô đã khoá (R-09-04-16) [AI-PROPOSED câu chữ].</summary>
    /// <param name="label">Tên ô.</param>
    /// <param name="field">Ô.</param>
    /// <returns>Lỗi.</returns>
    public static EInvoiceInputError Locked(string label, string field)
        => new(EInvoiceCodes.FieldLocked, $"Cấu hình đã có hoá đơn dùng nên không sửa được {label}", field);

    /// <summary>Hàm làm gì: hiện mốc giờ <c>dd/MM/yyyy HH:mm</c> (bất biến văn hoá).</summary>
    /// <param name="moment">Mốc.</param>
    /// <returns>Chuỗi.</returns>
    public static string Show(DateTime moment) => moment.ToString(DateFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: ngoại lệ có phải XUNG ĐỘT GHI ĐỒNG THỜI không — vi phạm chỉ mục duy nhất (lõi <c>IsUniqueViolation</c>) hoặc nạn nhân deadlock 1205 (lõi <see cref="SqlConcurrencyErrors.IsDeadlock"/>, xét cả ngoại lệ lồng).
    /// Thay helper tự viết <c>ConcurrentWriteConflict.IsConflict</c> ở cấu hình / thiết lập HĐĐT và ánh xạ mức thuế (A-145 — dev chốt theo đề xuất review toàn bộ danh mục 2026-12-03).
    /// <c>DbUpdateConcurrencyException</c> KHÔNG tính ở đây (nơi gọi bắt riêng và đọc lại hàng: còn ⇒ ERR-STATE, mất ⇒ «Dữ liệu không tồn tại»).
    /// Tham số: <paramref name="exception"/> — ngoại lệ bắt được. Trả về: true khi là vi phạm duy nhất hoặc deadlock. Tác dụng phụ: không.
    /// </summary>
    /// <param name="exception">Ngoại lệ.</param>
    /// <returns>Có phải xung đột ghi đồng thời không.</returns>
    public static bool IsWriteConflict(Exception exception)
        => (exception is DbUpdateException update && update.IsUniqueViolation()) || SqlConcurrencyErrors.IsDeadlock(exception);

    private static DateTime Truncate(DateTime value) => new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond));

    private static EInvoiceInputError NotHttps() => new(EInvoiceCodes.EndpointNotHttps, MsgEndpointNotHttps, "ApiEndpoint");

    private static bool IsLiteralHost(string endpoint, string host)
    {
        var rest = endpoint.AsSpan("http://".Length);
        return rest.StartsWith(host, StringComparison.OrdinalIgnoreCase) && (rest.Length == host.Length || rest[host.Length] is ':' or '/' or '?' or '#');
    }
}
