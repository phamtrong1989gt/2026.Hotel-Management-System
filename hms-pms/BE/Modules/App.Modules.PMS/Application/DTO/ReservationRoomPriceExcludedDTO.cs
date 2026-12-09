namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đêm KHÔNG đổi được (bị loại / thiếu giá) kèm lý do đọc được.</summary>
public class ReservationRoomPriceExcludedDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Mã phòng đã xếp (trống = chưa xếp).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Ngày của đêm.</summary>
    public DateTime Date { get; set; }

    /// <summary>Mã lý do: POSTED · PAST · FINAL · HOURLY · NOT_IN_STAY · THIEU_GIA.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Câu cho người dùng (vd «Đêm 05/12/2026 đã có giao dịch tiền phòng»).</summary>
    public string Message { get; set; } = string.Empty;
}
