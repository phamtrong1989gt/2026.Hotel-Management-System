using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của khách sạn (SearchPaged · GetById · CreateHotel · Edit · ChannelSync · Export) — phẳng, ánh xạ 1-1 từ <c>Hotel</c>, đủ cột của tab 1 (kể cả <see cref="ChannelSyncEnabled"/> / <see cref="ChannelSyncChangedAt"/> cho dải tóm tắt + công tắc kênh bán).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh). KHÔNG nhúng danh sách con (R88); KHÔNG có <c>InitialBusinessDate</c> / cờ xác nhận (chỉ ở lệnh).
/// </summary>
public class HotelDTO
{
    /// <summary>Khoá chính = HotelId của bản ghi theo khách sạn.</summary>
    public int Id { get; set; }

    /// <summary>Mã khách sạn = mã đơn vị.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Id đơn vị ở lõi (<c>adm.Department.Id</c>) — chỉ để hiển thị / đối chiếu.</summary>
    public int DepartmentMappingId { get; set; }

    /// <summary>Tên khách sạn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế.</summary>
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Fax.</summary>
    public string? Fax { get; set; }

    /// <summary>Tên công ty.</summary>
    public string? CompanyName { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 1.</summary>
    public string? CompanyReportTitle1 { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 2.</summary>
    public string? CompanyReportTitle2 { get; set; }

    /// <summary>Đường dẫn logo (cột CŨ — giao diện không còn nhập).</summary>
    public string? Logo { get; set; }

    /// <summary>
    /// Ảnh logo nhúng <c>data:image/…;base64,…</c> (R-02-01-9). CHỈ điền ở GetById + phản hồi Thêm / Sửa / ChannelSync (hộp Sửa đổ lại form từ các phản hồi này); danh sách (SearchPaged) và Xuất Excel để <c>null</c> — không đọc cột này.
    /// </summary>
    public string? LogoImage { get; set; }

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c>.</summary>
    public string SettingCheckInTime { get; set; } = string.Empty;

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c>.</summary>
    public string SettingCheckOutTime { get; set; } = string.Empty;

    /// <summary>Phút ân hạn.</summary>
    public int MinutesBlock { get; set; }

    /// <summary>CF-10 — số phòng tối đa mỗi đơn.</summary>
    public int MaxRoomsPerReservation { get; set; }

    /// <summary>CF-11 — cỡ lô.</summary>
    public int BatchChunkSize { get; set; }

    /// <summary>CF-12 — thời hạn mỗi kiểm tra (giây).</summary>
    public int GateCheckTimeoutSeconds { get; set; }

    /// <summary>CF-15 — số giờ giữ tệp nhập khách.</summary>
    public int GuestImportFileRetentionHours { get; set; }

    /// <summary>CF-16 — số phòng được đặt vượt tồn; null = không giới hạn.</summary>
    public int? OverbookingLimit { get; set; }

    /// <summary>CF-17 — phút đệm dọn phòng.</summary>
    public int CleaningBufferMinutes { get; set; }

    /// <summary>CF-27 — đặt lại buồng phòng khi chốt ngày.</summary>
    public bool ResetHousekeepingOnDayClose { get; set; }

    /// <summary>CF-29 — đền bù phải có khiếu nại; null đọc là Tắt.</summary>
    public bool? CompensationRequiresComplaint { get; set; }

    /// <summary>CF-30 — mở lại ngày trong vòng (giờ); null = không giới hạn.</summary>
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>CF-31 — thời hạn cả lần chạy cổng kiểm (giây); null đọc là 60.</summary>
    public int? GateRunTimeoutSeconds { get; set; }

    /// <summary>CF-32 — số ngày rà soát tối đa; null đọc là 31.</summary>
    public int? DataScanMaxDays { get; set; }

    /// <summary>CF-48 — hoàn tác Check-in trong vòng (phút); null đọc là 15.</summary>
    public int? CheckInUndoWithinMinutes { get; set; }

    /// <summary>CF-49 — điều khoản chung và chính sách huỷ.</summary>
    public string? BookingTerms { get; set; }

    /// <summary>CF-28 — số năm lưu đơn; null đọc là 10.</summary>
    public int? ReservationRetentionYears { get; set; }

    /// <summary>CF-33 — kết nối kênh bán; null đọc là Tắt.</summary>
    public bool? ChannelSyncEnabled { get; set; }

    /// <summary>Giờ Việt Nam của lần đổi kết nối kênh bán gần nhất.</summary>
    public DateTime? ChannelSyncChangedAt { get; set; }

    /// <summary>Phần mềm đã nối được với kênh bán nên BẬT được công tắc (A-251). Không phải cột; chỉ điền ở GetById + phản hồi Thêm / Sửa / ChannelSync, danh sách luôn false.</summary>
    public bool ChannelSyncAvailable { get; set; }

    /// <summary>Phí dịch vụ mặc định (%).</summary>
    public decimal? DefaultServiceCharge { get; set; }

    /// <summary>Thuế mặc định (%).</summary>
    public decimal? DefaultTaxRate { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id; 0 = Hệ thống — dữ liệu nạp).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn sau khi ánh xạ).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id).</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (gắn sau khi ánh xạ) — dải «Sửa lần cuối».</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
