namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp chi tiết một đơn (F-15-19 VIEW_DETAIL, M7 — R-15-19-26, 30, 36).</summary>
public class GuestReportOrderDetailQuery : GuestReportPagedQuery
{
    /// <summary>Mã đơn (thuộc khách sạn đang chọn).</summary>
    public int ReservationId { get; set; }

    /// <summary>Mốc đọc của lần Xem (tuỳ chọn; trống ⇒ mốc hiện tại).</summary>
    public int? ReadMark { get; set; }
}
