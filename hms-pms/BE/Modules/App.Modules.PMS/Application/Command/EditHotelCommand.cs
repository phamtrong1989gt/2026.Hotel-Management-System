using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA khách sạn (PUT Edit, quyền <c>Hotel/Edit</c>) — gửi ĐỦ mọi trường của hộp tab 1. Tập trường như <see cref="CreateHotelCommand"/> TRỪ <c>InitialBusinessDate</c> (ngày hệ thống do MOD-11 quản lý — R-02-01-27), CỘNG <see cref="Id"/>,
/// <see cref="DefaultServiceCharge"/> / <see cref="DefaultTaxRate"/> (hai ô mức mặc định — R-02-01-45), <see cref="Status"/> và cờ <see cref="ConfirmDeactivate"/>. KHÔNG nhận <c>DepartmentMappingId</c> (máy chủ cập nhật khi đổi Code) và KHÔNG nhận
/// <c>ChannelSyncEnabled</c> / <c>ChannelSyncChangedAt</c> (chỉ action <c>ChannelSync</c>; JSON gửi thẳng các khoá đó KHÔNG gắn vào lệnh nên bị bỏ qua — R-02-01-40).
/// <para>[Rule] <see cref="Code"/> / <see cref="Name"/> bỏ khoảng trắng đầu / cuối ngay khi gán. LỆNH SỬA không có mặc định cho <see cref="Status"/> và <see cref="MinutesBlock"/> (xem từng thuộc tính): thiếu trường bị TỪ CHỐI thay vì lặng lẽ bật lại khách sạn Ngừng sử dụng
/// hay đặt phút ân hạn về 0 (host dùng Newtonsoft — <c>required</c> / mặc định của kiểu không chặn được).</para>
/// </summary>
public class EditHotelCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string _checkIn = string.Empty;
    private string _checkOut = string.Empty;

    /// <summary>Id khách sạn cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id khách sạn không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã khách sạn = mã đơn vị — sửa được; đổi mã ⇒ kiểm lại đơn vị, cập nhật <c>DepartmentMappingId</c>, là CẢNH BÁO MỀM (R-02-01-5); kiểm trùng loại trừ chính bản ghi (R-02-01-3).</summary>
    [Required(ErrorMessage = "Mã khách sạn không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã khách sạn tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên khách sạn — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-02-01-3).</summary>
    [Required(ErrorMessage = "Tên khách sạn không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên khách sạn tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Mã số thuế — như lệnh thêm (R-02-01-7).</summary>
    [Required(ErrorMessage = "Mã số thuế không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã số thuế tối đa 50 ký tự")]
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Địa chỉ (R-02-01-8).</summary>
    [MaxLength(1000, ErrorMessage = "Địa chỉ tối đa 1000 ký tự")]
    public string? Address { get; set; }

    /// <summary>Điện thoại (R-02-01-8).</summary>
    [MaxLength(20, ErrorMessage = "Điện thoại tối đa 20 ký tự")]
    public string? Phone { get; set; }

    /// <summary>Email (R-02-01-8).</summary>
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

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c> (R-02-01-10).</summary>
    [Required(ErrorMessage = "Giờ nhận phòng chuẩn không được để trống")]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Giờ phải có dạng HH:mm từ 00:00 đến 23:59")]
    public string SettingCheckInTime
    {
        get => _checkIn;
        set => _checkIn = value?.Trim() ?? string.Empty;
    }

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c> (R-02-01-10).</summary>
    [Required(ErrorMessage = "Giờ trả phòng chuẩn không được để trống")]
    [RegularExpression(@"^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Giờ phải có dạng HH:mm từ 00:00 đến 23:59")]
    public string SettingCheckOutTime
    {
        get => _checkOut;
        set => _checkOut = value?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Phút ân hạn — BẮT BUỘC gửi lên, 0–60. KHÔNG có mặc định ở lệnh SỬA: kiểu <c>int</c> không-null sẽ lặng lẽ thành 0 khi client bỏ trường (0 là giá trị HỢP LỆ) ⇒ dùng <c>int?</c> + <c>[Required]</c> (cùng lý do với <see cref="Status"/>) [AI-PROPOSED].
    /// </summary>
    [Required(ErrorMessage = "Phút ân hạn không được để trống")]
    [Range(0, 60, ErrorMessage = "Phút ân hạn phải từ 0 đến 60")]
    public int? MinutesBlock { get; set; }

    /// <summary>CF-10 — 1–500; trống ⇒ lưu 100 (R-02-01-13, 14).</summary>
    [Range(1, 500, ErrorMessage = "Giá trị phải từ 1 đến 500")]
    public int? MaxRoomsPerReservation { get; set; }

    /// <summary>CF-11 — 10–100; trống ⇒ lưu 50 (R-02-01-13, 14).</summary>
    [Range(10, 100, ErrorMessage = "Giá trị phải từ 10 đến 100")]
    public int? BatchChunkSize { get; set; }

    /// <summary>CF-12 — 5–120 giây; trống ⇒ lưu 15 (R-02-01-13, 14).</summary>
    [Range(5, 120, ErrorMessage = "Giá trị phải từ 5 đến 120")]
    public int? GateCheckTimeoutSeconds { get; set; }

    /// <summary>CF-15 — 1–72 giờ; trống ⇒ lưu 24 (R-02-01-13, 14).</summary>
    [Range(1, 72, ErrorMessage = "Giá trị phải từ 1 đến 72")]
    public int? GuestImportFileRetentionHours { get; set; }

    /// <summary>CF-16 — 0–9999; trống = không giới hạn (R-02-01-15).</summary>
    [Range(0, 9999, ErrorMessage = "Giá trị phải từ 0 đến 9999")]
    public int? OverbookingLimit { get; set; }

    /// <summary>CF-17 — 0–240 phút; trống ⇒ lưu 0 (R-02-01-13, 14).</summary>
    [Range(0, 240, ErrorMessage = "Giá trị phải từ 0 đến 240")]
    public int? CleaningBufferMinutes { get; set; }

    /// <summary>
    /// CF-27 — BẮT BUỘC gửi lên ở lệnh SỬA (<c>bool?</c> + <c>[Required]</c>, lessons #13): bỏ trường KHÔNG được lặng lẽ bật lại cờ (mặc định Bật chỉ áp cho lệnh THÊM — R-02-01-13, 16).
    /// Dev chốt theo đề xuất reviewer 2026-12-03 (A-142); dịch vụ có thêm guard <c>is null</c> cho đường gọi trực tiếp.
    /// </summary>
    [Required(ErrorMessage = "Đặt lại buồng phòng khi chốt ngày không được để trống")]
    public bool? ResetHousekeepingOnDayClose { get; set; }

    /// <summary>CF-29 — trống đọc là Tắt (R-02-01-17).</summary>
    public bool? CompensationRequiresComplaint { get; set; }

    /// <summary>CF-30 — 0–8760 giờ; xoá trắng = không giới hạn thời gian (giữ NULL, KHÔNG đổi về mặc định) (R-02-01-18).</summary>
    [Range(0, 8760, ErrorMessage = "Giá trị phải từ 0 đến 8760")]
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>CF-31 — 5–295 giây và KHÔNG nhỏ hơn <see cref="GateCheckTimeoutSeconds"/> theo giá trị hiệu lực (kể cả khi chỉ sửa CF-12) — R-02-01-19.</summary>
    [Range(5, 295, ErrorMessage = "Thời hạn cả lần chạy phải từ 5 đến 295 giây")]
    public int? GateRunTimeoutSeconds { get; set; }

    /// <summary>CF-32 — 1–366 ngày (R-02-01-20).</summary>
    [Range(1, 366, ErrorMessage = "Số ngày rà soát tối đa phải từ 1 đến 366")]
    public int? DataScanMaxDays { get; set; }

    /// <summary>CF-48 — 1–1440 phút (R-02-01-21).</summary>
    [Range(1, 1440, ErrorMessage = "Giá trị phải từ 1 đến 1440")]
    public int? CheckInUndoWithinMinutes { get; set; }

    /// <summary>CF-49 — ≤ 2000 ký tự tính cả xuống dòng; ô chỉ có khoảng trắng / xuống dòng ⇒ lưu trống (R-02-01-22).</summary>
    [MaxLength(2000, ErrorMessage = "Điều khoản tối đa 2000 ký tự")]
    public string? BookingTerms { get; set; }

    /// <summary>CF-28 — 1–50 năm; CHƯA có ô giao diện nhưng API nhận (R-02-01-23).</summary>
    [Range(1, 50, ErrorMessage = "Thời hạn lưu đơn phải từ 1 đến 50 năm")]
    public int? ReservationRetentionYears { get; set; }

    /// <summary>Phí dịch vụ mặc định (%) — trống hợp lệ («Không chọn»); khác trống ⇒ phải là mức Sử dụng đúng loại <c>ServiceCharge</c> của CHÍNH khách sạn này, 0–100 (R-02-01-45, 46).</summary>
    [Range(0d, 100d, ErrorMessage = "Phí dịch vụ phải từ 0 đến 100")]
    public decimal? DefaultServiceCharge { get; set; }

    /// <summary>Thuế mặc định (%) — trống hợp lệ; khác trống ⇒ mức Sử dụng đúng loại <c>Tax</c> của CHÍNH khách sạn này, và CHỈ nhận 0 / 5 / 8 / 10 (R-02-01-45, 46; kiểm tập giá trị ở dịch vụ).</summary>
    public decimal? DefaultTaxRate { get; set; }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại khách sạn đang «Ngừng sử dụng». Dùng <c>bool?</c> + <c>[Required]</c>
    /// (MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations — <c>required bool</c> KHÔNG chặn); dịch vụ có thêm guard <c>is null</c> cho đường gọi trực tiếp.
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>Cờ xác nhận CẢNH BÁO MỀM (MST / email / điện thoại / ĐỔI CODE) — không lưu ở Hotel, mặc định false (R-02-01-5, 53).</summary>
    public bool ConfirmWarnings { get; set; }

    /// <summary>Cờ xác nhận NGỪNG SỬ DỤNG khi còn bản ghi tham chiếu (hộp M5) — không lưu ở Hotel, mặc định false; chỉ có nghĩa khi <see cref="Status"/> đổi true → false (R-02-01-37, 53).</summary>
    public bool ConfirmDeactivate { get; set; }

    /// <summary>
    /// Mốc của khách sạn lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại
    /// (A-140 C2 / A-142; <see cref="CatalogEditStamp"/>). Chống PUT toàn phần đè hai ô mức mặc định / bật lại khách sạn vừa Ngừng sử dụng. Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
