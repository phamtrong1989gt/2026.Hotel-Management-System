using System.Text;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm THUẦN tính việc ghi khoá của cấu hình (R-09-04-6…10): khoá ngoài danh sách, khoá bắt buộc, độ dài, giữ / thay / xoá, đổi nhà cung cấp. Dùng chung cho Thêm (không có gì đang lưu) và Sửa.
/// Câu lỗi KHÔNG BAO GIỜ chép giá trị khoá, kể cả tên khoá lạ do client gửi.
/// </summary>
public static class EInvoiceProviderKeyPlanner
{
    /// <summary>Tên ô tên đăng nhập.</summary>
    public const string UsernameField = "ApiUsername";

    /// <summary>Tên ô khoá bí mật.</summary>
    public const string SecretField = "ApiSecret";

    private const string MsgKeyNotAllowed = "Khoá không thuộc danh sách khoá của nhà cung cấp {0}";

    /// <summary>
    /// Hàm làm gì: tính kế hoạch ghi khoá. Thứ tự lỗi: khoá lạ / gửi trùng → độ dài → thiếu khoá bắt buộc (<c>ApiUsername</c>, <c>ApiSecret</c>, rồi khoá riêng theo thứ tự khai).
    /// Luật giá trị: <c>null</c> hoặc chỉ khoảng trắng = để trống (giữ) · chuỗi rỗng <c>""</c> = xoá · khác = thay (đã bỏ khoảng trắng). Đổi nhà cung cấp: giá trị cũ không tính; để trống = bỏ.
    /// Tham số: <paramref name="context"/> — trạng thái đang lưu; <paramref name="username"/> — tên đăng nhập MỚI đã cắt (<c>null</c> = trống); <paramref name="secret"/> — ô <c>ApiSecret</c> thô; <paramref name="keys"/> — khoá riêng gửi lên (null = không có).
    /// Trả về: lỗi hoặc <c>null</c> kèm <paramref name="plan"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="context">Trạng thái đang lưu.</param>
    /// <param name="username">Tên đăng nhập mới.</param>
    /// <param name="secret">Ô ApiSecret.</param>
    /// <param name="keys">Khoá riêng.</param>
    /// <param name="plan">Kế hoạch khi hợp lệ.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static EInvoiceInputError? Plan(
        EInvoiceProviderKeyPlanContext context, string? username, string? secret, IReadOnlyList<EInvoiceProviderKeyInput?>? keys, out EInvoiceProviderKeyPlan plan)
    {
        plan = new EInvoiceProviderKeyPlan(EInvoiceSecretChange.Keep(SecretField), [], []);
        var declared = context.Adapter?.Keys ?? [];

        var sent = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var item in keys ?? [])
        {
            var name = item?.KeyName;
            // Tên lạ KHÔNG được chép vào câu lỗi: client có thể gửi nhầm giá trị khoá vào ô tên.
            if (string.IsNullOrEmpty(name) || !declared.Any(x => string.Equals(x.KeyName, name, StringComparison.Ordinal)))
                return new(EInvoiceCodes.KeyNotAllowed, string.Format(MsgKeyNotAllowed, context.ProviderCode), "Keys");
            if (!sent.TryAdd(name, item!.Value))
                return new(EInvoiceCodes.KeyDuplicated, $"Khoá {name} được gửi nhiều lần", name);
        }

        var secretChange = Change(SecretField, secret, context.ProviderChanged, context.HadSecret);
        if (TooLong(secretChange.NewValue, EInvoiceProviderConfig.ApiSecretMaxLength, EInvoiceProviderConfig.ApiSecretColumnBytes))
            return new(EInvoiceCodes.Length, $"Khoá bí mật tối đa {EInvoiceProviderConfig.ApiSecretMaxLength} ký tự", SecretField);

        var changes = new List<EInvoiceSecretChange>();
        foreach (var declaration in declared)
        {
            var name = declaration.KeyName;
            var change = Change(name, sent.GetValueOrDefault(name), context.ProviderChanged, context.StoredKeys.GetValueOrDefault(name));
            if (TooLong(change.NewValue, EInvoiceProviderConfigValue.ValueMaxLength, EInvoiceProviderConfigValue.ValueColumnBytes))
                return new(EInvoiceCodes.Length, $"Khoá {name} tối đa {EInvoiceProviderConfigValue.ValueMaxLength} ký tự", name);
            changes.Add(change);
        }

        if (context.Adapter is { RequiresUsername: true } && username is null)
            return Missing(UsernameField, context.ProviderCode);
        if (context.Adapter is { RequiresSecret: true } && !IsSetAfter(secretChange, context.HadSecret))
            return Missing(SecretField, context.ProviderCode);
        for (var i = 0; i < declared.Count; i++)
            if (declared[i].IsRequired && !IsSetAfter(changes[i], context.StoredKeys.GetValueOrDefault(declared[i].KeyName)))
                return Missing(declared[i].KeyName, context.ProviderCode);

        // Đổi nhà cung cấp: khoá đã lưu không còn trong bộ mới (không nhập lại được) bị xoá giá trị (R-09-04-9).
        if (context.ProviderChanged)
            changes.AddRange(context.StoredKeys.Where(x => x.Value && !declared.Any(d => string.Equals(d.KeyName, x.Key, StringComparison.Ordinal)))
                .Select(x => EInvoiceSecretChange.Clear(x.Key)));

        var removed = new List<string>();
        if (context.HadUsername && username is null)
            removed.Add(UsernameField);
        if (secretChange.Action == EInvoiceSecretAction.Clear)
            removed.Add(SecretField);
        removed.AddRange(changes.Where(x => x.Action == EInvoiceSecretAction.Clear).Select(x => x.Name));

        plan = new EInvoiceProviderKeyPlan(secretChange, changes, removed);
        return null;
    }

    private static EInvoiceSecretChange Change(string name, string? input, bool providerChanged, bool stored)
    {
        var cleaned = input?.Trim();
        if (!string.IsNullOrEmpty(cleaned))
            return EInvoiceSecretChange.Replace(name, cleaned);
        // Đổi nhà cung cấp: để trống = không dùng lại giá trị cũ. Cùng nhà cung cấp: chỉ chuỗi rỗng "" là xoá; null / toàn khoảng trắng = giữ.
        var clear = providerChanged || input is { Length: 0 };
        return clear && stored ? EInvoiceSecretChange.Clear(name) : EInvoiceSecretChange.Keep(name);
    }

    private static bool IsSetAfter(EInvoiceSecretChange change, bool stored) => change.Action switch
    {
        EInvoiceSecretAction.Replace => true,
        EInvoiceSecretAction.Clear => false,
        _ => stored,
    };

    // Kiểm cả số ký tự (độ dài nghiệp vụ) lẫn số byte UTF-8 vừa cột mã hoá — báo lỗi dễ hiểu trước khi EF ném.
    private static bool TooLong(string? value, int maxLength, int columnBytes)
        => value is not null && (value.Length > maxLength || Encoding.UTF8.GetByteCount(value) > EncryptedColumnAttribute.MaxPlainBytes(columnBytes));

    private static EInvoiceInputError Missing(string keyName, string providerCode)
        => new(EInvoiceCodes.MissingRequiredKey, $"Thiếu khoá bắt buộc {keyName} của nhà cung cấp {providerCode}", keyName);
}
