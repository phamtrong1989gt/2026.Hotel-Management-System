namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của F-15-15 (loại phòng hoặc nhóm nguồn khách) — R-15-15-11, 17, 18.</summary>
public class GuestReportCancelRowDTO
{
    /// <summary>Mã loại phòng / nhóm (null ở «Chưa xếp nhóm» và hàng Tổng).</summary>
    public int? Id { get; set; }

    /// <summary>Tên dòng.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Phòng-đơn đã đặt (mẫu số).</summary>
    public int Booked { get; set; }

    /// <summary>Huỷ.</summary>
    public int Cancelled { get; set; }

    /// <summary>Không đến.</summary>
    public int NoShow { get; set; }

    /// <summary>Tỷ lệ huỷ % (null ⇒ «-»).</summary>
    public decimal? CancelPercent { get; set; }

    /// <summary>Tỷ lệ không đến %.</summary>
    public decimal? NoShowPercent { get; set; }

    /// <summary>Tỷ lệ huỷ và không đến %.</summary>
    public decimal? CancelNoShowPercent { get; set; }

    /// <summary>Phí huỷ ghi trong kỳ (null ⇒ «-» khi chưa cấu hình CANCEL_FEE).</summary>
    public decimal? CancelFee { get; set; }
}
