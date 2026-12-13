using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng lưới hồ sơ khai báo (M1 Danh sách, M4 Xuất file, M7 Xác nhận, M12 Nhắc quá hạn — module #37). Cột tính khi đọc, không lưu: <see cref="GuestKind"/>, <see cref="Deadline"/>,
/// <see cref="DeadlineState"/>, <see cref="MinutesOverdue"/>, <see cref="IsOverdue"/>, <see cref="BirthdayHint"/> (R-07-01-15, 41, 42; F-07-04). Hồ sơ đã dọn: họ tên «ĐÃ ẨN DANH», số giấy tờ trống (R-07-01-36).
/// </summary>
public class DeclarationItemDTO
{
    /// <summary>Mã hồ sơ.</summary>
    public int Id { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách (trống = dòng thiếu khách).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Mã đặt phòng của đơn.</summary>
    public string? BookingReference { get; set; }

    /// <summary>Phòng.</summary>
    public int? RoomId { get; set; }

    /// <summary>Số phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Họ tên («Chưa có khách» ở dòng thiếu khách, «ĐÃ ẨN DANH» khi đã dọn).</summary>
    public string? FullName { get; set; }

    /// <summary>Quốc tịch.</summary>
    public int? NationalityId { get; set; }

    /// <summary>Mã quốc tịch (bản chép).</summary>
    public string? NationalityCode { get; set; }

    /// <summary>Tên quốc tịch (lõi).</summary>
    public string? NationalityName { get; set; }

    /// <summary>Loại khách: 0 Việt Nam · 1 Nước ngoài · trống = chưa xác định / chưa có khách.</summary>
    public byte? GuestKind { get; set; }

    /// <summary>Loại giấy tờ.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Nhãn loại giấy tờ («Không có giấy tờ (dưới N tuổi)»…).</summary>
    public string? IdentificationTypeName { get; set; }

    /// <summary>Số giấy tờ NGUYÊN VĂN (D90, R-07-01-44).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Cờ «Không có giấy tờ».</summary>
    public bool NoIdDocument { get; set; }

    /// <summary>Giờ đến (UTC+7).</summary>
    public DateTime? ArrivedAt { get; set; }

    /// <summary>Ngày đi.</summary>
    public DateOnly? DepartedOn { get; set; }

    /// <summary>Trạng thái (SM-07).</summary>
    public EStayDeclarationStatus Status { get; set; }

    /// <summary>Mã thiếu (ngăn «;»).</summary>
    public string? MissingCodes { get; set; }

    /// <summary>Nhãn các mục còn thiếu (tính ra).</summary>
    public List<string> MissingLabels { get; set; } = [];

    /// <summary>Hạn khai báo (tính ra; trống = chưa xác định).</summary>
    public DateTime? Deadline { get; set; }

    /// <summary>Tình trạng hạn: 0 Quá hạn · 1 Còn hạn · 2 Chưa xác định (R-07-04-13).</summary>
    public byte DeadlineState { get; set; }

    /// <summary>Số phút quá hạn (dương) hoặc còn lại (âm) — trống khi chưa xác định hạn (R-07-04-14).</summary>
    public int? MinutesOverdue { get; set; }

    /// <summary>Quá hạn (R-07-04-9).</summary>
    public bool IsOverdue { get; set; }

    /// <summary>Đủ điều kiện xuất file (R-07-02-3) — máy chủ tính cùng luật với lệnh.</summary>
    public bool CanExport { get; set; }

    /// <summary>Đủ điều kiện «Xác nhận đã khai báo» (R-07-03-1, 7).</summary>
    public bool CanConfirm { get; set; }

    /// <summary>Đủ điều kiện «Báo lỗi» (R-07-03-2).</summary>
    public bool CanReportError { get; set; }

    /// <summary>Đủ điều kiện «Thử lại» (R-07-03-3).</summary>
    public bool CanRetry { get; set; }

    /// <summary>Đủ điều kiện «Khai báo lại» (R-07-03-4, 14).</summary>
    public bool CanRedeclare { get; set; }

    /// <summary>Lô xuất gần nhất.</summary>
    public int? LastExportId { get; set; }

    /// <summary>Thời điểm tạo lô xuất gần nhất.</summary>
    public DateTime? LastExportedAt { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Check-in bị hoàn tác sau khi Đã khai báo (nhãn «Cần huỷ khai báo»).</summary>
    public bool IsCheckinReverted { get; set; }

    /// <summary>Hồ sơ hết hiệu lực.</summary>
    public bool IsObsolete { get; set; }

    /// <summary>Đã dọn dữ liệu cá nhân.</summary>
    public bool IsPersonalDataCleared { get; set; }

    /// <summary>Mã lỗi.</summary>
    public string? ErrorCode { get; set; }

    /// <summary>Thông điệp lỗi.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Thời điểm xác nhận Đã khai báo.</summary>
    public DateTime? DeclaredAt { get; set; }

    /// <summary>Phiên bản nội dung.</summary>
    public int ContentVersion { get; set; }

    /// <summary>Phiên bản nội dung lúc xuất.</summary>
    public int? ExportedContentVersion { get; set; }

    /// <summary>Lời nhắc nhập ngày sinh (R-07-01-42) — trống khi không thuộc diện.</summary>
    public string? BirthdayHint { get; set; }
}
