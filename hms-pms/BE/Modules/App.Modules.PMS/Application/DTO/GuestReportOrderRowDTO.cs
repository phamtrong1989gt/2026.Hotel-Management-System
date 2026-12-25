namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đơn của F-15-19 (R-15-19-15…21; THÊM Trạng thái đơn — DEV CHỐT 5). Hàng Tổng dùng cùng kiểu (Count, Nights, cột tiền).</summary>
public class GuestReportOrderRowDTO
{
    /// <summary>Mã đơn (0 ở hàng Tổng).</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Trạng thái đơn (EReservationRoomStatus).</summary>
    public int? OrderStatus { get; set; }

    /// <summary>Nhãn Trạng thái đơn.</summary>
    public string? OrderStatusLabel { get; set; }

    /// <summary>Khách (OrdererFullName, trống thì khách đại diện của phòng-đơn đầu tiên).</summary>
    public string? GuestName { get; set; }

    /// <summary>Đối tác.</summary>
    public string? PartnerName { get; set; }

    /// <summary>Số phòng (Room.Code tăng dần, «Chưa xếp N»; «-» khi không có phòng-đơn).</summary>
    public string RoomCodes { get; set; } = "-";

    /// <summary>Ngày nhận sớm nhất.</summary>
    public DateTime? CheckIn { get; set; }

    /// <summary>Ngày trả muộn nhất.</summary>
    public DateTime? CheckOut { get; set; }

    /// <summary>Số đêm (theo lịch, phòng-đêm).</summary>
    public int? Nights { get; set; }

    /// <summary>Tiền phòng.</summary>
    public decimal RoomCharge { get; set; }

    /// <summary>Dịch vụ khác.</summary>
    public decimal OtherServices { get; set; }

    /// <summary>Tiền DV = Tiền phòng + Dịch vụ khác (review UX 2026-12-24 D12: màn và tệp Xuất chỉ hiện MỘT cột tiền dịch vụ; hai phần giữ lại để kiểm Tổng cộng).</summary>
    public decimal ServiceAmount { get; set; }

    /// <summary>Giảm giá toàn đơn.</summary>
    public decimal Discount { get; set; }

    /// <summary>Tổng cộng.</summary>
    public decimal Total { get; set; }

    /// <summary>Đã thanh toán (số đối).</summary>
    public decimal Paid { get; set; }

    /// <summary>Ghi công nợ đối tác (số đối).</summary>
    public decimal Receivable { get; set; }

    /// <summary>Còn lại = Tổng cộng − Đã thanh toán.</summary>
    public decimal Remaining { get; set; }

    /// <summary>Công nợ đối tác còn lại (VW-20 tại D — chỉ để xem).</summary>
    public decimal PartnerDebtRemaining { get; set; }

    /// <summary>Đơn có giao dịch (mở hộp chi tiết được).</summary>
    public bool HasTransactions { get; set; }

    /// <summary>Số đơn (hàng Tổng).</summary>
    public int? Count { get; set; }
}
