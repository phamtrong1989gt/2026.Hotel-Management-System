using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh THÊM khách sạn — K77 (POST CreateHotel, quyền <c>Hotel/Create</c>; R-02-01-30…33). KHÔNG nhận: <c>Id</c> (CSDL cấp — H1b), <c>Status</c> (máy chủ đặt true), <c>DefaultServiceCharge</c> / <c>DefaultTaxRate</c> (máy chủ đặt 5 / 10), <c>DepartmentMappingId</c> (máy chủ điền từ đơn vị),
/// <c>ChannelSyncEnabled</c> / <c>ChannelSyncChangedAt</c> (chỉ action <c>ChannelSync</c> — R-02-01-40). Hai trường CHỈ-Ở-LỆNH (không lưu ở Hotel): <see cref="InitialBusinessDate"/> (chuyển cho MOD-11 qua EV-18) và <see cref="ConfirmWarnings"/> (cờ xác nhận cảnh báo mềm — R-02-01-53).
/// <para>[Rule] <see cref="Code"/> / <see cref="Name"/> BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-02-01-1, 2). Miền giá trị của mười ba tham số vận hành do MÁY CHỦ kiểm (R-02-01-12…23; DDL không CHECK khoảng); sáu cột NOT NULL có DEFAULT là NULLABLE ở lệnh:
/// ô trống ⇒ dịch vụ lưu giá trị mặc định, KHÔNG báo bắt buộc (R-02-01-13) — mặc định áp ở <c>HotelService</c>, không ở khai báo thuộc tính.</para>
/// </summary>
public class CreateHotelCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string _checkIn = string.Empty;
    private string _checkOut = string.Empty;

    /// <summary>Mã khách sạn = MÃ đơn vị (<c>adm.Department</c>) chọn ở ô «Đơn vị / Mã» (R-02-01-4); duy nhất vĩnh viễn, không phân biệt hoa thường, kể cả khách sạn Ngừng sử dụng (R-02-01-1, 3).</summary>
    [Required(ErrorMessage = "Mã khách sạn không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã khách sạn tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên khách sạn — điền sẵn từ tên đơn vị, sửa được; duy nhất vĩnh viễn như <see cref="Code"/> (R-02-01-2, 3).</summary>
    [Required(ErrorMessage = "Tên khách sạn không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên khách sạn tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Mã số thuế — bắt buộc; không đủ 10 / 13 chữ số (sau khi bỏ khoảng trắng và gạch nối) chỉ là CẢNH BÁO MỀM (R-02-01-7).</summary>
    [Required(ErrorMessage = "Mã số thuế không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã số thuế tối đa 50 ký tự")]
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Địa chỉ (R-02-01-8).</summary>
    [MaxLength(1000, ErrorMessage = "Địa chỉ tối đa 1000 ký tự")]
    public string? Address { get; set; }

    /// <summary>Điện thoại — sai dạng chỉ là cảnh báo mềm (R-02-01-8).</summary>
    [MaxLength(20, ErrorMessage = "Điện thoại tối đa 20 ký tự")]
    public string? Phone { get; set; }

    /// <summary>Email — sai dạng chỉ là cảnh báo mềm (R-02-01-8).</summary>
    [MaxLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
    public string? Email { get; set; }

    /// <summary>Fax (R-02-01-8).</summary>
    [MaxLength(100, ErrorMessage = "Fax tối đa 100 ký tự")]
    public string? Fax { get; set; }

    /// <summary>Tên công ty (R-02-01-8).</summary>
    [MaxLength(200, ErrorMessage = "Tên công ty tối đa 200 ký tự")]
    public string? CompanyName { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 1 (R-02-01-8).</summary>
    [MaxLength(200, ErrorMessage = "Tiêu đề báo cáo dòng 1 tối đa 200 ký tự")]
    public string? CompanyReportTitle1 { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 2 (R-02-01-8).</summary>
    [MaxLength(200, ErrorMessage = "Tiêu đề báo cáo dòng 2 tối đa 200 ký tự")]
    public string? CompanyReportTitle2 { get; set; }

    /// <summary>Logo — ĐƯỜNG DẪN tệp (cột CŨ, R-02-01-9): giao diện không còn nhập, gửi lại nguyên giá trị đã tải để lệnh Sửa không làm mất.</summary>
    [MaxLength(200, ErrorMessage = "Đường dẫn logo tối đa 200 ký tự")]
    public string? Logo { get; set; }

    /// <summary>
    /// Ảnh logo nhúng <c>data:image/png;base64,…</c> hoặc <c>data:image/jpeg;base64,…</c> (R-02-01-9, decisions #29); trống = không có logo (lệnh Sửa là PUT toàn phần: trống = XOÁ logo). Luật loại / chữ ký / cỡ ở <c>HotelLogoImageRules</c>
    /// (máy chủ kiểm; câu lỗi hiện dưới ô). Trần ký tự khớp <see cref="App.Modules.PMS.Application.HotelLogoImageRules.MaxLength"/>.
    /// </summary>
    [MaxLength(App.Modules.PMS.Application.HotelLogoImageRules.MaxLength, ErrorMessage = App.Modules.PMS.Application.HotelLogoImageRules.TooLargeMessage)]
    public string? LogoImage { get; set; }

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c> 00:00–23:59 (giờ Việt Nam), KHÔNG mặc định (R-02-01-10).</summary>
    [Required(ErrorMessage = "Giờ nhận phòng chuẩn không được để trống")]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Giờ phải có dạng HH:mm từ 00:00 đến 23:59")]
    public string SettingCheckInTime
    {
        get => _checkIn;
        set => _checkIn = value?.Trim() ?? string.Empty;
    }

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c> 00:00–23:59 (giờ Việt Nam), KHÔNG mặc định (R-02-01-10).</summary>
    [Required(ErrorMessage = "Giờ trả phòng chuẩn không được để trống")]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Giờ phải có dạng HH:mm từ 00:00 đến 23:59")]
    public string SettingCheckOutTime
    {
        get => _checkOut;
        set => _checkOut = value?.Trim() ?? string.Empty;
    }

    /// <summary>Phút ân hạn (nhãn «Phút ân hạn») — bắt buộc, 0–60, mặc định 10 khi thêm (R-02-01-12).</summary>
    [Range(0, 60, ErrorMessage = "Phút ân hạn phải từ 0 đến 60")]
    public int MinutesBlock { get; set; } = 10;

    /// <summary>CF-10 — số phòng tối đa mỗi đơn, 1–500; trống ⇒ lưu 100 (R-02-01-13, 14).</summary>
    [Range(1, 500, ErrorMessage = "Giá trị phải từ 1 đến 500")]
    public int? MaxRoomsPerReservation { get; set; }

    /// <summary>CF-11 — cỡ lô, 10–100; trống ⇒ lưu 50 (R-02-01-13, 14).</summary>
    [Range(10, 100, ErrorMessage = "Giá trị phải từ 10 đến 100")]
    public int? BatchChunkSize { get; set; }

    /// <summary>CF-12 — thời hạn mỗi kiểm tra (giây), 5–120; trống ⇒ lưu 15 (R-02-01-13, 14).</summary>
    [Range(5, 120, ErrorMessage = "Giá trị phải từ 5 đến 120")]
    public int? GateCheckTimeoutSeconds { get; set; }

    /// <summary>CF-15 — số giờ giữ tệp nhập khách, 1–72; trống ⇒ lưu 24 (R-02-01-13, 14).</summary>
    [Range(1, 72, ErrorMessage = "Giá trị phải từ 1 đến 72")]
    public int? GuestImportFileRetentionHours { get; set; }

    /// <summary>CF-16 — số phòng được đặt vượt tồn, 0–9999; trống = không giới hạn (R-02-01-15).</summary>
    [Range(0, 9999, ErrorMessage = "Giá trị phải từ 0 đến 9999")]
    public int? OverbookingLimit { get; set; }

    /// <summary>CF-17 — phút đệm dọn phòng, 0–240; trống ⇒ lưu 0 (R-02-01-13, 14).</summary>
    [Range(0, 240, ErrorMessage = "Giá trị phải từ 0 đến 240")]
    public int? CleaningBufferMinutes { get; set; }

    /// <summary>CF-27 — đặt lại buồng phòng khi chốt ngày; trống ⇒ lưu Bật (R-02-01-13, 16).</summary>
    public bool? ResetHousekeepingOnDayClose { get; set; }

    /// <summary>CF-29 — đền bù phải có khiếu nại; trống đọc là Tắt (R-02-01-17).</summary>
    public bool? CompensationRequiresComplaint { get; set; }

    /// <summary>CF-30 — mở lại ngày trong vòng (giờ), 0–8760; trống = không giới hạn thời gian (R-02-01-18).</summary>
    [Range(0, 8760, ErrorMessage = "Giá trị phải từ 0 đến 8760")]
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>CF-31 — thời hạn cả lần chạy cổng kiểm (giây), 5–295 và KHÔNG nhỏ hơn <see cref="GateCheckTimeoutSeconds"/> theo giá trị hiệu lực (trống tính 60 / 15) — R-02-01-19.</summary>
    [Range(5, 295, ErrorMessage = "Thời hạn cả lần chạy phải từ 5 đến 295 giây")]
    public int? GateRunTimeoutSeconds { get; set; }

    /// <summary>CF-32 — số ngày rà soát tối đa, 1–366 (R-02-01-20).</summary>
    [Range(1, 366, ErrorMessage = "Số ngày rà soát tối đa phải từ 1 đến 366")]
    public int? DataScanMaxDays { get; set; }

    /// <summary>CF-48 — hoàn tác Check-in trong vòng (phút), 1–1440 (R-02-01-21).</summary>
    [Range(1, 1440, ErrorMessage = "Giá trị phải từ 1 đến 1440")]
    public int? CheckInUndoWithinMinutes { get; set; }

    /// <summary>CF-49 — điều khoản chung và chính sách huỷ, ≤ 2000 ký tự tính cả xuống dòng; ô chỉ có khoảng trắng / xuống dòng ⇒ lưu trống (R-02-01-22).</summary>
    [MaxLength(2000, ErrorMessage = "Điều khoản tối đa 2000 ký tự")]
    public string? BookingTerms { get; set; }

    /// <summary>CF-28 — số năm lưu đơn, 1–50; CHƯA có ô giao diện nhưng API nhận (R-02-01-23).</summary>
    [Range(1, 50, ErrorMessage = "Thời hạn lưu đơn phải từ 1 đến 50 năm")]
    public int? ReservationRetentionYears { get; set; }

    /// <summary>
    /// Ngày hệ thống bắt đầu — CHỈ khi thêm, KHÔNG phải cột của Hotel: chuyển cho MOD-11 qua EV-18 (R-02-01-27). Bắt buộc (<c>DateTime?</c> + <c>[Required]</c> để thiếu ⇒ «Ngày hệ thống bắt đầu là bắt buộc», không rơi về 0001-01-01);
    /// máy chủ lấy PHẦN NGÀY theo UTC+7 rồi kiểm: &gt; hôm nay + 1 ⇒ chặn; &lt; 2000-01-01 ⇒ chặn; lùi &gt; 31 ngày ⇒ cảnh báo mềm (R-02-01-28, 29).
    /// </summary>
    [Required(ErrorMessage = "Ngày hệ thống bắt đầu là bắt buộc")]
    public DateTime? InitialBusinessDate { get; set; }

    /// <summary>Cờ xác nhận CẢNH BÁO MỀM của lần lưu (MST / email / điện thoại / ngày lùi &gt; 31 ngày) — bit đầu vào, KHÔNG lưu ở Hotel, mặc định false; chưa true mà có cảnh báo ⇒ máy chủ TỪ CHỐI kèm danh sách cảnh báo (R-02-01-53).</summary>
    public bool ConfirmWarnings { get; set; }
}
