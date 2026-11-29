using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng nhật ký dùng chung của các bảng giá có cờ Hoạt động — giá theo giờ (R-04-02-42) và phụ phí đến sớm / về muộn (R-04-03-41). Hàm thuần, không đụng CSDL.
/// </summary>
public static class RatePriceChangeLog
{
    /// <summary>Nhãn của cờ Hoạt động khi bật.</summary>
    public const string ActiveText = "Hoạt động";

    /// <summary>Nhãn của cờ Hoạt động khi tắt.</summary>
    public const string InactiveText = "Ngừng";

    /// <summary>Hàm làm gì: dòng nhật ký bật / tắt cờ Hoạt động. Tham số: <paramref name="from"/> / <paramref name="to"/> — giá trị cũ / mới. Trả về: «Hoạt động: cũ → mới». Tác dụng phụ: không.</summary>
    /// <param name="from">Giá trị cũ.</param>
    /// <param name="to">Giá trị mới.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string ActiveChange(bool from, bool to)
        => $"Hoạt động: {ChangeLogText.FlagText(from, ActiveText, InactiveText)} → {ChangeLogText.FlagText(to, ActiveText, InactiveText)}";
}
