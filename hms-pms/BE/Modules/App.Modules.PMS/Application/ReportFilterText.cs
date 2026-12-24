namespace App.Modules.PMS.Application;

/// <summary>Chữ của các ô lọc chọn theo danh mục trong dòng «Điều kiện lọc»: in TÊN; nhật ký thao tác vẫn ghi mã.</summary>
internal static class ReportFilterText
{
    /// <summary>Hàm làm gì: nối tên của các mã đã chọn theo thứ tự tên; không chọn mã nào ⇒ «Tất cả»; mã không còn tên ⇒ giữ mã. Tác dụng phụ: không.</summary>
    /// <param name="ids">Mã đã chọn.</param>
    /// <param name="names">Id ⇒ tên.</param>
    /// <returns>Chuỗi.</returns>
    public static string Names(IEnumerable<int>? ids, IReadOnlyDictionary<int, string> names)
    {
        var chosen = (ids ?? []).Distinct().ToList();
        return chosen.Count == 0
            ? "Tất cả"
            : string.Join(", ", chosen.Select(id => names.GetValueOrDefault(id) is { Length: > 0 } name ? name : id.ToString()).Order(StringComparer.CurrentCulture));
    }
}
