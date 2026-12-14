using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng các dòng nhật ký đổi giá trị của phụ phí đến sớm / về muộn — MỘT dòng cho mỗi trường nghiệp vụ đổi, dạng «trường: cũ → mới»; thêm: giá trị cũ trống, xoá: giá trị mới trống (R-04-03-41, A-67).
/// Dòng của mốc mang tiền tố «Mốc {loại} {giờ} giờ» vì mọi dòng ghi dưới bảng. Hàm thuần, không đụng CSDL.
/// </summary>
public static class TicketPriceEALChangeLog
{
    /// <summary>
    /// Hàm làm gì: dựng bốn dòng của lần THÊM tiêu đề (giá trị cũ trống). Tham số: <paramref name="header"/> — tiêu đề; hai tên tra cứu. Trả về: các dòng theo thứ tự Loại phòng, Nhóm nguồn khách, Tên, Hoạt động. Tác dụng phụ: không.
    /// </summary>
    /// <param name="header">Tiêu đề vừa thêm.</param>
    /// <param name="roomTypeName">Tên loại phòng.</param>
    /// <param name="partnerGroupName">Tên nhóm nguồn khách.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> HeaderCreated(TicketPriceEALCheckIn header, string? roomTypeName, string? partnerGroupName) =>
    [
        $"Loại phòng: {ChangeLogText.Empty} → {ChangeLogText.Quote(roomTypeName)}",
        $"Nhóm đối tác: {ChangeLogText.Empty} → {ChangeLogText.Quote(partnerGroupName)}",
        $"Tên: {ChangeLogText.Empty} → {ChangeLogText.Quote(header.Name)}",
        $"Hoạt động: {ChangeLogText.Empty} → {ChangeLogText.FlagText(header.IsActive, RatePriceChangeLog.ActiveText, RatePriceChangeLog.InactiveText)}",
    ];

    /// <summary>
    /// Hàm làm gì: dựng bốn dòng của lần XOÁ tiêu đề (giá trị mới trống). Tham số: <paramref name="header"/> — tiêu đề; hai tên tra cứu. Trả về: các dòng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="header">Tiêu đề bị xoá.</param>
    /// <param name="roomTypeName">Tên loại phòng.</param>
    /// <param name="partnerGroupName">Tên nhóm nguồn khách.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> HeaderDeleted(TicketPriceEALCheckIn header, string? roomTypeName, string? partnerGroupName) =>
    [
        $"Loại phòng: {ChangeLogText.Quote(roomTypeName)} → {ChangeLogText.Empty}",
        $"Nhóm đối tác: {ChangeLogText.Quote(partnerGroupName)} → {ChangeLogText.Empty}",
        $"Tên: {ChangeLogText.Quote(header.Name)} → {ChangeLogText.Empty}",
        $"Hoạt động: {ChangeLogText.FlagText(header.IsActive, RatePriceChangeLog.ActiveText, RatePriceChangeLog.InactiveText)} → {ChangeLogText.Empty}",
    ];

    /// <summary>
    /// Hàm làm gì: so tiêu đề hiện có với giá trị mới, một dòng cho mỗi trường thực sự đổi (chỉ Tên và Hoạt động sửa được). Phải gọi TRƯỚC khi gán lên entity.
    /// Tham số: <paramref name="before"/> — tiêu đề cũ; <paramref name="name"/>, <paramref name="isActive"/> — giá trị mới. Trả về: danh sách dòng (rỗng = không đổi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Tiêu đề hiện có.</param>
    /// <param name="name">Tên mới.</param>
    /// <param name="isActive">Cờ Hoạt động mới.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> HeaderChanged(TicketPriceEALCheckIn before, string name, bool isActive)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Name, name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(name)}");
        if (before.IsActive != isActive)
            lines.Add(RatePriceChangeLog.ActiveChange(before.IsActive, isActive));
        return lines;
    }

    /// <summary>Hàm làm gì: dựng các dòng của lần THÊM mốc — Loại mốc, Giờ, bảy giá, Giá NET (giá trị cũ trống). Tham số: <paramref name="item"/> — mốc vừa thêm. Trả về: các dòng. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc vừa thêm.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> ItemCreated(TicketPriceEALCheckInItem item)
        => Fields(item).Select(f => $"{Prefix(item)}{f.Label}: {ChangeLogText.Empty} → {f.Value}").ToList();

    /// <summary>Hàm làm gì: dựng các dòng của lần XOÁ mốc (giá trị mới trống). Tham số: <paramref name="item"/> — mốc bị xoá. Trả về: các dòng. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc bị xoá.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> ItemDeleted(TicketPriceEALCheckInItem item)
        => Fields(item).Select(f => $"{Prefix(item)}{f.Label}: {f.Value} → {ChangeLogText.Empty}").ToList();

    /// <summary>
    /// Hàm làm gì: so mốc hiện có với giá trị mới của lệnh sửa (cờ NET mới luôn «Có» — R-04-03-20), một dòng cho mỗi trường đổi. Phải gọi TRƯỚC khi gán lên entity; mốc đã qua <see cref="TicketPriceEALRules.ValidateTiers"/>.
    /// Tham số: <paramref name="before"/> — mốc cũ; <paramref name="command"/> — lệnh sửa. Trả về: danh sách dòng (rỗng = không đổi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Mốc hiện có.</param>
    /// <param name="command">Lệnh sửa.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> ItemChanged(TicketPriceEALCheckInItem before, TicketPriceEALTierCommand command)
    {
        // Giờ và bảy giá không đổi ⇒ mốc không bị ghi lại, kể cả mốc nạp ngoài còn trống cờ NET (R-04-03-20 «cột trống giữ nguyên»).
        if (before.Hour == command.Hour
            && before.PriceMonday == command.PriceMonday && before.PriceTuesday == command.PriceTuesday && before.PriceWednesday == command.PriceWednesday
            && before.PriceThursday == command.PriceThursday && before.PriceFriday == command.PriceFriday && before.PriceSaturday == command.PriceSaturday
            && before.PriceSunday == command.PriceSunday)
            return [];

        var after = new TicketPriceEALCheckInItem
        {
            Type = before.Type,
            Hour = command.Hour!.Value,
            PriceMonday = command.PriceMonday!.Value,
            PriceTuesday = command.PriceTuesday!.Value,
            PriceWednesday = command.PriceWednesday!.Value,
            PriceThursday = command.PriceThursday!.Value,
            PriceFriday = command.PriceFriday!.Value,
            PriceSaturday = command.PriceSaturday!.Value,
            PriceSunday = command.PriceSunday!.Value,
            IsNET = true,
        };
        return Fields(before).Zip(Fields(after))
            .Where(pair => pair.First.Value != pair.Second.Value)
            .Select(pair => $"{Prefix(before)}{pair.First.Label}: {pair.First.Value} → {pair.Second.Value}")
            .ToList();
    }

    /// <summary>Hàm làm gì: tiền tố nhận ra mốc trong nhật ký của tiêu đề. Tham số: <paramref name="item"/>. Trả về: «Mốc {loại} {giờ} giờ · ». Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc.</param>
    /// <returns>Tiền tố.</returns>
    private static string Prefix(TicketPriceEALCheckInItem item) => $"Mốc {item.Type.ToDisplayName()} {item.Hour} giờ · ";

    /// <summary>Hàm làm gì: liệt kê «nhãn, giá trị hiển thị» của mọi trường nghiệp vụ của mốc theo thứ tự cố định (R-04-03-41). Tham số: <paramref name="item"/>. Trả về: danh sách. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc.</param>
    /// <returns>Cặp nhãn / giá trị.</returns>
    private static List<(string Label, string Value)> Fields(TicketPriceEALCheckInItem item) =>
    [
        ("Loại mốc", item.Type.ToDisplayName()),
        ("Giờ", item.Hour.ToString(CultureInfo.InvariantCulture)),
        ("Giá Thứ hai", Money(item.PriceMonday)),
        ("Giá Thứ ba", Money(item.PriceTuesday)),
        ("Giá Thứ tư", Money(item.PriceWednesday)),
        ("Giá Thứ năm", Money(item.PriceThursday)),
        ("Giá Thứ sáu", Money(item.PriceFriday)),
        ("Giá Thứ bảy", Money(item.PriceSaturday)),
        ("Giá Chủ nhật", Money(item.PriceSunday)),
        ("Giá NET", item.IsNET is { } net ? ChangeLogText.FlagText(net, "Có", "Không") : ChangeLogText.Empty),
    ];

    /// <summary>Hàm làm gì: hiện số tiền đồng có phân tách nghìn, văn hoá bất biến. Tham số: <paramref name="value"/>. Trả về: chuỗi (vd «80,000»). Tác dụng phụ: không.</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string Money(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
