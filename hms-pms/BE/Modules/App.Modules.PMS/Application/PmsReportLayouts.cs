namespace App.Modules.PMS.Application;

/// <summary>Các hình sửa được của MỘT báo cáo và cách chọn hình theo giá trị ô lọc của lần chạy (vd «Cách xem»). Chọn xong vẫn phải qua <see cref="PmsReportLayoutFit"/> mới được xem bằng bản riêng.</summary>
public sealed class PmsReportLayouts
{
    private readonly Func<PmsReportValues, PmsReportLayout> _pick;

    /// <summary>Khai nhiều hình.</summary>
    /// <param name="all">Mọi hình của báo cáo (để kiểm khai báo và đăng ký mẫu).</param>
    /// <param name="pick">Chọn hình theo giá trị ô lọc; PHẢI trả một phần tử của <paramref name="all"/> và là hàm thuần.</param>
    public PmsReportLayouts(IReadOnlyList<PmsReportLayout> all, Func<PmsReportValues, PmsReportLayout> pick)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(pick);
        if (all.Count == 0) throw new ArgumentException("Báo cáo sửa được phải có ít nhất một hình.", nameof(all));
        All = all;
        _pick = pick;
    }

    /// <summary>Mọi hình của báo cáo.</summary>
    public IReadOnlyList<PmsReportLayout> All { get; }

    /// <summary>Báo cáo chỉ có một hình.</summary>
    /// <param name="layout">Hình duy nhất.</param>
    /// <returns>Danh sách một hình.</returns>
    public static PmsReportLayouts One(PmsReportLayout layout) => new([layout], _ => layout);

    /// <summary>Hình mà giá trị ô lọc của lần chạy này sẽ dựng ra.</summary>
    /// <param name="values">Giá trị ô lọc đã chuẩn hoá.</param>
    /// <returns>Hình.</returns>
    public PmsReportLayout Pick(PmsReportValues values) => _pick(values);
}
