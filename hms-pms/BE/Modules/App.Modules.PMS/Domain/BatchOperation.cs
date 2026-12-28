using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lô thao tác hàng loạt (DC-13, SM-09, XF-26) — bảng NỀN TẢNG dùng chung của ứng dụng (<c>_architecture/sql-table/BatchOperation.sql</c>, A-61), tạo ở module #30 Housekeeping cho lô buồng phòng (F-05-03)
/// và để module sau DÙNG LẠI (cấu hình / tên trung tính: <see cref="OperationType"/> là danh sách MỞ do module chủ khai — EP-16). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>,
/// repository kế thừa <c>HotelScopedRepository</c>. Khoá chính cột <c>BatchId</c> (IDENTITY) ánh xạ vào <see cref="Id"/> để các hàm theo Id của lớp nền dùng được. Không khoá ngoại vật lý (A-60).
/// </summary>
/// <remarks>[Rule] Thử lại dòng lỗi / Tiếp tục cập nhật CHÍNH dòng này (không tạo lô mới — DC-13). Lô con tự chia của một ý định mang <see cref="RequestId"/> sinh xác định (R-05-03-20).</remarks>
public class BatchOperation : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính — cột <c>BatchId</c> (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository có phạm vi đóng dấu từ ngữ cảnh (A-83).</summary>
    public int HotelId { get; set; }

    /// <summary>Loại thao tác (≤ 50 ký tự, <c>varchar</c>) — danh sách MỞ do module chủ khai (EP-16, CR-02).</summary>
    [MaxLength(50)]
    public string OperationType { get; set; } = string.Empty;

    /// <summary>Trạng thái lô (SM-09).</summary>
    public EBatchStatus Status { get; set; } = EBatchStatus.AwaitingConfirm;

    /// <summary>Mã chống lặp của lô (≤ 64 ký tự, <c>varchar</c>; duy nhất theo khách sạn khi có giá trị — <c>UX_BatchOperation_HotelId_RequestId</c>); trống khi chưa xác nhận.</summary>
    [MaxLength(64)]
    public string? RequestId { get; set; }

    /// <summary>Ngày hệ thống lúc xác nhận (cột <c>date</c>); trống ở lô không gắn ngày (D75).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Cảnh báo mềm đã được xác nhận (<c>nvarchar(max)</c>).</summary>
    public string? AcknowledgedWarnings { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất (Thử lại / Tiếp tục / sang trạng thái cuối).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>
    /// Đơn đặt phòng của lô (cột <c>int NULL</c> THÊM bằng migration 2026-12-01 — A-137 mục 6, CR-01); trống ở lô không thuộc đơn (buồng phòng #30, ẩn danh khách #20).
    /// Chỉ mục <c>IX_BatchOperation_HotelId_ReservationId</c> nạp tab nhật ký lô của đơn (R-06-11-39).
    /// </summary>
    public int? ReservationId { get; set; }

    /// <summary>
    /// Tham số chung của lô (cột <c>nvarchar(max) NULL</c> THÊM bằng migration 2026-12-01 — A-137 mục 3): giờ rời chung, ngày trả mới, lý do, chính sách trùng, khoá tệp tạm…
    /// để Thử lại / Tiếp tục không bắt nhập lại. KHÔNG chứa họ tên, số giấy tờ, ngày sinh (R-06-13-19). Lô Folio lưu loại tiền phòng và các mã lượt đã chạy (<c>FolioBatchParams</c>); trống ở lô của module khác.
    /// </summary>
    public string? ParamsJson { get; set; }
}
