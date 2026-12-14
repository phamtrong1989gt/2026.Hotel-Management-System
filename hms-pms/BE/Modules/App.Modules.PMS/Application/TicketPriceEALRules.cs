using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN (không đụng CSDL) của phụ phí đến sớm / về muộn (F-04-03): kiểm mốc của lệnh lưu, chọn mốc theo cách chọn của khách sạn, giá theo thứ, và các câu báo dùng chung giữa dịch vụ của màn và tra phụ phí. Miền giá, số giờ tính và cảnh báo thiếu mốc ở <see cref="RatePriceRules"/>.
/// </summary>
public static class TicketPriceEALRules
{
    /// <summary>Số giờ nhỏ nhất / lớn nhất của một mốc (R-04-03-15).</summary>
    public const int MinHour = 0;

    /// <summary>Số giờ lớn nhất của một mốc (R-04-03-15).</summary>
    public const int MaxHour = 24;

    /// <summary>Câu báo giá sai (R-04-03-18, PRICE_INVALID).</summary>
    public const string MsgPriceInvalid = "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999";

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
    public const string MsgPartnerGroupInvalid = "Nhóm đối tác không hợp lệ";

    /// <summary>Câu báo đổi loại phòng sau lần lưu đầu (R-04-03-8, IMMUTABLE_FIELD) — [AI đề xuất câu chữ].</summary>
    public const string MsgRoomTypeImmutable = "Không thể đổi loại phòng sau khi đã lưu";

    /// <summary>Câu báo đổi nhóm nguồn khách sau lần lưu đầu (R-04-03-8, IMMUTABLE_FIELD) — [AI đề xuất câu chữ].</summary>
    public const string MsgPartnerGroupImmutable = "Không thể đổi nhóm đối tác sau khi đã lưu";

    /// <summary>Câu báo bật tiêu đề chưa có mốc (R-04-03-10, NO_ITEMS).</summary>
    public const string MsgNoItems = "Bảng phụ phí chưa có mốc giờ — thêm ít nhất một mốc rồi mới áp dụng được";

    /// <summary>Câu báo xung đột bật cùng lúc (R-04-03-12, ACTIVE_CONFLICT).</summary>
    public const string MsgActiveConflict = "Bảng phụ phí đang áp dụng của loại phòng và nhóm đối tác này vừa đổi, hãy tải lại và thử lại";

    /// <summary>Câu báo tên trống khi sửa bảng (R-04-03-5).</summary>
    public const string MsgNameMissing = "Bạn chưa nhập tên";

    /// <summary>Câu báo bỏ mốc mà không có quyền Xoá (R-04-03-22).</summary>
    public const string MsgTierDeleteForbidden = "Bạn không có quyền xoá mốc giờ";

    /// <summary>Câu báo một mốc đã lưu bị gửi hai lần trong một lệnh.</summary>
    public const string MsgTierRepeated = "Mốc giờ bị gửi lặp — hãy tải lại rồi làm lại";

    /// <summary>Hàm làm gì: dựng câu chặn xoá khi còn bản ghi tham chiếu, nêu bảng và số lượng (R-04-03-23, IN_USE). Tham số: <paramref name="references"/> — các dòng đếm &gt; 0. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="references">Số tham chiếu theo bảng.</param>
    /// <returns>Câu báo.</returns>
    public static string InUseMessage(IReadOnlyCollection<TicketPriceEALReferenceCount> references)
        => $"Không thể xoá vì còn {references.Sum(x => x.Count)} bản ghi tham chiếu ({string.Join(", ", references.Select(x => $"{x.TableName}: {x.Count}"))})";

    /// <summary>
    /// Hàm làm gì: kiểm giá trị mọi mốc của lệnh lưu bảng (R-04-03-14…18) — che cả đường gọi trực tiếp dịch vụ (không qua ràng buộc của MVC): loại, giờ, không trùng giờ CÙNG loại, không gửi lặp một mốc, đủ bảy giá hợp lệ (mỗi phần tối đa 25 mốc là hệ quả của giờ 0..24 không trùng).
    /// Tham số: <paramref name="tiers"/> — toàn bộ mốc gửi lên. Trả về: «tên trường, câu báo» của lỗi ĐẦU TIÊN, hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="tiers">Các mốc của lệnh.</param>
    /// <returns>Lỗi đầu tiên hoặc <c>null</c>.</returns>
    public static (string Field, string Message)? ValidateTiers(IReadOnlyList<TicketPriceEALTierCommand> tiers)
    {
        var hours = new HashSet<(ETicketPriceEALCheckInItemType, int)>();
        var ids = new HashSet<int>();
        foreach (var tier in tiers)
        {
            if (tier.Type is not { } type || !Enum.IsDefined(type))
                return (nameof(tier.Type), MsgTypeInvalid);
            if (tier.Hour is not { } hour || hour < MinHour || hour > MaxHour)
                return (nameof(tier.Hour), MsgHourInvalid);
            if (!hours.Add((type, hour)))
                return (nameof(tier.Hour), MsgDuplicateHour);
            if (tier.Id is > 0 && !ids.Add(tier.Id.Value))
                return (nameof(tier.Id), MsgTierRepeated);

            (string Field, decimal? Price)[] prices =
            [
                (nameof(tier.PriceMonday), tier.PriceMonday), (nameof(tier.PriceTuesday), tier.PriceTuesday), (nameof(tier.PriceWednesday), tier.PriceWednesday),
                (nameof(tier.PriceThursday), tier.PriceThursday), (nameof(tier.PriceFriday), tier.PriceFriday), (nameof(tier.PriceSaturday), tier.PriceSaturday),
                (nameof(tier.PriceSunday), tier.PriceSunday),
            ];
            foreach (var (field, price) in prices)
                if (!RatePriceRules.IsValidPrice(price))
                    return (field, MsgPriceInvalid);
        }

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
