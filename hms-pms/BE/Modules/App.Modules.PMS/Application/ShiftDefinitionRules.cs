using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của ca định nghĩa (MOD-10 · F-10-09) — không chạm CSDL, không đồng hồ, có test: kiểm đầu vào (R-10-09-4 / 6 / 7 / 9), cột TÍNH RA <c>IsOvernight</c> (R-10-09-7), khoảng giờ nửa mở (R-10-09-8),
/// «nhãn đổi» quyết định hộp xác nhận (R-10-09-13) và Thứ tự mặc định (R-10-09-9). Là HỢP ĐỒNG cho Mở ca (F-10-01 / module #26): <see cref="Contains"/> là định nghĩa DUY NHẤT của «ca chứa giờ H» — bên dùng KHÔNG tự tính khác.
/// </summary>
public static class ShiftDefinitionRules
{
    /// <summary>Độ dài tối đa của tên ca (cột <c>nvarchar(100)</c>; R-10-09-4).</summary>
    public const int NameMaxLength = 100;

    /// <summary>Cận dưới của Thứ tự (<c>CK_ShiftDefinition_Order</c>; R-10-09-9).</summary>
    public const int OrderMin = 0;

    /// <summary>Cận trên của Thứ tự — cũng là trần của <c>GetNextOrder</c> (R-10-09-9).</summary>
    public const int OrderMax = 9999;

    /// <summary>Tên ô báo lỗi của tên ca.</summary>
    public const string FieldName = "Name";

    /// <summary>Tên ô báo lỗi của giờ bắt đầu.</summary>
    public const string FieldStartTime = "StartTime";

    /// <summary>Tên ô báo lỗi của giờ kết thúc.</summary>
    public const string FieldEndTime = "EndTime";

    /// <summary>Tên ô báo lỗi của thứ tự.</summary>
    public const string FieldOrder = "Order";

    /// <summary>NAME_LENGTH (R-10-09-4).</summary>
    public const string MsgNameLength = "Tên ca từ 1 đến 100 ký tự.";

    /// <summary>TIME_INVALID (R-10-09-6).</summary>
    public const string MsgTimeInvalid = "Giờ phải từ 00:00 đến 23:59.";

    /// <summary>TIME_EQUAL (R-10-09-7).</summary>
    public const string MsgTimeEqual = "Giờ kết thúc phải khác giờ bắt đầu.";

    /// <summary>ORDER_INVALID (R-10-09-9).</summary>
    public const string MsgOrderInvalid = "Thứ tự phải là số nguyên từ 0 đến 9999.";

    /// <summary>Hàm làm gì: tên ca đã BỎ khoảng trắng đầu / cuối (R-10-09-4). Tham số: <paramref name="name"/> — chuỗi thô (có thể null). Trả về: chuỗi đã cắt (rỗng khi null). Tác dụng phụ: không.</summary>
    /// <param name="name">Tên thô.</param>
    /// <returns>Tên đã cắt.</returns>
    public static string NormalizeName(string? name) => (name ?? string.Empty).Trim();

    /// <summary>
    /// Hàm làm gì: đọc giờ dạng «HH:mm» (cũng nhận «H:mm»): giờ 0..23, phút đúng hai chữ số 00..59, KHÔNG giây, KHÔNG chữ khác (R-10-09-6).
    /// Tham số: <paramref name="text"/> — chuỗi giờ; <paramref name="time"/> — giờ đọc được (giây luôn 0). Trả về: <c>true</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chuỗi giờ.</param>
    /// <param name="time">Giờ đọc được.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool TryParseTime(string? text, out TimeOnly time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var parts = text.Trim().Split(':');
        if (parts.Length != 2 || parts[0].Length is < 1 or > 2 || parts[1].Length != 2)
            return false;
        if (!parts[0].All(char.IsAsciiDigit) || !parts[1].All(char.IsAsciiDigit))
            return false;
        var hour = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var minute = int.Parse(parts[1], CultureInfo.InvariantCulture);
        if (hour > 23 || minute > 59)
            return false;
        time = new TimeOnly(hour, minute);
        return true;
    }

    /// <summary>Hàm làm gì: giờ dạng «HH:mm» (24 giờ, văn hoá bất biến) cho DTO / nhật ký / xuất Excel. Tham số: <paramref name="time"/> — giờ. Trả về: chuỗi «HH:mm». Tác dụng phụ: không.</summary>
    /// <param name="time">Giờ.</param>
    /// <returns>Chuỗi «HH:mm».</returns>
    public static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: ca qua nửa đêm ⇔ giờ kết thúc NHỎ HƠN giờ bắt đầu (R-10-09-7; hai giờ bằng nhau bị chặn ở <see cref="Validate"/>). Tham số: hai giờ. Trả về: <c>true</c> khi qua nửa đêm. Tác dụng phụ: không.</summary>
    /// <param name="start">Giờ bắt đầu.</param>
    /// <param name="end">Giờ kết thúc.</param>
    /// <returns>Qua nửa đêm hay không.</returns>
    public static bool IsOvernight(TimeOnly start, TimeOnly end) => end < start;

    /// <summary>
    /// Hàm làm gì: ca CÓ chứa giờ <paramref name="hour"/> không — khoảng NỬA MỞ [bắt đầu, kết thúc) (R-10-09-8): ca thường chứa H khi <c>bắt đầu ≤ H &lt; kết thúc</c>; ca qua nửa đêm chứa H khi <c>H ≥ bắt đầu</c> hoặc <c>H &lt; kết thúc</c>.
    /// Tham số: giờ bắt đầu, giờ kết thúc, giờ cần xét. Trả về: <c>true</c> khi chứa. Tác dụng phụ: không. Dùng cho gợi ý chọn sẵn ca ở Mở ca (F-10-01).
    /// </summary>
    /// <param name="start">Giờ bắt đầu.</param>
    /// <param name="end">Giờ kết thúc.</param>
    /// <param name="hour">Giờ cần xét.</param>
    /// <returns>Chứa hay không.</returns>
    public static bool Contains(TimeOnly start, TimeOnly end, TimeOnly hour)
        => IsOvernight(start, end) ? hour >= start || hour < end : start <= hour && hour < end;

    /// <summary>Hàm làm gì: Thứ tự điền sẵn = lớn nhất hiện có + 1, chưa có ca nào ⇒ 1, trần 9999 (R-10-09-9). Tham số: <paramref name="max"/> — Order lớn nhất hiện có hoặc null. Trả về: Thứ tự mặc định. Tác dụng phụ: không.</summary>
    /// <param name="max">Order lớn nhất hiện có.</param>
    /// <returns>Thứ tự mặc định.</returns>
    public static int NextOrder(int? max) => max is null ? 1 : Math.Min(max.Value + 1, OrderMax);

    /// <summary>
    /// Hàm làm gì: kiểm đầu vào của Thêm / Sửa theo thứ tự Tên → Giờ bắt đầu → Giờ kết thúc → hai giờ khác nhau → Thứ tự (R-10-09-4 / 6 / 7 / 9) — lỗi ĐẦU TIÊN thắng.
    /// Tham số: tên thô; hai chuỗi giờ; <paramref name="order"/> — Thứ tự gửi lên; <paramref name="orderRequired"/> — <c>true</c> ở lệnh SỬA (bỏ trống bị từ chối), <c>false</c> ở lệnh THÊM (bỏ trống ⇒ máy chủ đặt mặc định); ba tham số <c>out</c> — giá trị đã chuẩn hoá khi hợp lệ.
    /// Trả về: lỗi (ô + câu SRS) hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="name">Tên thô.</param>
    /// <param name="startText">Giờ bắt đầu «HH:mm».</param>
    /// <param name="endText">Giờ kết thúc «HH:mm».</param>
    /// <param name="order">Thứ tự gửi lên.</param>
    /// <param name="orderRequired">Thứ tự có bắt buộc không.</param>
    /// <param name="cleanName">Tên đã cắt khoảng trắng.</param>
    /// <param name="start">Giờ bắt đầu đã đọc.</param>
    /// <param name="end">Giờ kết thúc đã đọc.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static ShiftDefinitionInputError? Validate(string? name, string? startText, string? endText, int? order, bool orderRequired,
        out string cleanName, out TimeOnly start, out TimeOnly end)
    {
        cleanName = NormalizeName(name);
        start = default;
        end = default;

        if (cleanName.Length is 0 or > NameMaxLength)
            return new ShiftDefinitionInputError(FieldName, MsgNameLength);
        if (!TryParseTime(startText, out start))
            return new ShiftDefinitionInputError(FieldStartTime, MsgTimeInvalid);
        if (!TryParseTime(endText, out end))
            return new ShiftDefinitionInputError(FieldEndTime, MsgTimeInvalid);
        if (start == end)
            return new ShiftDefinitionInputError(FieldEndTime, MsgTimeEqual);
        if (order is null ? orderRequired : order < OrderMin || order > OrderMax)
            return new ShiftDefinitionInputError(FieldOrder, MsgOrderInvalid);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: lần sửa này có đổi NHÃN của ca không — đổi Tên (so từng ký tự), Giờ bắt đầu hoặc Giờ kết thúc (R-10-09-13); chỉ đổi Thứ tự thì KHÔNG. Quyết định có đòi <c>ConfirmUsed</c> khi ca đã được chọn.
    /// Tham số: <paramref name="before"/> — ca hiện có; ba giá trị mới đã chuẩn hoá. Trả về: <c>true</c> khi nhãn đổi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Ca hiện có.</param>
    /// <param name="name">Tên mới.</param>
    /// <param name="start">Giờ bắt đầu mới.</param>
    /// <param name="end">Giờ kết thúc mới.</param>
    /// <returns>Nhãn có đổi không.</returns>
    public static bool LabelChanged(ShiftDefinition before, string name, TimeOnly start, TimeOnly end)
        => !string.Equals(before.Name, name, StringComparison.Ordinal) || before.StartTime != start || before.EndTime != end;
}
