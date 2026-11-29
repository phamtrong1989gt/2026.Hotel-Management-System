using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phép tính THUẦN của Sao chép giá ngày (R-04-01-31…35): ghép ô nguồn với ô đích theo độ lệch ngày, tính giá mới (làm tròn nửa lên về đồng nguyên), xếp trạng thái từng ô theo đúng thứ tự và băm toàn bảng.
/// Không đọc / ghi CSDL — Xem trước và Áp dụng sao chép cùng gọi nên hai bước luôn tính một kiểu.
/// </summary>
public static class DayPriceCopyPlanner
{
    /// <summary>
    /// Hàm làm gì: tính giá mới từ giá nguồn theo cách điều chỉnh (R-04-01-32; làm tròn nửa lên, ra xa 0, về đồng nguyên — DC-04).
    /// Tham số: <paramref name="sourcePrice"/> — giá nguồn; <paramref name="mode"/> — cách điều chỉnh; <paramref name="direction"/> — cộng / trừ; <paramref name="value"/> — phần trăm hoặc số tiền (bỏ qua khi không điều chỉnh).
    /// Trả về: giá mới (có thể âm hoặc vượt trần — nơi gọi xếp trạng thái lỗi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="sourcePrice">Giá nguồn.</param>
    /// <param name="mode">Cách điều chỉnh.</param>
    /// <param name="direction">Hướng điều chỉnh.</param>
    /// <param name="value">Giá trị điều chỉnh.</param>
    /// <returns>Giá mới đã làm tròn.</returns>
    public static decimal ComputePrice(decimal sourcePrice, EDayPriceAdjustMode mode, EDayPriceAdjustDirection direction, decimal value)
    {
        var sign = direction == EDayPriceAdjustDirection.Subtract ? -1m : 1m;
        var raw = mode switch
        {
            EDayPriceAdjustMode.Percent => sourcePrice * (100m + sign * value) / 100m,
            EDayPriceAdjustMode.Amount => sourcePrice + sign * value,
            _ => sourcePrice,
        };
        return Math.Round(raw, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Hàm làm gì: dựng toàn bảng sao chép — mỗi cặp (loại phòng, ngày nguồn) một ô, xếp theo Id loại phòng rồi ngày đích tăng dần (R-04-01-31, 35).
    /// Tham số: <paramref name="roomTypeIds"/> — loại phòng đã chọn; <paramref name="sourceFrom"/> / <paramref name="days"/> — ngày đầu và số ngày của khoảng nguồn; <paramref name="targetFrom"/> — ngày đầu khoảng đích;
    /// <paramref name="mode"/> / <paramref name="direction"/> / <paramref name="value"/> — điều chỉnh; <paramref name="overwrite"/> — xử lý ô đích đã có giá; <paramref name="source"/> / <paramref name="target"/> — ô giá hiện có theo (loại phòng, ngày).
    /// Trả về: danh sách ô đã xếp trạng thái. Tác dụng phụ: không (không sửa thực thể truyền vào).
    /// </summary>
    /// <param name="roomTypeIds">Loại phòng đã chọn.</param>
    /// <param name="sourceFrom">Ngày đầu khoảng nguồn.</param>
    /// <param name="days">Số ngày của khoảng.</param>
    /// <param name="targetFrom">Ngày đầu khoảng đích.</param>
    /// <param name="mode">Cách điều chỉnh.</param>
    /// <param name="direction">Hướng điều chỉnh.</param>
    /// <param name="value">Giá trị điều chỉnh.</param>
    /// <param name="overwrite">Xử lý ô đích đã có giá.</param>
    /// <param name="source">Ô giá nguồn.</param>
    /// <param name="target">Ô giá đích.</param>
    /// <returns>Toàn bảng sao chép.</returns>
    public static List<DayPriceCopyPlanCell> Build(
        IReadOnlyCollection<int> roomTypeIds,
        DateTime sourceFrom,
        int days,
        DateTime targetFrom,
        EDayPriceAdjustMode mode,
        EDayPriceAdjustDirection direction,
        decimal value,
        EDayPriceOverwriteMode overwrite,
        IReadOnlyDictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay> source,
        IReadOnlyDictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay> target)
    {
        var cells = new List<DayPriceCopyPlanCell>(roomTypeIds.Count * days);
        foreach (var roomTypeId in roomTypeIds.Distinct().OrderBy(x => x))
        {
            for (var offset = 0; offset < days; offset++)
            {
                var sourceDate = sourceFrom.Date.AddDays(offset);
                var targetDate = targetFrom.Date.AddDays(offset);
                source.TryGetValue((roomTypeId, sourceDate), out var from);
                target.TryGetValue((roomTypeId, targetDate), out var to);
                var (newPrice, status) = Classify(from, to, mode, direction, value, overwrite);
                cells.Add(new DayPriceCopyPlanCell(roomTypeId, sourceDate, targetDate, from?.Price, to?.Price, newPrice, status));
            }
        }

        return cells;
    }

    /// <summary>
    /// Hàm làm gì: mã băm SHA-256 của TOÀN bảng (mọi trang) cùng nhóm nguồn và đích — đổi một giá nguồn, giá đích, giá mới hoặc trạng thái đều đổi mã (R-04-01-37).
    /// Tham số: <paramref name="sourceGroupId"/> / <paramref name="targetGroupId"/> — hai nhóm; <paramref name="cells"/> — toàn bảng theo thứ tự của <c>Build</c>. Trả về: chuỗi hex 64 ký tự. Tác dụng phụ: không.
    /// </summary>
    /// <param name="sourceGroupId">Nhóm nguồn.</param>
    /// <param name="targetGroupId">Nhóm đích.</param>
    /// <param name="cells">Toàn bảng.</param>
    /// <returns>Mã băm.</returns>
    public static string Digest(int sourceGroupId, int targetGroupId, IEnumerable<DayPriceCopyPlanCell> cells)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"{sourceGroupId}|{targetGroupId}\n");
        foreach (var cell in cells)
            text.Append(CultureInfo.InvariantCulture, $"{cell.RoomTypeId}|{DayPriceRules.IsoDate(cell.SourceDate)}|{DayPriceRules.IsoDate(cell.TargetDate)}|{Canonical(cell.SourcePrice)}|{Canonical(cell.TargetPrice)}|{Canonical(cell.NewPrice)}|{cell.Status}\n");

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>
    /// Hàm làm gì: xếp trạng thái MỘT ô theo đúng thứ tự R-04-01-34, dừng ở trạng thái đầu tiên khớp.
    /// Tham số: <paramref name="from"/> — ô nguồn (có thể trống); <paramref name="to"/> — ô đích (có thể trống); còn lại là tham số điều chỉnh. Trả về: giá mới và mã trạng thái. Tác dụng phụ: không.
    /// </summary>
    private static (decimal? NewPrice, string Status) Classify(
        TicketPriceForDay? from,
        TicketPriceForDay? to,
        EDayPriceAdjustMode mode,
        EDayPriceAdjustDirection direction,
        decimal value,
        EDayPriceOverwriteMode overwrite)
    {
        // [Rule] (1) Nguồn chưa có bản ghi ⇒ bỏ qua: không ghi 0, không xoá đích (R-04-01-31).
        if (from is null) return (null, DayPriceCopyStatus.SkipSourceEmpty);
        // [Rule] (2) Chế độ Bỏ qua và đích đã có ⇒ chưa tính giá mới nên không thể lỗi.
        if (overwrite == EDayPriceOverwriteMode.SkipExisting && to is not null) return (null, DayPriceCopyStatus.SkipTargetHasPrice);

        // [Rule] (3) Tính giá mới rồi mới kiểm miền.
        var price = ComputePrice(from.Price, mode, direction, value);
        if (price < 0m) return (price, DayPriceCopyStatus.ErrorNegative);
        if (price > DayPriceRules.MaxPrice) return (price, DayPriceCopyStatus.ErrorOverMax);

        // [Rule] (4) Ghi đè nhưng giá bằng giá hiện có và cờ NET đã true ⇒ không đổi (R-04-01-33).
        if (overwrite == EDayPriceOverwriteMode.Overwrite && to is not null && to.Price == price && to.IsNET == true)
            return (price, DayPriceCopyStatus.SkipUnchanged);

        // [Rule] (5) Còn lại: tạo mới hoặc cập nhật.
        return (price, to is null ? DayPriceCopyStatus.Create : DayPriceCopyStatus.Update);
    }

    /// <summary>Hàm làm gì: dạng chữ cố định của một giá trong mã băm (không phụ thuộc số chữ số thập phân của kiểu <c>decimal</c>).</summary>
    private static string Canonical(decimal? price)
        => price?.ToString("0.##", CultureInfo.InvariantCulture) ?? "-";
}
