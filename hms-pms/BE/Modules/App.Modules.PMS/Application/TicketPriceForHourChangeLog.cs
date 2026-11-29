using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng dòng nhật ký «trường: cũ → mới», MỘT dòng mỗi trường nghiệp vụ đổi (R-04-02-42, A-67): tiêu đề (loại phòng, nhóm, tên, hoạt động), mốc (giờ, bảy giá, NET), tham số (cách chọn mốc, số giờ chuyển giá ngày). Thêm = cũ trống; xoá = mới trống.
/// Hàm thuần; nhãn và dòng cờ Hoạt động dùng chung <see cref="RatePriceChangeLog"/>.
/// </summary>
public static class TicketPriceForHourChangeLog
{
    /// <summary>Hàm làm gì: dòng nhật ký khi thêm tiêu đề. Tham số: <paramref name="header"/> + tên tra cứu. Trả về: bốn dòng. Tác dụng phụ: không.</summary>
    /// <param name="header">Tiêu đề vừa thêm.</param>
    /// <param name="roomTypeName">Tên loại phòng.</param>
    /// <param name="partnerGroupName">Tên nhóm.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> HeaderCreated(TicketPriceForHour header, string? roomTypeName, string? partnerGroupName) =>
    [
        $"Loại phòng: {ChangeLogText.Empty} → {ChangeLogText.Quote(roomTypeName)}",
        $"Nhóm nguồn khách: {ChangeLogText.Empty} → {ChangeLogText.Quote(partnerGroupName)}",
        $"Tên: {ChangeLogText.Empty} → {ChangeLogText.Quote(header.Name)}",
        $"Hoạt động: {ChangeLogText.Empty} → {ChangeLogText.FlagText(header.IsActive, RatePriceChangeLog.ActiveText, RatePriceChangeLog.InactiveText)}",
    ];

    /// <summary>Hàm làm gì: dòng nhật ký khi xoá tiêu đề (giá trị mới trống). Tham số: <paramref name="header"/> + tên tra cứu. Trả về: bốn dòng. Tác dụng phụ: không.</summary>
    /// <param name="header">Tiêu đề bị xoá.</param>
    /// <param name="roomTypeName">Tên loại phòng.</param>
    /// <param name="partnerGroupName">Tên nhóm.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> HeaderDeleted(TicketPriceForHour header, string? roomTypeName, string? partnerGroupName) =>
    [
        $"Loại phòng: {ChangeLogText.Quote(roomTypeName)} → {ChangeLogText.Empty}",
        $"Nhóm nguồn khách: {ChangeLogText.Quote(partnerGroupName)} → {ChangeLogText.Empty}",
        $"Tên: {ChangeLogText.Quote(header.Name)} → {ChangeLogText.Empty}",
        $"Hoạt động: {ChangeLogText.FlagText(header.IsActive, RatePriceChangeLog.ActiveText, RatePriceChangeLog.InactiveText)} → {ChangeLogText.Empty}",
    ];

    /// <summary>Hàm làm gì: dòng nhật ký các trường ĐỔI của tiêu đề. Tham số: <paramref name="before"/> — bản đang lưu; giá trị mới. Trả về: không đổi gì ⇒ danh sách rỗng. Tác dụng phụ: không.</summary>
    /// <param name="before">Bản đang lưu (chưa gán giá trị mới).</param>
    /// <param name="name">Tên mới.</param>
    /// <param name="isActive">Cờ mới.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> HeaderChanged(TicketPriceForHour before, string name, bool isActive)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Name, name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(name)}");
        if (before.IsActive != isActive)
            lines.Add(RatePriceChangeLog.ActiveChange(before.IsActive, isActive));
        return lines;
    }

    /// <summary>Hàm làm gì: dòng nhật ký khi thêm mốc. Tham số: <paramref name="item"/>. Trả về: một dòng mỗi trường. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc vừa thêm.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> ItemCreated(TicketPriceForHourItem item)
        => Fields(item).Select(f => $"{Prefix(item)}{f.Label}: {ChangeLogText.Empty} → {f.Value}").ToList();

    /// <summary>Hàm làm gì: dòng nhật ký khi xoá mốc. Tham số: <paramref name="item"/>. Trả về: một dòng mỗi trường. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc bị xoá.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> ItemDeleted(TicketPriceForHourItem item)
        => Fields(item).Select(f => $"{Prefix(item)}{f.Label}: {f.Value} → {ChangeLogText.Empty}").ToList();

    /// <summary>Hàm làm gì: dòng nhật ký các trường ĐỔI của mốc (kể cả NET được đặt lại). Tham số: <paramref name="before"/>, <paramref name="command"/> đã kiểm. Trả về: không đổi gì ⇒ rỗng. Tác dụng phụ: không.</summary>
    /// <param name="before">Mốc đang lưu.</param>
    /// <param name="command">Lệnh sửa đã kiểm.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> ItemChanged(TicketPriceForHourItem before, TicketPriceForHourItemCommandBase command)
    {
        var after = new TicketPriceForHourItem
        {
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

    /// <summary>Hàm làm gì: dòng nhật ký khi TẠO dòng tham số (giá trị cũ trống; trường trống không ghi dòng). Tham số: <paramref name="setting"/>. Trả về: các dòng. Tác dụng phụ: không.</summary>
    /// <param name="setting">Dòng vừa tạo.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> SettingCreated(TicketPriceHourSetting setting)
    {
        var lines = new List<string> { $"Cách chọn mốc: {ChangeLogText.Empty} → {ChangeLogText.Quote(setting.HourTierMode.ToDisplayName())}" };
        if (setting.HourToDayAfterHours is not null)
            lines.Add($"Số giờ chuyển giá ngày: {ChangeLogText.Empty} → {HoursText(setting.HourToDayAfterHours)}");
        return lines;
    }

    /// <summary>Hàm làm gì: dòng nhật ký các trường tham số ĐỔI. Tham số: <paramref name="before"/>, giá trị mới. Trả về: không đổi ⇒ rỗng. Tác dụng phụ: không.</summary>
    /// <param name="before">Dòng đang lưu.</param>
    /// <param name="mode">Cách chọn mốc mới.</param>
    /// <param name="afterHours">Số giờ mới.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> SettingChanged(TicketPriceHourSetting before, EHourTierMode mode, int? afterHours)
    {
        var lines = new List<string>();
        if (before.HourTierMode != mode)
            lines.Add($"Cách chọn mốc: {ChangeLogText.Quote(before.HourTierMode.ToDisplayName())} → {ChangeLogText.Quote(mode.ToDisplayName())}");
        if (before.HourToDayAfterHours != afterHours)
            lines.Add($"Số giờ chuyển giá ngày: {HoursText(before.HourToDayAfterHours)} → {HoursText(afterHours)}");
        return lines;
    }

    /// <summary>Hàm làm gì: số giờ dạng chữ, trống khi không có. Tham số: <paramref name="hours"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    private static string HoursText(int? hours) => hours?.ToString(CultureInfo.InvariantCulture) ?? ChangeLogText.Empty;

    /// <summary>Hàm làm gì: tiền tố nhận diện mốc trong nhật ký của tiêu đề cha. Tham số: <paramref name="item"/>. Trả về: chuỗi tiền tố. Tác dụng phụ: không.</summary>
    private static string Prefix(TicketPriceForHourItem item) => $"Mốc {item.Hour} giờ · ";

    /// <summary>Hàm làm gì: các trường nghiệp vụ của mốc dạng «nhãn, giá trị chữ» theo thứ tự cố định. Tham số: <paramref name="item"/>. Trả về: danh sách. Tác dụng phụ: không.</summary>
    private static List<(string Label, string Value)> Fields(TicketPriceForHourItem item) =>
    [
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

    /// <summary>Hàm làm gì: tiền đồng có phân tách nghìn theo văn hoá bất biến. Tham số: <paramref name="value"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    private static string Money(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
