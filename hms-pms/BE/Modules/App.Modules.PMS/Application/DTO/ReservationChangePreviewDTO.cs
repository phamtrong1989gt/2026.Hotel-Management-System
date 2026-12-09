namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả xem trước thao tác nhạy cảm (dev 2026-12-03, GAP-3 / GAP-4): điều kiện chặn (<see cref="BlockCode"/> + câu máy chủ), nhóm đối tác sẽ áp, đêm tính lại (giá cũ → mới), đêm giữ nguyên theo lý do,
/// đêm thiếu giá (máy chủ sẽ chặn), phòng sẽ bị bỏ xếp, tồn của loại mới. Số liệu ĐỌC lúc xem; lúc lưu máy chủ tính lại dưới khoá.
/// </summary>
public class ReservationChangePreviewDTO
{
    public string? Mode { get; set; }
    public string? SystemDate { get; set; }
    public string? BlockCode { get; set; }
    public string? BlockMessage { get; set; }
    public bool EverHadReceivable { get; set; }
    public int? CurrentPartnerGroupId { get; set; }
    public string? CurrentPartnerGroupName { get; set; }
    public int? NewPartnerGroupId { get; set; }
    public string? NewPartnerGroupName { get; set; }
    public bool PartnerOutsideGroup { get; set; }
    public string? PartnerName { get; set; }
    public int AffectedRooms { get; set; }
    public int RecalculatedNights { get; set; }
    public decimal OldTotal { get; set; }
    public decimal NewTotal { get; set; }
    public List<ReservationChangePreviewNightDTO> Changed { get; set; } = [];
    public List<ReservationChangePreviewNightDTO> Kept { get; set; } = [];
    public List<DateTime> MissingDates { get; set; } = [];
    public string? MissingMessage { get; set; }
    public string? UnassignRoomCode { get; set; }
    public string? StockWarning { get; set; }
    public string? StockError { get; set; }
}
