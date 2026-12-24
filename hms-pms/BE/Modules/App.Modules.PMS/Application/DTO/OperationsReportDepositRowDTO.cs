namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đơn Booked có cọc (thẻ Tiền cọc nhận trước — R-15-05-25); hàng Tổng: Label + ReservationCount + Deposit + UnpaidDebit.</summary>
public class OperationsReportDepositRowDTO
{
    /// <summary>Nhãn hàng Tổng.</summary>
    public string? Label { get; set; }

    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Ngày nhận sớm nhất.</summary>
    public DateTime? EarliestCheckIn { get; set; }

    /// <summary>Số phòng-đơn Booked; trống ở hàng Tổng (R-15-05-25).</summary>
    public int? RoomCount { get; set; }

    /// <summary>Số bill có cọc (bill âm); trống ở hàng Tổng (R-15-05-25).</summary>
    public int? DepositBillCount { get; set; }

    /// <summary>Tiền cọc nhận trước = Σ |bill âm|.</summary>
    public decimal Deposit { get; set; }

    /// <summary>Dư nợ chưa nhận phòng = Σ bill dương (không bù trừ).</summary>
    public decimal UnpaidDebit { get; set; }

    /// <summary>Số đơn — chỉ hàng Tổng, dòng thường để trống.</summary>
    public int? ReservationCount { get; set; }
}
