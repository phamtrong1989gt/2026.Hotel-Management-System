using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng, câu báo và các hàm THUẦN của giá theo giờ (F-04-02): kiểm mốc (R-04-02-14/16/17), chọn mốc (R-04-02-35), giá theo thứ (R-04-02-36), chuyển giá ngày (R-04-02-37), câu cảnh báo (R-04-02-33).
/// Số giờ tính (R-04-02-34), miền giá (R-04-02-17) và số giờ thiếu mốc (R-04-02-28) trùng công thức với phụ phí nên dùng hàm CHUNG của <see cref="RatePriceRules"/>, không chép.
/// </summary>
public static class TicketPriceForHourRules
{
    /// <summary>Số giờ nhỏ nhất của mốc (R-04-02-14).</summary>
    public const int MinHour = 0;

    /// <summary>Số giờ lớn nhất của mốc (R-04-02-14).</summary>
    public const int MaxHour = 24;

    /// <summary>Giá trị nhỏ nhất của «Chuyển giá ngày sau N giờ» (R-04-02-30).</summary>
    public const int MinToDayAfterHours = 1;

    /// <summary>Giá trị lớn nhất của «Chuyển giá ngày sau N giờ» (R-04-02-30).</summary>
    public const int MaxToDayAfterHours = 24;

    /// <summary>Số cặp (loại phòng, nhóm) thiếu giá ngày được liệt kê tối đa trong cảnh báo (R-04-02-33).</summary>
    public const int MaxWarningPairs = 10;

    /// <summary>Câu lỗi giá (R-04-02-17).</summary>
    public const string MsgPriceInvalid = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>Câu lỗi số giờ (R-04-02-14).</summary>
    public const string MsgHourInvalid = "Số giờ phải là số nguyên từ 0 đến 24";

    /// <summary>Câu lỗi trùng mốc (R-04-02-15).</summary>
    public const string MsgDuplicateHour = "Mốc giờ đã tồn tại";

    /// <summary>Câu lỗi trùng tên (R-04-02-6).</summary>
    public const string MsgDuplicateName = "Tên đã tồn tại";

    /// <summary>Loại phòng thiếu hoặc không hợp lệ (R-04-02-2/7). [AI-PROPOSED] câu chữ.</summary>
    public const string MsgRoomTypeInvalid = "Loại phòng không hợp lệ";

    /// <summary>Nhóm nguồn khách thiếu hoặc không hợp lệ (R-04-02-2/7). [AI-PROPOSED] câu chữ.</summary>
    public const string MsgPartnerGroupInvalid = "Nhóm đối tác không hợp lệ";

    /// <summary>Đổi loại phòng sau lần lưu đầu (R-04-02-8). [AI-PROPOSED] câu chữ.</summary>
    public const string MsgRoomTypeImmutable = "Không thể đổi loại phòng sau khi đã lưu";

    /// <summary>Đổi nhóm sau lần lưu đầu (R-04-02-8). [AI-PROPOSED] câu chữ.</summary>
    public const string MsgPartnerGroupImmutable = "Không thể đổi nhóm đối tác sau khi đã lưu";

    /// <summary>Bật khi chưa có mốc (R-04-02-10).</summary>
    public const string MsgNoItems = "Tiêu đề chưa có mốc giờ, hãy thêm ít nhất một mốc trước khi bật Hoạt động";

    /// <summary>Xung đột khi hai người bật cùng lúc (R-04-02-12).</summary>
    public const string MsgActiveConflict = "Tiêu đề đang bật của cặp loại phòng và nhóm đối tác này vừa đổi, hãy tải lại danh sách và thử lại";

    /// <summary>Cách chọn mốc ngoài 0 / 1 (R-04-02-31).</summary>
    public const string MsgTierModeInvalid = "Cách chọn mốc không hợp lệ";

    /// <summary>Số giờ chuyển giá ngày ngoài 1..24 (R-04-02-31).</summary>
    public const string MsgToDayHoursInvalid = "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24";

    /// <summary>Hai người cùng lưu tham số lần đầu. [AI-PROPOSED] câu chữ.</summary>
    public const string MsgSettingConflict = "Tham số giá giờ vừa được người khác lưu, hãy tải lại và thử lại";

    /// <summary>Câu khi khách sạn của hộp Tham số giá giờ khác khách sạn đang làm việc (A-142(4) — Dev chốt: chốt thứ hai ở máy chủ; giao diện đã chặn bằng <c>hotelChanged</c>).</summary>
    public const string MsgSettingHotelChanged = "Khách sạn đang làm việc đã đổi — đóng hộp này rồi mở lại từ danh sách (không lưu tham số của khách sạn cũ)";

    /// <summary>Câu khi lệnh lưu Tham số giá giờ thiếu khách sạn của hộp (A-143 — HotelId bắt buộc). [AI-PROPOSED] câu chữ.</summary>
    public const string MsgSettingHotelMissing = "Thiếu khách sạn của hộp tham số — đóng hộp này rồi mở lại từ danh sách";

    /// <summary>Hậu tố của nhóm đang Sử dụng chưa có tiêu đề giá giờ đang bật nào (R-04-02-29).</summary>
    public const string NoActivePriceSuffix = " (chưa có giá giờ)";

    /// <summary>Hàm làm gì: câu chặn xoá tiêu đề còn mốc (R-04-02-21). Tham số: <paramref name="count"/> — số mốc. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="count">Số mốc còn lại.</param>
    /// <returns>Câu báo.</returns>
    public static string HasItemsMessage(int count) => $"Không thể xoá vì còn {count} mốc giờ";

    /// <summary>Hàm làm gì: câu chặn xoá còn bản ghi tham chiếu, nêu bảng và số lượng (R-04-02-22). Tham số: <paramref name="references"/>. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="references">Số tham chiếu theo bảng (mỗi số &gt; 0).</param>
    /// <returns>Câu báo.</returns>
    public static string InUseMessage(IReadOnlyCollection<TicketPriceForHourReferenceCount> references)
        => $"Không thể xoá vì còn {references.Sum(x => x.Count)} bản ghi tham chiếu ({string.Join(", ", references.Select(x => $"{x.TableName}: {x.Count}"))})";

    /// <summary>Hàm làm gì: câu cảnh báo cặp đang bật giá giờ chưa có giá ngày (R-04-02-33 a). Tham số: <paramref name="pairCount"/>, <paramref name="afterHours"/> — N. Trả về: câu cảnh báo. Tác dụng phụ: không.</summary>
    /// <param name="pairCount">Số cặp.</param>
    /// <param name="afterHours">Số giờ chuyển giá ngày.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MissingDayPriceMessage(int pairCount, int afterHours)
        => $"Có {pairCount} cặp đang bật giá giờ nhưng chưa có giá ngày: khách ở lâu đến mức vượt mốc cao nhất của cặp đủ {afterHours} giờ sẽ bị báo thiếu giá ngày";

    /// <summary>
    /// Hàm làm gì: kiểm giá trị của một lệnh mốc (phòng khi đường gọi không qua bộ kiểm của API): giờ 0..24, đủ bảy giá nguyên đồng (R-04-02-14/16/17).
    /// Tham số: <paramref name="command"/>. Trả về: «tên trường, câu báo» của lỗi đầu tiên hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh Thêm / Sửa mốc.</param>
    /// <returns>Lỗi đầu tiên.</returns>
    public static (string Field, string Message)? ValidateItem(TicketPriceForHourItemCommandBase command)
    {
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
    /// Hàm làm gì: chọn mốc khi số giờ tính KHÔNG vượt mốc cao nhất (R-04-02-35): số giờ tính 0 ⇒ mốc nhỏ nhất ở cả hai chế độ; chế độ 0 ⇒ mốc nhỏ nhất không nhỏ hơn số giờ tính; chế độ 1 ⇒ mốc lớn nhất không vượt quá (không có ⇒ <c>null</c>).
    /// Tham số: <paramref name="items"/> — mốc của tiêu đề đang bật; <paramref name="chargedHours"/>; <paramref name="mode"/>. Trả về: mốc hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="items">Các mốc.</param>
    /// <param name="chargedHours">Số giờ tính.</param>
    /// <param name="mode">Cách chọn mốc.</param>
    /// <returns>Mốc được chọn.</returns>
    public static TicketPriceForHourItem? SelectTier(IReadOnlyCollection<TicketPriceForHourItem> items, int chargedHours, EHourTierMode mode)
    {
        if (chargedHours == 0)
            return items.MinBy(x => x.Hour);

        return mode == EHourTierMode.LargestNotAbove
            ? items.Where(x => x.Hour <= chargedHours).MaxBy(x => x.Hour)
            : items.Where(x => x.Hour >= chargedHours).MinBy(x => x.Hour);
    }

    /// <summary>
    /// Hàm làm gì: cho biết giá giờ có chuyển sang giá ngày không — chỉ khi khách sạn đặt N và số giờ tính vượt mốc cao nhất từ N giờ trở lên (R-04-02-37 c).
    /// Tham số: <paramref name="chargedHours"/>, <paramref name="highestHour"/>, <paramref name="afterHours"/> — N (trống = không chuyển). Trả về: true khi chuyển. Tác dụng phụ: không.
    /// </summary>
    /// <param name="chargedHours">Số giờ tính.</param>
    /// <param name="highestHour">Mốc cao nhất.</param>
    /// <param name="afterHours">Tham số chuyển giá ngày.</param>
    /// <returns>Có chuyển hay không.</returns>
    public static bool SwitchesToDayPrice(int chargedHours, int highestHour, int? afterHours)
        => afterHours is { } hours && chargedHours - highestHour >= hours;

    /// <summary>Hàm làm gì: giá của mốc theo thứ trong tuần (R-04-02-36). Tham số: <paramref name="item"/>, <paramref name="day"/>. Trả về: giá. Tác dụng phụ: không.</summary>
    /// <param name="item">Mốc.</param>
    /// <param name="day">Thứ.</param>
    /// <returns>Giá của thứ đó.</returns>
    public static decimal PriceFor(TicketPriceForHourItem item, DayOfWeek day) => day switch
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
