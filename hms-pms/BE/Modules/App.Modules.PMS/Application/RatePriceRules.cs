using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN dùng chung của các bảng giá theo mốc giờ — giá theo giờ (F-04-02) và phụ phí đến sớm / về muộn (F-04-03): miền giá, số giờ tính, số giờ cuối chưa có giá. Câu báo và mã lỗi thuộc từng module.
/// </summary>
public static class RatePriceRules
{
    /// <summary>Trần giá, số nguyên đồng (R-04-02-17, R-04-03-18).</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Hàm làm gì: kiểm giá là số nguyên đồng trong [0, <see cref="MaxPrice"/>] (R-04-02-17, R-04-03-18). Tham số: <paramref name="price"/> — giá (trống = sai). Trả về: true khi hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="price">Giá cần kiểm.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsValidPrice(decimal? price)
        => price is { } value && value >= 0 && value <= MaxPrice && decimal.Truncate(value) == value;

    /// <summary>Hàm làm gì: tính số giờ tính từ số phút đã trừ ân hạn — chia 60 làm tròn LÊN (R-04-02-34, R-04-03-33). Tham số: <paramref name="billableMinutes"/> — số phút tính (không âm). Trả về: số giờ tính (0 phút ⇒ 0). Tác dụng phụ: không.</summary>
    /// <param name="billableMinutes">Số phút tính.</param>
    /// <returns>Số giờ tính.</returns>
    public static int ChargedHours(int billableMinutes) => (billableMinutes / 60) + (billableMinutes % 60 > 0 ? 1 : 0);

    /// <summary>
    /// Hàm làm gì: tính cảnh báo thiếu mốc của một nhóm mốc (R-04-02-28, R-04-03-31) — chỉ khi tiêu đề đang bật, cách chọn mốc là <see cref="EHourTierMode.LargestNotAbove"/>, nhóm có mốc và mốc nhỏ nhất lớn hơn 1.
    /// Tham số: <paramref name="isActive"/>, <paramref name="mode"/>, <paramref name="smallestHour"/> (trống = không có mốc). Trả về: N = giờ cuối chưa có giá (mốc nhỏ nhất − 1), hoặc <c>null</c> = không cảnh báo. Tác dụng phụ: không.
    /// </summary>
    /// <param name="isActive">Tiêu đề đang bật.</param>
    /// <param name="mode">Cách chọn mốc của khách sạn.</param>
    /// <param name="smallestHour">Số giờ nhỏ nhất của các mốc.</param>
    /// <returns>Giờ cuối chưa có giá hoặc <c>null</c>.</returns>
    public static int? MissingToHour(bool isActive, EHourTierMode mode, int? smallestHour)
        => isActive && mode == EHourTierMode.LargestNotAbove && smallestHour is > 1 ? smallestHour - 1 : null;

    /// <summary>
    /// Hàm làm gì: ngoại lệ có phải XUNG ĐỘT GHI ĐỒNG THỜI không — vi phạm chỉ mục duy nhất (lõi <c>IsUniqueViolation</c>) hoặc nạn nhân deadlock 1205 (lõi <see cref="SqlConcurrencyErrors.IsDeadlock"/>).
    /// Thay helper tự viết <c>ConcurrentWriteConflict</c> trong ba module bảng giá (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03). Dùng cho: bật tiêu đề (R-04-02-12, R-04-03-12), lưu tham số giá giờ (R-04-02-34).
    /// Tham số: <paramref name="exception"/> — ngoại lệ bắt được (kể cả lồng nhiều tầng với deadlock). Trả về: true khi là vi phạm duy nhất hoặc deadlock. Tác dụng phụ: không.
    /// </summary>
    /// <param name="exception">Ngoại lệ.</param>
    /// <returns>Có phải xung đột hay không.</returns>
    public static bool IsWriteConflict(Exception exception)
        => (exception is DbUpdateException update && update.IsUniqueViolation()) || SqlConcurrencyErrors.IsDeadlock(exception);

    /// <summary>
    /// Hàm làm gì: khoá lạc quan của lệnh SỬA MỐC (A-142, Dev chốt theo đề xuất reviewer 2026-12-03 — bảng mốc không có <c>UpdatedDate</c>): giờ + bảy giá giao diện gửi lại (giá trị LÚC MỞ hộp) có khớp giá trị đang lưu không.
    /// Lệch bất kỳ cột nào, hoặc thiếu bản chụp / thiếu một trường ⇒ false ⇒ ERR-STATE. Tham số: <paramref name="expected"/> — bản chụp lúc mở; các cột đang lưu. Trả về: true khi khớp đủ tám cột. Tác dụng phụ: không.
    /// </summary>
    /// <param name="expected">Bản chụp giờ + bảy giá lúc mở hộp.</param>
    /// <param name="hour">Giờ đang lưu.</param>
    /// <param name="monday">Giá Thứ hai đang lưu.</param>
    /// <param name="tuesday">Giá Thứ ba đang lưu.</param>
    /// <param name="wednesday">Giá Thứ tư đang lưu.</param>
    /// <param name="thursday">Giá Thứ năm đang lưu.</param>
    /// <param name="friday">Giá Thứ sáu đang lưu.</param>
    /// <param name="saturday">Giá Thứ bảy đang lưu.</param>
    /// <param name="sunday">Giá Chủ nhật đang lưu.</param>
    /// <returns>true khi khớp.</returns>
    public static bool SameTier(TicketPriceItemExpected? expected, int hour, decimal monday, decimal tuesday, decimal wednesday, decimal thursday, decimal friday, decimal saturday, decimal sunday)
        => expected is not null
           && expected.Hour == hour
           && expected.PriceMonday == monday && expected.PriceTuesday == tuesday && expected.PriceWednesday == wednesday && expected.PriceThursday == thursday
           && expected.PriceFriday == friday && expected.PriceSaturday == saturday && expected.PriceSunday == sunday;
}
