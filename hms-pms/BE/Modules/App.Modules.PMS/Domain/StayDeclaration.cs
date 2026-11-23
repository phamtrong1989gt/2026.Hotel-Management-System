using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hồ sơ khai báo lưu trú (MOD-07) — bảng DO MODULE KHÁC SỞ HỮU (MOD-07); ở module Phòng (#11) chỉ là mô hình CHỈ ĐỌC để ĐẾM tham chiếu <c>StayDeclaration.RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M07-001): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// Cột theo <c>_architecture/sql-table/StayDeclaration.sql</c> (chép đủ cột để MOD-07 dùng nguyên model); dữ liệu cá nhân (<see cref="FullName"/>, <see cref="IdentificationCard"/>) KHÔNG đọc ở module Phòng; không khoá ngoại vật lý (A-60).
/// </summary>
public class StayDeclaration : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bằng khách sạn của phòng-đơn, bất biến (BR-M07-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Đơn của phòng-đơn (MOD-06).</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn đang Checkin hoặc Checkout (MOD-06).</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách (MOD-03); trống = dòng thiếu khách.</summary>
    public int? CustomerId { get; set; }

    /// <summary>Phòng hiện tại của phòng-đơn (<see cref="Room.Id"/>), chỉ để hiển thị. Chỉ mục <c>IX_StayDeclaration_RoomId</c> phục vụ đếm tham chiếu (DC-12); hàng NULL không tính.</summary>
    public int? RoomId { get; set; }

    /// <summary>Họ tên khách — dữ liệu cá nhân; làm trống sau khi dọn.</summary>
    [MaxLength(100)]
    public string? FullName { get; set; }

    /// <summary>Quốc tịch khách (lõi, A-58) — bản sao lúc làm mới.</summary>
    public int? NationalityId { get; set; }

    /// <summary>Mã quốc tịch để hiển thị.</summary>
    [MaxLength(10)]
    public string? NationalityCode { get; set; }

    /// <summary>Số giấy tờ nguyên văn (D90) — dữ liệu cá nhân; trống sau khi dọn.</summary>
    [MaxLength(50)]
    public string? IdentificationCard { get; set; }

    /// <summary>Loại giấy tờ; trống khi khách chưa có.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Bản sao cờ «Không có giấy tờ».</summary>
    public bool NoIdDocument { get; set; }

    /// <summary>Giờ đến (giờ Việt Nam).</summary>
    public DateTime? ArrivedAt { get; set; }

    /// <summary>Ngày đi.</summary>
    public DateOnly? DepartedOn { get; set; }

    /// <summary>Các mã thiếu, ngăn bằng dấu chấm phẩy.</summary>
    [MaxLength(200)]
    public string? MissingCodes { get; set; }

    /// <summary>Bản sao IdDocRevision của khách lúc làm mới.</summary>
    public int? IdDocRevision { get; set; }

    /// <summary>Trạng thái hồ sơ (SM-07).</summary>
    public EStayDeclarationStatus Status { get; set; }

    /// <summary>Phiên bản nội dung khai báo, từ 1.</summary>
    public int ContentVersion { get; set; } = 1;

    /// <summary>ContentVersion lúc xuất file gần nhất.</summary>
    public int? ExportedContentVersion { get; set; }

    /// <summary>ContentVersion lúc xác nhận Đã khai báo.</summary>
    public int? DeclaredContentVersion { get; set; }

    /// <summary>Mốc tính hạn khai báo.</summary>
    public DateTime? DeadlineBasisAt { get; set; }

    /// <summary>Lô xuất gần nhất chứa hồ sơ.</summary>
    public int? LastExportId { get; set; }

    /// <summary>Mã lỗi (KHONG_DOC_DUOC_GIAY_TO · LOI_TAO_FILE · CONG_TU_CHOI).</summary>
    [MaxLength(50)]
    public string? ErrorCode { get; set; }

    /// <summary>Thông điệp lỗi, KHÔNG chứa số giấy tờ.</summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    /// <summary>Ghi chú lúc xác nhận.</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Thời điểm xác nhận Đã khai báo.</summary>
    public DateTime? DeclaredAt { get; set; }

    /// <summary>Người xác nhận Đã khai báo.</summary>
    public int? DeclaredBy { get; set; }

    /// <summary>Hồ sơ không còn dùng.</summary>
    public bool IsObsolete { get; set; }

    /// <summary>Đã dọn dữ liệu cá nhân.</summary>
    public bool IsPersonalDataCleared { get; set; }

    /// <summary>Thời điểm dọn dữ liệu cá nhân.</summary>
    public DateTime? PersonalDataClearedAt { get; set; }

    /// <summary>Thời điểm xử lý yêu cầu xoá dữ liệu (EV-24).</summary>
    public DateTime? ErasureRequestedAt { get; set; }

    /// <summary>Thời điểm xử lý hoàn tác Check-in (EV-25).</summary>
    public DateTime? CheckinRevertedAt { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
