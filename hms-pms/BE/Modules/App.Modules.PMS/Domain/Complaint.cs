using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khiếu nại của khách (MOD-13 · F-13-01…04, module #41) — THEO KHÁCH SẠN (H1, A-83 / A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; <see cref="HotelId"/> = khách sạn của đơn, máy chủ gán, bất biến (R-13-01-1).
/// Model do #5 ComplaintCategory tạo (luật B1–B2, đếm <c>ComplaintCategoryId</c> — DC-12); #41 dùng nguyên cột, KHÔNG đổi DDL. Khiếu nại KHÔNG bao giờ bị xoá dòng (BR-M13-006).
/// <para>Cột theo <c>_architecture/sql-table/Complaint.sql</c>; kiểu <c>tinyint</c> dùng enum <see cref="EComplaintSeverity"/> / <see cref="EComplaintStatus"/> (enums.md ◐). Bảng KHÔNG có khoá ngoại vật lý (A-60).
/// Cột giao dịch (<see cref="TransactionId"/>, <see cref="RefundTransactionId"/>) chỉ đổi qua lệnh của MOD-13 đi qua Folio (CMD-02 / VW-05) — MOD-13 KHÔNG ghi bảng <c>Transaction</c>.</para>
/// </summary>
public class Complaint : IAggregateRoot, IHotelScoped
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
