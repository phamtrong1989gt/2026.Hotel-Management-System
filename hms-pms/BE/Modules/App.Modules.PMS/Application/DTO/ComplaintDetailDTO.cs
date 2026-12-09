using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Chi tiết MỘT khiếu nại (M9; F-13-03 R-13-03-5, F-13-02 R-13-02-30, R-13-03-24): mọi cột của <c>Complaint</c> + dữ liệu module khác đọc qua khung nhìn (mỗi khung một lần) + cờ phục vụ nút và dòng nhắc.
/// </summary>
public class ComplaintDetailDTO
{
    /// <summary>Mã khiếu nại.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn liên quan.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Phòng lúc ghi.</summary>
    public int? RoomId { get; set; }

    /// <summary>Loại khiếu nại.</summary>
    public int ComplaintCategoryId { get; set; }

    /// <summary>Mức độ.</summary>
    public EComplaintSeverity Severity { get; set; }

    /// <summary>Mô tả (hiện nguyên «ĐÃ ẨN DANH» khi đã che).</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Trạng thái.</summary>
    public EComplaintStatus Status { get; set; }

    /// <summary>Người phụ trách.</summary>
    public int? AssignedUserId { get; set; }

    /// <summary>Cách xử lý (chỉ khi Resolved).</summary>
    public string? ResolvedNote { get; set; }

    /// <summary>Thời điểm xử lý xong.</summary>
    public DateTime? ResolvedDate { get; set; }

    /// <summary>Giao dịch đền bù đã gắn.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Giao dịch hoàn tiền đã gắn.</summary>
    public int? RefundTransactionId { get; set; }

    /// <summary>Ngày hệ thống lúc ghi.</summary>
    public DateOnly? DateSystem { get; set; }

    /// <summary>Thời điểm ghi nhận.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi nhận.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thời điểm sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Mốc so-sánh-rồi-ghi gửi kèm lệnh kế tiếp (UpdatedDate, hoặc CreatedDate khi chưa sửa — R-13-01-19).</summary>
    public DateTime ExpectedUpdatedDate { get; set; }

    /// <summary>Mã đặt phòng (VW-04).</summary>
    public string? BookingReference { get; set; }

    /// <summary>Tên đặt phòng (VW-04).</summary>
    public string? BookingName { get; set; }

    /// <summary>Họ tên người đặt (VW-04; kể cả «ĐÃ ẨN DANH»).</summary>
    public string? OrdererFullName { get; set; }

    /// <summary>Trạng thái đơn (VW-04).</summary>
    public EReservationRoomStatus? ReservationStatus { get; set; }

    /// <summary>Số phòng lúc ghi.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Số phòng hiện tại của phòng-đơn liên quan.</summary>
    public string? CurrentRoomCode { get; set; }

    // R88-OK: phòng-đơn của MỘT đơn (số phòng của đơn có trần nghiệp vụ), chỉ đọc
    /// <summary>Phòng-đơn của đơn (số phòng, trạng thái).</summary>
    public List<ComplaintRoomDTO> Rooms { get; set; } = [];

    /// <summary>Tên loại (tra theo Id, kể cả loại đã Ngừng).</summary>
    public string? ComplaintCategoryName { get; set; }

    /// <summary>Loại đang Sử dụng.</summary>
    public bool ComplaintCategoryActive { get; set; }

    /// <summary>Tên người phụ trách.</summary>
    public string? AssignedUserName { get; set; }

    /// <summary>Tên người ghi nhận (0 = «Hệ thống»).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Tên người sửa gần nhất.</summary>
    public string? UpdatedUserName { get; set; }

    /// <summary>Khối Đền bù (giao dịch <c>TransactionId</c> qua VW-05); trống = «Chưa có đền bù bằng tiền».</summary>
    public ComplaintTransactionDTO? Compensation { get; set; }

    /// <summary>Khối Hoàn tiền (giao dịch <c>RefundTransactionId</c> qua VW-05); trống = «Chưa gắn giao dịch hoàn tiền».</summary>
    public ComplaintTransactionDTO? Refund { get; set; }

    /// <summary>Có đền bù hiệu lực (gắn và chưa huỷ — R-13-02-3).</summary>
    public bool HasActiveCompensation { get; set; }

    /// <summary>Có hoàn tiền hiệu lực (R-13-03-22).</summary>
    public bool HasActiveRefund { get; set; }

    /// <summary>Khách sạn đã gán dịch vụ <c>COMPENSATION</c> (R-13-02-4) — khoá nút Ghi đền bù khi false.</summary>
    public bool CompensationConfigured { get; set; }

    /// <summary>Đơn còn phòng-đơn Giữ chỗ / Đang ở (R-13-02-5 / 6) — khoá nút Ghi đền bù khi false.</summary>
    public bool HasOpenRoom { get; set; }

    /// <summary>Có phòng-đơn ở trạng thái chưa khai nhóm (R-13-02-5).</summary>
    public bool ReservationStateUnknown { get; set; }

    /// <summary>Khách của đơn đã ẩn danh hoá (họ tên người đặt hoặc mô tả = «ĐÃ ẨN DANH» — R-13-03-13): hộp Đã xử lý xong hiện dòng nhắc.</summary>
    public bool IsAnonymized { get; set; }

    /// <summary>Số giao dịch đền bù hiệu lực của đơn chưa gắn khiếu nại nào (R-13-03-10).</summary>
    public int UnlinkedCompensationCount { get; set; }
}
