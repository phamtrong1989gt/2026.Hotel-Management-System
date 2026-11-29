using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ ghi nhật ký bọc ngoài dùng RIÊNG cho «Tạo đối tác từ khách này» (R-03-03-58/61, dev chốt 2026-11-26): mọi dòng module Đối tác ghi qua đường này chỉ còn dạng «Tên trường: đã đổi» — KHÔNG giá trị
/// (tên, điện thoại, email, địa chỉ… là dữ liệu cá nhân chép từ hồ sơ khách, mà <c>adm.Log</c> không xoá được); lời gọi không nêu đối tượng được ghi với đối tượng <c>Partner</c>.
/// FAIL-CLOSED: chỉ phần trước dấu <c>:</c> ĐÚNG là một tên trường đã biết mới được giữ; dòng lạ ghi nhãn chung. Đường thêm đối tác thường (F-03-02) không đi qua lớp này nên giữ nguyên.
/// </summary>
public sealed class CustomerPartnerLogService : ILogService
{
    /// <summary>Nhãn dùng cho dòng không nhận ra được tên trường (không giữ chữ nào của dòng gốc).</summary>
    public const string UnknownFieldLabel = "Thông tin đối tác";

    private const string PartnerObjectName = nameof(Partner);

    private const string Changed = "đã đổi";

    /// <summary>Tên trường module Đối tác dùng ở nhật ký của lần thêm (<c>PartnerService.BuildCreateLogLines</c>).</summary>
    private static readonly HashSet<string> _fieldLabels = new(StringComparer.Ordinal)
    {
        "Nhóm nguồn khách", "Mã", "Tên", "Mã số thuế", "Điện thoại", "Email", "Địa chỉ", "Trạng thái", "Đối tác mặc định",
    };

    private readonly ILogService _inner;

    /// <summary>Hàm làm gì: bọc bộ ghi nhật ký. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Bộ ghi thật.</param>
    public CustomerPartnerLogService(ILogService inner) => _inner = inner;

    /// <summary>Hàm làm gì: đổi một dòng nhật ký thành «Tên trường: đã đổi». Tham số: <paramref name="action"/> — dòng gốc. Trả về: dòng không còn giá trị. Tác dụng phụ: không.</summary>
    /// <param name="action">Dòng gốc.</param>
    /// <returns>Dòng đã bỏ giá trị.</returns>
    public static string Redact(string action)
    {
        var separator = action?.IndexOf(':') ?? -1;
        var label = separator > 0 ? action![..separator] : string.Empty;
        return $"{(_fieldLabels.Contains(label) ? label : UnknownFieldLabel)}: {Changed}";
    }

    /// <inheritdoc />
    public Task AddLogAsync(long id, string action, LogType type = LogType.Other, bool isSuccess = true)
        => _inner.AddLogAsync(PartnerObjectName, id, Redact(action), type, isSuccess);

    /// <inheritdoc />
    public Task AddLogAsync(string objectName, long id, string action, LogType type = LogType.Other, bool isSuccess = true)
        => _inner.AddLogAsync(objectName, id, Redact(action), type, isSuccess);

    /// <inheritdoc />
    public Task AddLogAsync(string objectName, string id, string action, LogType type = LogType.Other, bool isSuccess = true)
        => _inner.AddLogAsync(objectName, id, Redact(action), type, isSuccess);

    /// <summary>
    /// Hàm làm gì: ghi gộp nhiều dòng — mỗi dòng bỏ giá trị, dòng không nêu đối tượng ghi với đối tượng <c>Partner</c>; chuyển NGUYÊN một lần ghi gộp cho bộ ghi thật.
    /// Tham số: <paramref name="lines"/> — các dòng gốc. Trả về: tác vụ ghi. Tác dụng phụ: ghi nhật ký qua bộ ghi thật.
    /// </summary>
    /// <param name="lines">Các dòng gốc.</param>
    public Task AddLogsAsync(IReadOnlyCollection<LogLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return _inner.AddLogsAsync(lines.Select(x => x with
        {
            ObjectName = string.IsNullOrWhiteSpace(x.ObjectName) ? PartnerObjectName : x.ObjectName,
            Action = Redact(x.Action),
        }).ToList());
    }
}
