using System.ComponentModel.DataAnnotations;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// MỘT dòng của lô (DC-13, SM-09) — bảng NỀN TẢNG dùng chung (<c>_architecture/sql-table/BatchOperationItem.sql</c>, A-61), tạo ở module #30 Housekeeping. Khoá chính TỔ HỢP (<see cref="BatchId"/>, <see cref="ItemNo"/>)
/// (DC-08 khoá con); KHÔNG <c>HotelId</c> ⇒ KHÔNG cài <c>IHotelScoped</c>: phạm vi khách sạn THỪA HƯỞNG từ <see cref="BatchOperation"/> — dịch vụ nạp lô qua repository CÓ PHẠM VI trước khi đọc / ghi dòng (mẫu <see cref="RoomConnection"/>).
/// </summary>
/// <remarks>[Rule] Kết quả mới THAY kết quả Lỗi của dòng khi Thử lại (DC-13). <see cref="TargetId"/> là phòng-đơn / phòng / khách tuỳ loại thao tác của lô.</remarks>
public class BatchOperationItem : IAggregateRoot
{
    /// <summary>Lô (<see cref="BatchOperation.Id"/>) — thành phần thứ nhất của khoá chính.</summary>
    public int BatchId { get; set; }

    /// <summary>Số thứ tự dòng trong lô (1..n, theo thứ tự chạy) — thành phần thứ hai của khoá chính.</summary>
    public int ItemNo { get; set; }

    /// <summary>Đối tượng của dòng (<c>bigint</c>) — với lô buồng phòng là <c>Room.Id</c> (R-05-03-22).</summary>
    public long TargetId { get; set; }

    /// <summary>Kết quả của dòng.</summary>
    public EBatchItemResult Result { get; set; } = EBatchItemResult.NotProcessed;

    /// <summary>Mã lý do (Bỏ qua) hoặc mã lỗi (Lỗi, Chưa xử lý) — ≤ 50 ký tự, <c>varchar</c>; danh sách mở do module chủ khai (SM-09).</summary>
    [MaxLength(50)]
    public string? ResultCode { get; set; }

    /// <summary>Phí huỷ đã ghi của dòng lô Huỷ / NoShow (cột <c>decimal(15,2) NULL</c> THÊM bằng migration 2026-12-01 — A-137 mục 6, R-06-11-17); trống khi chưa ghi phí hoặc lô loại khác.</summary>
    public decimal? FeeAmount { get; set; }

    /// <summary>Khách đã gán ở dòng lô Nhập danh sách khách (cột <c>int NULL</c> THÊM bằng migration 2026-12-01 — R-06-13-19); trống ở lô loại khác. KHÔNG lưu số giấy tờ / họ tên.</summary>
    public int? CustomerId { get; set; }
}
