using System.ComponentModel.DataAnnotations;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khiếu nại của khách (MOD-13 · F01–F04) — bảng DO MODULE KHÁC SỞ HỮU; ở module ComplaintCategory chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>Complaint.ComplaintCategoryId</c> (R-01-06-10, DC-12, luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-13). Bảng vật lý do script cài đặt của MOD-13 tạo; hồ sơ tách theo khách sạn (<see cref="HotelId"/>, A-10); khiếu nại KHÔNG bao giờ bị xoá dòng (BR-M13-006).
/// <para>Cột theo <c>_architecture/sql-table/Complaint.sql</c> (chép đủ cột để MOD-13 dùng nguyên model); kiểu <c>tinyint</c> có enum thì dùng enum <see cref="EComplaintSeverity"/> / <see cref="EComplaintStatus"/> (enums.md — tên giá trị trong mã do AI đặt ◐).
/// Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class Complaint : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bằng <c>HotelId</c> của đơn, BẤT BIẾN sau khi tạo (BR-M13-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Đơn đặt phòng (MOD-06 — <see cref="Reservation.Id"/>) cùng khách sạn; đổi được khi sửa chỉ nếu <see cref="TransactionId"/> và <see cref="RefundTransactionId"/> đều trống (BR-M13-023).</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn liên quan (MOD-06), thuộc đơn; NULL = khiếu nại chung của đơn (BR-M13-019).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>"Phòng lúc ghi" (MOD-02) — hệ thống chép từ phòng của phòng-đơn lúc ghi, không đổi khi đổi phòng về sau; nội bộ, không công bố VW-16 (BR-M13-060, BR-M02-159).</summary>
    public int? RoomId { get; set; }

    /// <summary>Loại khiếu nại (MOD-01 — <see cref="ComplaintCategory.Id"/>), NOT NULL; chọn mới thì phải đang Sử dụng (BR-M13-018). Cột được đếm bởi hàm tham chiếu DC-12 của MOD-01 (chỉ mục <c>IX_Complaint_ComplaintCategoryId</c>).</summary>
    public int ComplaintCategoryId { get; set; }

    /// <summary>Mức độ khiếu nại — bắt buộc, KHÔNG có mặc định (BR-M13-008).</summary>
    public EComplaintSeverity Severity { get; set; }

    /// <summary>Mô tả khiếu nại, 1..2000 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M13-020); văn bản tự do, bị ghi đè "ĐÃ ẨN DANH" theo BR-M13-052, BR-M13-065.</summary>
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Trạng thái xử lý (SM-08) — khi thêm luôn <see cref="EComplaintStatus.Open"/> (BR-M13-007, BR-M13-016). KHÔNG phải cờ Sử dụng của loại khiếu nại.</summary>
    public EComplaintStatus Status { get; set; } = EComplaintStatus.Open;

    /// <summary>Người phụ trách (mã người dùng của lõi); NULL chỉ khi chưa phân công, KHÔNG trống khi <see cref="EComplaintStatus.InProgress"/> (BR-M13-040, BR-M13-041).</summary>
    public int? AssignedUserId { get; set; }

    /// <summary>Ghi chú kết quả: bắt buộc 1..2000 ký tự khi <see cref="EComplaintStatus.Resolved"/>, trống ở trạng thái khác (BR-M13-042); mở lại thì xoá (BR-M13-050).</summary>
    [MaxLength(2000)]
    public string? ResolvedNote { get; set; }

    /// <summary>Thời điểm đóng theo giờ UTC+7, hệ thống điền; chỉ có giá trị khi <see cref="EComplaintStatus.Resolved"/> (BR-M13-042, BR-M13-050).</summary>
    public DateTime? ResolvedDate { get; set; }

    /// <summary>Giao dịch đền bù (MOD-08 Transaction, dịch vụ COMPENSATION); NULL khi chưa gắn / đã gỡ gắn (BR-M13-034, BR-M13-058, BR-M13-063).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Giao dịch hoàn tiền sau Check-out (MOD-08 Transaction, Refund); MOD-13 chỉ gắn, không ghi tiền; NULL khi chưa gắn / đã gỡ gắn (BR-M13-051, BR-M13-064).</summary>
    public int? RefundTransactionId { get; set; }

    /// <summary>Ngày hệ thống lúc ghi khiếu nại (VW-01), hệ thống điền khi thêm, không đổi; NULL khi khách sạn chưa có ngày hệ thống (BR-M13-061).</summary>
    public DateOnly? DateSystem { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa — NULL tới lần ghi đầu tiên sau khi tạo (BR-M13-009).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>Mức độ khiếu nại (<c>tinyint</c>; MOD-13, BR-M13-008, enums.md ◐ tên giá trị trong mã do AI đặt, SRS chỉ ghi nhãn tiếng Việt); bắt buộc, không có mặc định; giá trị mới chỉ thêm ở cuối — CR-02.</summary>
public enum EComplaintSeverity : byte
{
    /// <summary>Thấp.</summary>
    [Display(Name = "Thấp")]
    Low = 0,

    /// <summary>Trung bình.</summary>
    [Display(Name = "Trung bình")]
    Medium = 1,

    /// <summary>Cao — đếm ở thẻ "trong đó mức Cao" của danh sách (BR-M13-047).</summary>
    [Display(Name = "Cao")]
    High = 2,
}

/// <summary>Trạng thái khiếu nại (<c>tinyint</c>; MOD-13, BR-M13-007, SM-08, CR-02, CR-11, enums.md ◐). Giá trị 2 thêm ở cuối theo CR-02 nên thứ tự số khác thứ tự luồng (Open 0, InProgress 2, Resolved 1); giá trị mới chỉ thêm ở cuối, không đổi số.</summary>
public enum EComplaintStatus : byte
{
    /// <summary>Mới ghi nhận (KN.Mo) — nhóm Chưa xử lý xong; khi thêm luôn là 0.</summary>
    [Display(Name = "Mới ghi nhận")]
    Open = 0,

    /// <summary>Đã xử lý xong (KN.DaXong) — nhóm Đã đóng; có <c>ResolvedNote</c> và <c>ResolvedDate</c>; không xoá dòng (BR-M13-006).</summary>
    [Display(Name = "Đã xử lý xong")]
    Resolved = 1,

    /// <summary>Đang xử lý (KN.DangXuLy) — nhóm Chưa xử lý xong; luôn có <c>AssignedUserId</c>.</summary>
    [Display(Name = "Đang xử lý")]
    InProgress = 2,
}
