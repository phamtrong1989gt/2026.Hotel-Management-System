namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lượt dòng thời gian của tab Lịch sử (GET GetHistory — B5): mới nhất trước, «Tải thêm» bằng <see cref="NextCursor"/>.</summary>
public class ReservationHistoryPageDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Các mục (thời điểm giảm dần).</summary>
    public List<ReservationHistoryItemDTO> Items { get; set; } = [];

    /// <summary>Còn mục cũ hơn.</summary>
    public bool HasMore { get; set; }

    /// <summary>Con trỏ cho lượt kế (gửi lại ở <c>cursor</c>); null khi hết.</summary>
    public string? NextCursor { get; set; }

    /// <summary>Loại người dùng được xem (theo quyền): LOG · PRICE (cần ActivityLogs/Index) · MOVE (Detail) · BATCH (Reservation/BatchLog) — giao diện ẩn chip loại không có ở đây.</summary>
    public List<string> AllowedKinds { get; set; } = [];
}
