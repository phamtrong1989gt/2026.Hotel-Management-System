namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ô (đêm) của lưới giá — cờ để tô / khoá (ui-design-detail 2.4.2, 2.4.5).</summary>
public class ReservationPriceGridCellDTO
{
    /// <summary>Ngày của đêm (00:00).</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá chốt của đêm (VND).</summary>
    public decimal Price { get; set; }

    /// <summary>Giá đã gồm thuế phí (null = theo dịch vụ ROOM_DAY).</summary>
    public bool? IsNET { get; set; }

    /// <summary>Giá nhập tay (cột <c>ReservationRoomPrice.IsManual</c>).</summary>
    public bool IsManual { get; set; }

    /// <summary>Đêm đã có tiền phòng hiệu lực trên Folio (VW-06: ROOM_DAY gốc, không trang 100, phòng phát sinh = phòng-đơn).</summary>
    public bool IsPosted { get; set; }

    /// <summary>Lý do khoá sửa (thứ tự kiểm): <c>POSTED</c> đã ghi tiền phòng · <c>PAST</c> trước ngày hệ thống · <c>FINAL</c> phòng-đơn nhóm cuối · <c>HOURLY</c> thuê giờ · <c>NONE</c> sửa được.</summary>
    public string LockReason { get; set; } = "NONE";
}
