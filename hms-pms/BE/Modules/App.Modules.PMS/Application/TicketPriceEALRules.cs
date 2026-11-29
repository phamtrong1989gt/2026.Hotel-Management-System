using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN (không đụng CSDL) của phụ phí đến sớm / về muộn (F-04-03): kiểm lệnh mốc, chọn mốc theo cách chọn của khách sạn, giá theo thứ, và các câu báo dùng chung giữa dịch vụ tiêu đề, dịch vụ mốc và tra phụ phí. Miền giá, số giờ tính và cảnh báo thiếu mốc ở <see cref="RatePriceRules"/>.
/// </summary>
public static class TicketPriceEALRules
{
    /// <summary>Số giờ nhỏ nhất / lớn nhất của một mốc (R-04-03-15).</summary>
    public const int MinHour = 0;

    /// <summary>Số giờ lớn nhất của một mốc (R-04-03-15).</summary>
    public const int MaxHour = 24;

    /// <summary>Câu báo giá sai (R-04-03-18, PRICE_INVALID).</summary>
    public const string MsgPriceInvalid = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>Câu báo giờ sai (R-04-03-15, HOUR_INVALID).</summary>
    public const string MsgHourInvalid = "Số giờ phải là số nguyên từ 0 đến 24";

    /// <summary>Câu báo loại mốc sai (R-04-03-14, TYPE_INVALID) — [AI đề xuất câu chữ].</summary>
    public const string MsgTypeInvalid = "Loại mốc không hợp lệ";

    /// <summary>Câu báo đổi loại của mốc đã lưu (R-04-03-14, TYPE_INVALID) — [AI đề xuất câu chữ].</summary>
    public const string MsgTypeImmutable = "Không thể đổi loại của mốc giờ đã lưu";

    /// <summary>Câu báo trùng giờ trong cùng tiêu đề và loại (R-04-03-16).</summary>
    public const string MsgDuplicateHour = "Mốc giờ đã tồn tại";

    /// <summary>Câu báo trùng tên (R-04-03-6).</summary>
    public const string MsgDuplicateName = "Tên đã tồn tại";

    /// <summary>Câu báo loại phòng không thuộc khách sạn đang mở (R-04-03-2, REF_INVALID) — [AI đề xuất câu chữ].</summary>
    public const string MsgRoomTypeInvalid = "Loại phòng không hợp lệ";

    /// <summary>Câu báo nhóm nguồn khách không thuộc khách sạn đang mở (R-04-03-2, REF_INVALID) — [AI đề xuất câu chữ].</summary>
    public const string MsgPartnerGroupInvalid = "Nhóm nguồn khách không hợp lệ";

    /// <summary>Câu báo đổi loại phòng sau lần lưu đầu (R-04-03-8, IMMUTABLE_FIELD) — [AI đề xuất câu chữ].</summary>
    public const string MsgRoomTypeImmutable = "Không thể đổi loại phòng sau khi đã lưu";

    /// <summary>Câu báo đổi nhóm nguồn khách sau lần lưu đầu (R-04-03-8, IMMUTABLE_FIELD) — [AI đề xuất câu chữ].</summary>
    public const string MsgPartnerGroupImmutable = "Không thể đổi nhóm nguồn khách sau khi đã lưu";

    /// <summary>Câu báo bật tiêu đề chưa có mốc (R-04-03-10, NO_ITEMS).</summary>
    public const string MsgNoItems = "Tiêu đề chưa có mốc giờ, hãy thêm ít nhất một mốc trước khi bật Hoạt động";

    /// <summary>Câu báo xung đột bật cùng lúc (R-04-03-12, ACTIVE_CONFLICT).</summary>
    public const string MsgActiveConflict = "Tiêu đề đang bật của cặp loại phòng và nhóm nguồn khách này vừa đổi, hãy tải lại danh sách và thử lại";

    /// <summary>Hậu tố nhãn nhóm nguồn khách chưa có tiêu đề bật (R-04-03-30).</summary>
    public const string NoActivePriceSuffix = " (chưa có phụ phí)";

    /// <summary>Hàm làm gì: dựng câu chặn xoá tiêu đề còn mốc (R-04-03-22, HAS_ITEMS). Tham số: <paramref name="count"/> — tổng số mốc hai loại. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="count">Tổng số mốc.</param>
    /// <returns>Câu báo.</returns>
    public static string HasItemsMessage(int count) => $"Không thể xoá vì còn {count} mốc giờ";

    /// <summary>Hàm làm gì: dựng câu chặn xoá khi còn bản ghi tham chiếu, nêu bảng và số lượng (R-04-03-23, IN_USE). Tham số: <paramref name="references"/> — các dòng đếm &gt; 0. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="references">Số tham chiếu theo bảng.</param>
    /// <returns>Câu báo.</returns>
    public static string InUseMessage(IReadOnlyCollection<TicketPriceEALReferenceCount> references)
        => $"Không thể xoá vì còn {references.Sum(x => x.Count)} bản ghi tham chiếu ({string.Join(", ", references.Select(x => $"{x.TableName}: {x.Count}"))})";

    /// <summary>
    /// Hàm làm gì: kiểm giá trị của lệnh ghi mốc theo thứ tự loại → giờ → bảy giá (R-04-03-14/15/17/18) — che cả đường gọi trực tiếp dịch vụ (không qua ràng buộc của MVC).
    /// Tham số: <paramref name="command"/> — lệnh thêm / sửa mốc. Trả về: «tên trường, câu báo» của lỗi ĐẦU TIÊN, hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh ghi mốc.</param>
    /// <returns>Lỗi đầu tiên hoặc <c>null</c>.</returns>
    public static (string Field, string Message)? ValidateItem(TicketPriceEALCheckInItemCommandBase command)
    {
        if (command.Type is not { } type || !Enum.IsDefined(type))
            return (nameof(command.Type), MsgTypeInvalid);
        if (command.Hour is not (>= MinHour and <= MaxHour))
            return (nameof(command.Hour), MsgHourInvalid);

        (string Field, decimal? Price)[] prices =
        [
            (nameof(command.PriceMonday), command.PriceMonday), (nameof(command.PriceTuesday), command.PriceTuesday), (nameof(command.PriceWednesday), command.PriceWednesday),
            (nameof(command.PriceThursday), command.PriceThursday), (nameof(command.PriceFriday), command.PriceFriday), (nameof(command.PriceSaturday), command.PriceSaturday),
            (nameof(command.PriceSunday), command.PriceSunday),
        ];
        foreach (var (field, price) in prices)
            if (!RatePriceRules.IsValidPrice(price))
                return (field, MsgPriceInvalid);

        return null;
    }

    /// <summary>
    /// Hàm làm gì: chọn mốc áp giá trong các mốc CÙNG loại (R-04-03-34/35): vượt mốc lớn nhất ⇒ mốc lớn nhất (đánh dấu vượt); không vượt: chế độ 0 lấy mốc nhỏ nhất không nhỏ hơn số giờ tính, chế độ 1 lấy mốc lớn nhất không vượt quá.
    /// Tham số: <paramref name="items"/> — mốc cùng loại; <paramref name="chargedHours"/>; <paramref name="mode"/>. Trả về: mốc chọn (<c>null</c> = thiếu mốc, R-04-03-36) và cờ vượt mốc cao nhất. Tác dụng phụ: không.
    /// </summary>
    /// <param name="items">Các mốc cùng loại của tiêu đề đang bật.</param>
    /// <param name="chargedHours">Số giờ tính.</param>
    /// <param name="mode">Cách chọn mốc.</param>
    /// <returns>Mốc được chọn và cờ vượt.</returns>
    public static (TicketPriceEALCheckInItem? Item, bool Exceeded) SelectTier(IReadOnlyCollection<TicketPriceEALCheckInItem> items, int chargedHours, EHourTierMode mode)
    {
        if (items.Count == 0)
            return (null, false);

        var highest = items.MaxBy(x => x.Hour)!;
        if (chargedHours > highest.Hour)
            return (highest, true);

        var selected = mode == EHourTierMode.LargestNotAbove
            ? items.Where(x => x.Hour <= chargedHours).MaxBy(x => x.Hour)
            : items.Where(x => x.Hour >= chargedHours).MinBy(x => x.Hour);
        return (selected, false);
    }

    /// <summary>Hàm làm gì: lấy giá của mốc theo thứ trong tuần (R-04-03-37). Tham số: <paramref name="item"/> — mốc; <paramref name="day"/> — thứ. Trả về: giá. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc giờ.</param>
    /// <param name="day">Thứ trong tuần.</param>
    /// <returns>Giá của thứ đó.</returns>
    public static decimal PriceFor(TicketPriceEALCheckInItem item, DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => item.PriceMonday,
        DayOfWeek.Tuesday => item.PriceTuesday,
        DayOfWeek.Wednesday => item.PriceWednesday,
        DayOfWeek.Thursday => item.PriceThursday,
        DayOfWeek.Friday => item.PriceFriday,
        DayOfWeek.Saturday => item.PriceSaturday,
        _ => item.PriceSunday,
    };
}
