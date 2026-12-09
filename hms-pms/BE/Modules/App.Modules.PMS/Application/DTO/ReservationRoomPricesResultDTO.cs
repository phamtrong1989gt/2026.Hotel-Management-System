namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả Xem trước / Lưu sửa giá theo đêm (PreviewRoomPrices / EditRoomPrices — B2). Xem trước: <see cref="Changes"/> sẽ ghi, <see cref="Excluded"/> đêm bị loại (khoá), <see cref="MissingRate"/> đêm «tra lại bảng giá»
/// mà bảng giá chưa có. Lưu thành công: <see cref="Changes"/> đã ghi. Lưu bị từ chối vì đêm đổi trạng thái giữa chừng (<c>resultCode</c> = <c>NIGHT_LOCKED</c>) hoặc thiếu giá (<c>THIEU_GIA</c>): KHÔNG ghi gì, danh sách mới ở
/// <see cref="Excluded"/> / <see cref="MissingRate"/> để hộp hiện lại.
/// </summary>
public class ReservationRoomPricesResultDTO : ICommandRequestResult
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Ngày hệ thống dùng để kiểm khoá.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Các đêm đổi giá (đã bỏ đêm không đổi gì).</summary>
    public List<ReservationRoomPriceChangeDTO> Changes { get; set; } = [];

    /// <summary>Đêm bị loại (khoá — <c>reason</c> POSTED / PAST / FINAL / HOURLY / NOT_IN_STAY).</summary>
    public List<ReservationRoomPriceExcludedDTO> Excluded { get; set; } = [];

    /// <summary>Đêm «tra lại bảng giá» mà VW-08 chưa có giá (<c>reason</c> THIEU_GIA).</summary>
    public List<ReservationRoomPriceExcludedDTO> MissingRate { get; set; } = [];

    /// <summary>Tổng chênh lệch (Σ giá mới − giá cũ của <see cref="Changes"/>).</summary>
    public decimal Diff { get; set; }

    /// <summary>Số đêm đổi.</summary>
    public int ChangedNights { get; set; }

    /// <summary>Số phòng-đơn có đêm đổi.</summary>
    public int ChangedRooms { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
