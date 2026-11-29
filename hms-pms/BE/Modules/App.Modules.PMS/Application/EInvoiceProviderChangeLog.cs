using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng nhật ký của cấu hình nhà cung cấp (R-09-04-36, -37). Giá trị <c>ApiSecret</c> và khoá riêng KHÔNG BAO GIỜ vào đây: chỉ tên trường «đã đổi» — <c>adm.Log</c> chỉ ghi thêm nên khoá chép vào sẽ nằm lại vĩnh viễn.
/// </summary>
public static class EInvoiceProviderChangeLog
{
    /// <summary>Dòng thao tác của lệnh Sửa.</summary>
    public const string EditOperation = "Sửa cấu hình nhà cung cấp hoá đơn điện tử";

    private const string Active = "Đang hoạt động";
    private const string Inactive = "Đã tắt";

    /// <summary>Dòng thao tác của lệnh Thêm — không kèm giá trị khoá.</summary>
    /// <param name="config">Ảnh chụp cấu hình vừa thêm.</param>
    /// <returns>Dòng.</returns>
    public static string Created(EInvoiceProviderSnapshot config)
        => $"Thêm cấu hình nhà cung cấp {config.ProviderCode} (mẫu số {ChangeLogText.Quote(config.TemplateNo)}, ký hiệu {ChangeLogText.Quote(config.SeriesSymbol)}, "
           + $"địa chỉ {ChangeLogText.Quote(config.ApiEndpoint, 200)}, tên đăng nhập {ChangeLogText.Quote(config.ApiUsername)}, môi trường {EnvironmentText(config)}, hiệu lực từ {EInvoiceProviderRules.Show(config.EffectiveFrom)})";

    /// <summary>Dòng thao tác đóng dòng cũ trong giao dịch thêm dòng mới (R-09-04-12).</summary>
    /// <param name="closedAt">Mốc đóng.</param>
    /// <param name="newConfigId">Dòng mới.</param>
    /// <returns>Dòng.</returns>
    public static string Closed(DateTime closedAt, int newConfigId)
        => $"Đóng cấu hình, thay bằng cấu hình {newConfigId}. Hiệu lực đến: {ChangeLogText.Empty} → {EInvoiceProviderRules.Show(closedAt)}";

    /// <summary>Một dòng «nhãn: cũ → mới» cho mỗi cột không bí mật đã đổi.</summary>
    /// <param name="before">Trước.</param>
    /// <param name="after">Sau.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> Changed(EInvoiceProviderSnapshot before, EInvoiceProviderSnapshot after)
    {
        var lines = new List<string>();
        Add(lines, "Nhà cung cấp", before.ProviderCode, after.ProviderCode);
        Add(lines, "Mẫu số", ChangeLogText.Quote(before.TemplateNo), ChangeLogText.Quote(after.TemplateNo));
        Add(lines, "Ký hiệu", ChangeLogText.Quote(before.SeriesSymbol), ChangeLogText.Quote(after.SeriesSymbol));
        Add(lines, "Địa chỉ kết nối", ChangeLogText.Quote(before.ApiEndpoint, 400), ChangeLogText.Quote(after.ApiEndpoint, 400));
        Add(lines, "Tên đăng nhập", ChangeLogText.Quote(before.ApiUsername), ChangeLogText.Quote(after.ApiUsername));
        Add(lines, "Môi trường", EnvironmentText(before), EnvironmentText(after));
        Add(lines, "Hoạt động", ChangeLogText.FlagText(before.IsActive, Active, Inactive), ChangeLogText.FlagText(after.IsActive, Active, Inactive));
        Add(lines, "Hiệu lực từ", Moment(before.EffectiveFrom), Moment(after.EffectiveFrom));
        Add(lines, "Hiệu lực đến", Moment(before.EffectiveTo), Moment(after.EffectiveTo));
        return lines;
    }

    /// <summary>Dòng «đã đổi» của mỗi giá trị bí mật được thay hoặc xoá (R-09-04-37) — không giá trị cũ / mới.</summary>
    /// <param name="plan">Kế hoạch ghi khoá.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> Secrets(EInvoiceProviderKeyPlan plan)
    {
        var lines = new List<string>();
        if (plan.Secret.Action != EInvoiceSecretAction.Keep)
            lines.Add($"{EInvoiceProviderKeyPlanner.SecretField}: đã đổi");
        lines.AddRange(plan.Keys.Where(x => x.Action != EInvoiceSecretAction.Keep).Select(x => $"Khoá {x.Name}: đã đổi"));
        return lines;
    }

    private static string EnvironmentText(EInvoiceProviderSnapshot config) => config.EnvironmentLabel?.ToDisplayName() ?? ChangeLogText.Empty;

    // Nhật ký ghi đủ giây: đổi mốc trong cùng một phút vẫn để lại dòng.
    private static string Moment(DateTime? value) => value?.ToString("dd/MM/yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) ?? ChangeLogText.Empty;

    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }
}
