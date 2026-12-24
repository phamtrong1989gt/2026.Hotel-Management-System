using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng các dòng NHẬT KÝ của khách sạn (adm.Log) theo A-67: MỘT dòng cho MỖI trường thực sự đổi, <c>Action</c> = «trường: cũ → mới» (R-02-01-26). <see cref="Capture"/> chụp giá trị TRƯỚC khi ghi đè entity, <see cref="Diff"/> so với sau khi ghi đè.
/// <para><b>So sánh bằng GIÁ TRỊ GỐC (<see cref="Field.Raw"/>), KHÔNG bằng chữ hiển thị:</b> chữ hiển thị (<see cref="Field.Display"/>) bị cắt gọn ≤ 120 ký tự và đổi xuống dòng thành dấu cách để vừa cột <c>Action</c> (≤ 1000) — nếu so chuỗi đã cắt thì đổi chỉ ở phần bị cắt
/// (địa chỉ, điều khoản…) hoặc chỉ đổi xuống dòng ⇒ «không trường nào đổi» ⇒ Sửa KHÔNG lưu mà vẫn báo thành công (MẤT SỬA lặng lẽ). <see cref="Display"/> CHỈ dùng để in dòng nhật ký.</para>
/// Trường được ghi nhật ký: mọi cột nghiệp vụ của tab 1 + <c>DepartmentMappingId</c> khi đổi Code — KHÔNG gồm cờ xác nhận / ngày hệ thống / lý do (không phải cột — module.yaml notes.audit).
/// </summary>
public static class HotelChangeLog
{
    private const string Empty = "(trống)";
    private const int ClipLength = 120;

    /// <summary>Một trường được ghi nhật ký tại một thời điểm: nhãn, GIÁ TRỊ GỐC (để so sánh) và chữ hiển thị (để in).</summary>
    /// <param name="Label">Nhãn tiếng Việt của trường.</param>
    /// <param name="Raw">Giá trị gốc đúng kiểu (chuỗi nguyên văn, int?, decimal?, bool?, bool) — so bằng <see cref="object.Equals(object?, object?)"/>.</param>
    /// <param name="Display">Chữ hiển thị trong dòng nhật ký (có thể đã cắt gọn).</param>
    public sealed record Field(string Label, object? Raw, string Display);

    /// <summary>
    /// Hàm làm gì: chụp (nhãn, giá trị gốc, chữ hiển thị) của MỌI trường được ghi nhật ký của khách sạn lúc này. Tham số: <paramref name="hotel"/> — entity. Trả về: danh sách theo thứ tự cố định (cùng thứ tự mọi lần gọi).
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotel">Entity cần chụp.</param>
    /// <returns>Các trường đã chụp.</returns>
    public static List<Field> Capture(Hotel hotel) =>
    [
        Text("Mã", hotel.Code),
        Text("Tên", hotel.Name),
        new("Id đơn vị (DepartmentMappingId)", hotel.DepartmentMappingId, hotel.DepartmentMappingId.ToString(CultureInfo.InvariantCulture)),
        Text("Mã số thuế", hotel.TaxCode),
        Text("Địa chỉ", hotel.Address),
        Text("Điện thoại", hotel.Phone),
        Text("Email", hotel.Email),
        Text("Fax", hotel.Fax),
        Text("Tên công ty", hotel.CompanyName),
        Text("Tiêu đề báo cáo dòng 1", hotel.CompanyReportTitle1),
        Text("Tiêu đề báo cáo dòng 2", hotel.CompanyReportTitle2),
        Text("Đường dẫn logo (cũ)", hotel.Logo),
        Text("Giờ nhận phòng chuẩn", hotel.SettingCheckInTime),
        Text("Giờ trả phòng chuẩn", hotel.SettingCheckOutTime),
        Number("Phút ân hạn", hotel.MinutesBlock),
        Number("Số phòng tối đa mỗi đơn", hotel.MaxRoomsPerReservation),
        Number("Cỡ lô xử lý", hotel.BatchChunkSize),
        Number("Thời hạn mỗi kiểm tra (giây)", hotel.GateCheckTimeoutSeconds),
        Number("Số giờ giữ tệp nhập khách", hotel.GuestImportFileRetentionHours),
        Number("Giới hạn đặt vượt tồn", hotel.OverbookingLimit),
        Number("Phút đệm dọn phòng", hotel.CleaningBufferMinutes),
        Switch("Đặt lại buồng phòng khi chốt ngày", hotel.ResetHousekeepingOnDayClose),
        Switch("Đền bù phải có khiếu nại", hotel.CompensationRequiresComplaint),
        Number("Mở lại ngày trong vòng (giờ)", hotel.ReopenDayWithinHours),
        Number("Thời hạn cả lần chạy (giây)", hotel.GateRunTimeoutSeconds),
        Number("Số ngày rà soát tối đa", hotel.DataScanMaxDays),
        Number("Hoàn tác Check-in trong vòng (phút)", hotel.CheckInUndoWithinMinutes),
        Text("Điều khoản chung", hotel.BookingTerms),
        Number("Số năm lưu đơn", hotel.ReservationRetentionYears),
        new("Phí dịch vụ mặc định", hotel.DefaultServiceCharge, Percent(hotel.DefaultServiceCharge)),
        new("Thuế mặc định", hotel.DefaultTaxRate, Percent(hotel.DefaultTaxRate)),
        new("Trạng thái", hotel.Status, StatusText(hotel.Status)),
    ];

    /// <summary>
    /// Hàm làm gì: so hai bản chụp (cùng thứ tự) bằng GIÁ TRỊ GỐC và dựng MỘT dòng «trường: cũ → mới» (in bằng chữ hiển thị) cho mỗi trường khác nhau. Tham số: <paramref name="before"/> — chụp trước; <paramref name="after"/> — chụp sau.
    /// Trả về: các dòng nhật ký; rỗng = không trường nào đổi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Bản chụp trước khi ghi đè.</param>
    /// <param name="after">Bản chụp sau khi ghi đè.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Diff(List<Field> before, List<Field> after)
    {
        var lines = new List<string>();
        for (var i = 0; i < before.Count; i++)
            if (!Equals(before[i].Raw, after[i].Raw))   // GIÁ TRỊ GỐC (chuỗi: so thứ tự ký tự, phân biệt hoa thường — object.Equals) — KHÔNG so chữ hiển thị đã cắt
                lines.Add($"{before[i].Label}: {before[i].Display} → {after[i].Display}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của ẢNH LOGO — chỉ nói «đã đặt» (lần đầu) / «đã đổi» / «đã xoá», TUYỆT ĐỐI không ghi nội dung ảnh (decisions #29; ảnh là chuỗi dài, không phải dữ liệu để đọc trong nhật ký). So bằng chuỗi gốc từng ký tự.
    /// Tham số: <paramref name="before"/> — ảnh đang lưu; <paramref name="after"/> — ảnh sẽ lưu. Trả về: dòng nhật ký, hoặc <c>null</c> khi không đổi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Ảnh logo đang lưu (null = chưa có).</param>
    /// <param name="after">Ảnh logo sẽ lưu (null = không có).</param>
    /// <returns>Dòng nhật ký hoặc <c>null</c>.</returns>
    public static string? LogoLine(string? before, string? after)
    {
        var old = string.IsNullOrEmpty(before) ? null : before;   // rỗng và null cùng nghĩa «không có logo»
        var now = string.IsNullOrEmpty(after) ? null : after;
        if (string.Equals(old, now, StringComparison.Ordinal)) return null;
        if (old is null) return "Logo: đã đặt";
        return now is null ? "Logo: đã xoá" : "Logo: đã đổi";
    }

    /// <summary>Hàm làm gì: hiện trạng thái Sử dụng / Ngừng sử dụng trong dòng nhật ký. Tham số: <paramref name="status"/> — cờ. Trả về: chữ tiếng Việt.</summary>
    /// <param name="status">Cờ trạng thái.</param>
    /// <returns>«Sử dụng» hoặc «Ngừng sử dụng».</returns>
    public static string StatusText(bool status) => status ? "Sử dụng" : "Ngừng sử dụng";

    /// <summary>Hàm làm gì: hiện cờ Bật / Tắt (null đọc là «(trống)»). Tham số: <paramref name="value"/> — cờ. Trả về: chữ tiếng Việt.</summary>
    /// <param name="value">Cờ Bật / Tắt.</param>
    /// <returns>«Bật», «Tắt» hoặc «(trống)».</returns>
    public static string Flag(bool? value) => value is null ? Empty : value.Value ? "Bật" : "Tắt";

    /// <summary>Hàm làm gì: trường chữ — gốc = chuỗi nguyên văn (không cắt, không đổi xuống dòng), hiển thị = <see cref="Quote"/>. Tham số: <paramref name="label"/> — nhãn; <paramref name="value"/> — chuỗi. Trả về: trường đã chụp.</summary>
    /// <param name="label">Nhãn trường.</param>
    /// <param name="value">Giá trị chuỗi (có thể null).</param>
    /// <returns>Trường đã chụp.</returns>
    private static Field Text(string label, string? value) => new(label, value, Quote(value));

    /// <summary>Hàm làm gì: trường số nguyên (có thể null) — gốc = số, hiển thị = <see cref="Num"/>. Tham số: <paramref name="label"/> — nhãn; <paramref name="value"/> — số. Trả về: trường đã chụp.</summary>
    /// <param name="label">Nhãn trường.</param>
    /// <param name="value">Giá trị số (có thể null).</param>
    /// <returns>Trường đã chụp.</returns>
    private static Field Number(string label, int? value) => new(label, value, Num(value));

    /// <summary>Hàm làm gì: trường cờ Bật / Tắt (có thể null) — gốc = cờ, hiển thị = <see cref="Flag"/>. Tham số: <paramref name="label"/> — nhãn; <paramref name="value"/> — cờ. Trả về: trường đã chụp.</summary>
    /// <param name="label">Nhãn trường.</param>
    /// <param name="value">Giá trị cờ (có thể null).</param>
    /// <returns>Trường đã chụp.</returns>
    private static Field Switch(string label, bool? value) => new(label, value, Flag(value));

    /// <summary>Hàm làm gì: hiện một chuỗi trong dấu nháy đơn (xuống dòng đổi thành dấu cách, cắt gọn ≤ 120 ký tự), hoặc «(trống)» — CHỈ để in nhật ký, KHÔNG dùng để so sánh. Tham số: <paramref name="value"/> — chuỗi. Trả về: chuỗi hiển thị.</summary>
    /// <param name="value">Chuỗi nguồn.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string Quote(string? value)
    {
        if (string.IsNullOrEmpty(value)) return Empty;
        var flat = value.Replace('\r', ' ').Replace('\n', ' ');
        return flat.Length <= ClipLength ? $"'{flat}'" : $"'{flat[..ClipLength]}…'";
    }

    /// <summary>Hàm làm gì: hiện một số nguyên (có thể null) trong dòng nhật ký — số bất biến văn hoá hoặc «(trống)». Tham số: <paramref name="value"/> — số. Trả về: chuỗi hiển thị.</summary>
    /// <param name="value">Giá trị số (có thể null).</param>
    /// <returns>Chuỗi số hoặc «(trống)».</returns>
    private static string Num(int? value) => value is null ? Empty : value.Value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: hiện một phần trăm (có thể null) trong dòng nhật ký — tối đa ba số lẻ kèm «%» hoặc «(trống)». Tham số: <paramref name="value"/> — phần trăm. Trả về: chuỗi hiển thị.</summary>
    /// <param name="value">Giá trị phần trăm (có thể null).</param>
    /// <returns>Chuỗi «x%» hoặc «(trống)».</returns>
    private static string Percent(decimal? value) => value is null ? Empty : $"{FolioRules.Num(value.Value)}%";
}
