using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khách sạn (MOD-02 · F-02-01, module <c>Hotel</c>) — gốc của MỌI dữ liệu theo khách sạn: <see cref="Id"/> CHÍNH LÀ <c>HotelId</c> của mọi bảng theo khách sạn (A-10). Bảng <c>dbo.Hotel</c> KHÔNG có cột <c>HotelId</c> và KHÔNG cài <see cref="IHotelScoped"/>:
/// dữ liệu CHUNG toàn công ty, controller KHÔNG lọc theo khách sạn của vai trò (R-02-01-48). Khách sạn ↔ đơn vị (<c>adm.Department</c>) nối bằng <see cref="DepartmentMappingId"/> (A-83) — cột nuôi <c>IHotelResolver</c> (R-02-01-6).
/// <para>Cài <see cref="IHotelRoot"/> (H1b, A-86 ◐): CHỈ entity này — để K77 (<c>HotelService.CreateHotel</c>) ghi <c>TaxAndServiceCharge</c> / <c>Warehouse</c> cho khách sạn VỪA THÊM bằng <c>AddForNewHotelAsync</c>.
/// <see cref="Id"/> PHẢI do CSDL cấp (IDENTITY / <c>ValueGeneratedOnAdd</c>) và lệnh Thêm / Sửa KHÔNG nhận Id (gate <c>HotelScopeArchitectureTests</c>).</para>
/// <para>Không xoá khách sạn (R-02-01-36): chỉ Ngừng sử dụng. <see cref="ChannelSyncEnabled"/> / <see cref="ChannelSyncChangedAt"/> CHỈ action <c>ChannelSync</c> ghi (R-02-01-40…42). Nguồn DDL: <c>_architecture/sql-table/Hotel.sql</c>.</para>
/// </summary>
public class Hotel : IAggregateRoot, IHotelRoot
{
    /// <summary>Khoá chính (IDENTITY, CSDL cấp) = <c>HotelId</c> của bản ghi con. Không nằm trong lệnh Thêm / Sửa.</summary>
    public int Id { get; set; }

    /// <summary>Mã khách sạn = mã <c>adm.Department</c> (R-02-01-4); duy nhất vĩnh viễn, không phân biệt hoa thường, kể cả Ngừng sử dụng (R-02-01-1, BR-M02-005/007/008); sửa được kèm cảnh báo (R-02-01-5). Sắp mặc định tăng dần (R-02-01-51).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Id đơn vị ở lõi (<c>adm.Department.Id</c>) — máy chủ điền khi thêm / đổi <see cref="Code"/>; KHÔNG khoá ngoại; mỗi đơn vị gắn đúng MỘT khách sạn (chỉ mục duy nhất) — <c>IHotelResolver</c> đọc cột này (A-83).</summary>
    public int DepartmentMappingId { get; set; }

    /// <summary>Tên khách sạn — duy nhất vĩnh viễn như <see cref="Code"/> (R-02-01-2, BR-M02-006/007/008).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế — bắt buộc; không đủ 10 / 13 chữ số chỉ là cảnh báo mềm (R-02-01-7, BR-M02-022).</summary>
    [MaxLength(50)]
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Địa chỉ (R-02-01-8).</summary>
    [MaxLength(1000)]
    public string? Address { get; set; }

    /// <summary>Điện thoại (R-02-01-8).</summary>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Email (R-02-01-8).</summary>
    [MaxLength(100)]
    public string? Email { get; set; }

    /// <summary>Fax (R-02-01-8).</summary>
    [MaxLength(100)]
    public string? Fax { get; set; }

    /// <summary>Tên công ty (R-02-01-8).</summary>
    [MaxLength(200)]
    public string? CompanyName { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 1 (R-02-01-8).</summary>
    [MaxLength(200)]
    public string? CompanyReportTitle1 { get; set; }

    /// <summary>Tiêu đề báo cáo dòng 2 (R-02-01-8).</summary>
    [MaxLength(200)]
    public string? CompanyReportTitle2 { get; set; }

    /// <summary>Logo — ĐƯỜNG DẪN tệp (cột CŨ, R-02-01-9): giao diện không còn nhập, giữ nguyên giá trị đã có. Ảnh logo mới là <see cref="LogoPart"/> (cột <c>LogoImage</c>).</summary>
    [MaxLength(200)]
    public string? Logo { get; set; }

    /// <summary>
    /// Ảnh logo nhúng (cột <c>LogoImage</c> nvarchar(max), R-02-01-9) — thực thể phụ CHIA SẺ BẢNG: KHÔNG được nạp khi đọc <c>Hotel</c> (chỉ khi truy vấn riêng hoặc <c>Include</c>), nên các lần đọc cả dòng ở đường nóng không kéo ~200 KB.
    /// Đọc / ghi qua <c>IHotelRepository.GetLogoImageAsync</c> / <c>SetLogoImage</c>; luật ảnh ở <c>HotelLogoImageRules</c>.
    /// </summary>
    public HotelLogoImage? LogoPart { get; set; }

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c> (giờ Việt Nam UTC+7), KHÔNG mặc định (R-02-01-10; DDL <c>CK_Hotel_CheckInTime</c>).</summary>
    [MaxLength(10)]
    public string SettingCheckInTime { get; set; } = string.Empty;

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c> (giờ Việt Nam UTC+7), KHÔNG mặc định (R-02-01-10; DDL <c>CK_Hotel_CheckOutTime</c>).</summary>
    [MaxLength(10)]
    public string SettingCheckOutTime { get; set; } = string.Empty;

    /// <summary>Phút ân hạn, 0–60, mặc định 10 (R-02-01-12; DDL <c>CK_Hotel_MinutesBlock</c>).</summary>
    public int MinutesBlock { get; set; } = 10;

    /// <summary>CF-10 — số phòng tối đa mỗi đơn, 1–500, mặc định 100 (R-02-01-14).</summary>
    public int MaxRoomsPerReservation { get; set; } = 100;

    /// <summary>CF-11 — cỡ lô xử lý, 10–100, mặc định 50 (R-02-01-14).</summary>
    public int BatchChunkSize { get; set; } = 50;

    /// <summary>CF-12 — thời hạn mỗi kiểm tra (giây), 5–120, mặc định 15 (R-02-01-14).</summary>
    public int GateCheckTimeoutSeconds { get; set; } = 15;

    /// <summary>CF-15 — số giờ giữ tệp nhập khách, 1–72, mặc định 24 (R-02-01-14).</summary>
    public int GuestImportFileRetentionHours { get; set; } = 24;

    /// <summary>CF-16 — số phòng được đặt vượt tồn, 0–9999; NULL = không giới hạn (R-02-01-15).</summary>
    public int? OverbookingLimit { get; set; }

    /// <summary>CF-17 — phút đệm dọn phòng, 0–240, mặc định 0 (R-02-01-14).</summary>
    public int CleaningBufferMinutes { get; set; }

    /// <summary>CF-27 — đặt lại trạng thái buồng phòng khi chốt ngày; mặc định Bật khi thêm (R-02-01-16, D93).</summary>
    public bool ResetHousekeepingOnDayClose { get; set; } = true;

    /// <summary>CF-29 — đền bù phải có khiếu nại; NULL đọc là Tắt (R-02-01-17).</summary>
    public bool? CompensationRequiresComplaint { get; set; }

    /// <summary>CF-30 — mở lại ngày trong vòng (giờ), 0–8760; 0 = không cho; NULL = không giới hạn thời gian (R-02-01-18).</summary>
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>CF-31 — thời hạn cả lần chạy cổng kiểm (giây), 5–295, KHÔNG nhỏ hơn <see cref="GateCheckTimeoutSeconds"/>; NULL đọc là 60 (R-02-01-19).</summary>
    public int? GateRunTimeoutSeconds { get; set; }

    /// <summary>CF-32 — số ngày rà soát tối đa, 1–366; NULL đọc là 31 (R-02-01-20).</summary>
    public int? DataScanMaxDays { get; set; }

    /// <summary>CF-48 — hoàn tác Check-in trong vòng (phút), 1–1440; NULL đọc là 15 (R-02-01-21).</summary>
    public int? CheckInUndoWithinMinutes { get; set; }

    /// <summary>CF-49 — điều khoản chung và chính sách huỷ, ≤ 2000 ký tự tính cả xuống dòng; ô chỉ có khoảng trắng / xuống dòng lưu NULL (R-02-01-22).</summary>
    [MaxLength(2000)]
    public string? BookingTerms { get; set; }

    /// <summary>CF-28 — số năm lưu đơn, 1–50; NULL đọc là 10; CHƯA có ô giao diện nhưng API nhận (R-02-01-23, OQ-M02-035).</summary>
    public int? ReservationRetentionYears { get; set; }

    /// <summary>CF-33 — kết nối kênh bán; NULL đọc là Tắt. CHỈ action <c>ChannelSync</c> ghi; Thêm / Sửa bỏ qua (R-02-01-40).</summary>
    public bool? ChannelSyncEnabled { get; set; }

    /// <summary>Giờ Việt Nam của lần đổi <see cref="ChannelSyncEnabled"/> gần nhất — hệ thống ghi (R-02-01-42).</summary>
    public DateTime? ChannelSyncChangedAt { get; set; }

    /// <summary>CF-42 — mức phí dịch vụ mặc định (%), 0–100, là mức Sử dụng của <c>TaxAndServiceCharge</c> cùng khách sạn; K77 đặt 5 (R-02-01-31, R-02-01-45).</summary>
    public decimal? DefaultServiceCharge { get; set; }

    /// <summary>CF-42 — thuế suất mặc định (%), chỉ 0 / 5 / 8 / 10; K77 đặt 10 (R-02-01-31, R-02-01-46; DDL <c>CK_Hotel_DefaultTaxRate</c>).</summary>
    public decimal? DefaultTaxRate { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời, KHÔNG xoá khách sạn (R-02-01-35, 36).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập; dữ liệu nạp ghi 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-02-01-49).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-02-01-49).</summary>
    public int? UpdatedUser { get; set; }
}
