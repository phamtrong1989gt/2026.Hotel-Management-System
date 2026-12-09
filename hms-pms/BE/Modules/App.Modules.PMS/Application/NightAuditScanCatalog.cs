namespace App.Modules.PMS.Application;

/// <summary>
/// DANH MỤC NA cho Rà soát dữ liệu (F-11-06; A-135): mỗi cặp (mã kiểm, module) của danh mục NA (31 cặp bắt buộc của <see cref="NightAuditRules.RequiredClosePairs"/> + kiểm sẵn của MOD-11 + NA-36 của MOD-16)
/// kèm cột «Rà soát» (R-11-06-10 «Theo ngày» 18 mã · R-11-06-11 «Hiện tại» NA-25 / 28 / 36 · R-11-06-12 «Không» còn lại). Đây là DANH MỤC ĐẶC TẢ, không phải danh sách kiểm đã cài:
/// kiểm có chạy hay không còn tuỳ module chủ đã đăng ký kiểm và khai <see cref="INightAuditCheck.SupportsScan"/> (decisions #32).
/// </summary>
public static class NightAuditScanCatalog
{
    /// <summary>Module của NA-36 (giai đoạn 2, chưa có — R-11-06-11).</summary>
    public const string ModuleLoyalty = "MOD-16";

    private static readonly HashSet<string> DailyCodes = new(StringComparer.Ordinal)
    {
        "NA-06", "NA-07", "NA-11", "NA-12", "NA-13", "NA-15", "NA-16", "NA-17", "NA-18", "NA-19", "NA-20", "NA-21", "NA-22", "NA-23", "NA-26", "NA-29", "NA-30", "NA-34",
    };

    private static readonly HashSet<string> CurrentCodes = new(StringComparer.Ordinal) { "NA-25", "NA-28", "NA-36" };

    /// <summary>Mọi cặp của danh mục NA kèm cột Rà soát, sắp theo module rồi mã kiểm.</summary>
    public static readonly IReadOnlyList<(string CheckCode, string Module, NightAuditScanKind Kind)> Entries = Build();

    /// <summary>Hàm làm gì: cột Rà soát của một mã kiểm. Tham số: <paramref name="checkCode"/> — mã <c>NA-nn</c>. Trả về: loại (mã ngoài danh mục ⇒ <see cref="NightAuditScanKind.None"/>). Tác dụng phụ: không.</summary>
    /// <param name="checkCode">Mã kiểm.</param>
    /// <returns>Loại rà soát.</returns>
    public static NightAuditScanKind KindOf(string checkCode)
        => DailyCodes.Contains(checkCode) ? NightAuditScanKind.Daily : CurrentCodes.Contains(checkCode) ? NightAuditScanKind.Current : NightAuditScanKind.None;

    /// <summary>Hàm làm gì: mã kiểm có thuộc danh mục NA. Tham số: <paramref name="checkCode"/>. Trả về: có / không. Tác dụng phụ: không.</summary>
    /// <param name="checkCode">Mã kiểm.</param>
    /// <returns>Có thuộc danh mục.</returns>
    public static bool IsCatalogCode(string checkCode) => Entries.Any(x => x.CheckCode == checkCode);

    /// <summary>Hàm làm gì: module có ít nhất một kiểm rà soát được (cột Rà soát khác «Không») — bộ lọc Module hợp lệ (R-11-06-8). Tham số: <paramref name="module"/>. Trả về: có / không. Tác dụng phụ: không.</summary>
    /// <param name="module">Module <c>MOD-xx</c>.</param>
    /// <returns>Có kiểm rà soát.</returns>
    public static bool IsScanModule(string module) => Entries.Any(x => x.Module == module && x.Kind != NightAuditScanKind.None);

    /// <summary>Hàm làm gì: các cặp theo bộ lọc (trống = không lọc). Tham số: module, mã kiểm. Trả về: các cặp khớp (kể cả cột «Không»). Tác dụng phụ: không.</summary>
    /// <param name="module">Bộ lọc module hoặc null.</param>
    /// <param name="checkCode">Bộ lọc mã kiểm hoặc null.</param>
    /// <returns>Các cặp.</returns>
    public static IReadOnlyList<(string CheckCode, string Module, NightAuditScanKind Kind)> Filter(string? module, string? checkCode)
        => Entries.Where(x => (module is null || x.Module == module) && (checkCode is null || x.CheckCode == checkCode)).ToList();

    private static List<(string CheckCode, string Module, NightAuditScanKind Kind)> Build()
    {
        var pairs = new List<(string CheckCode, string Module)>(NightAuditRules.RequiredClosePairs)
        {
            (NightAuditRules.CheckClock, NightAuditRules.ModuleNightAudit),
            (NightAuditRules.CheckError, NightAuditRules.ModuleNightAudit),
            (NightAuditRules.CheckTimeout, NightAuditRules.ModuleNightAudit),
            (NightAuditRules.CheckRegistration, NightAuditRules.ModuleNightAudit),
            (NightAuditRules.CheckEvents, NightAuditRules.ModuleNightAudit),
            (NightAuditRules.CheckLag, NightAuditRules.ModuleNightAudit),
            ("NA-36", ModuleLoyalty),
        };
        return pairs.Select(x => (x.CheckCode, x.Module, KindOf(x.CheckCode)))
            .OrderBy(x => x.Module, StringComparer.Ordinal).ThenBy(x => x.CheckCode, StringComparer.Ordinal)
            .ToList();
    }
}
