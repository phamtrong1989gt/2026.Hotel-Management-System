namespace App.Modules.PMS.Application;

/// <summary>Phép chiếu cột giao dịch (VW-05) cho các bảng nhóm — chỉ cột báo cáo cần.</summary>
public class GuestReportTxRow
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn sử dụng.</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn chịu ghi nợ (folio).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Mã gán đã chép.</summary>
    public string? BindingCode { get; set; }

    /// <summary>Giảm giá toàn đơn.</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>Nature (0 Revenue · 1 Payment).</summary>
    public byte Nature { get; set; }

    /// <summary>PaymentKind.</summary>
    public byte? PaymentKind { get; set; }

    /// <summary>Tiền mặt.</summary>
    public bool IsCash { get; set; }

    /// <summary>Có tiền thật.</summary>
    public bool HasRealCash { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Ca.</summary>
    public int? ShiftId { get; set; }

    /// <summary>EReferentType (4 = cặp chết của lệnh chia — không phải tiền vào / ra).</summary>
    public byte? ReferentType { get; set; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tổng cộng có dấu.</summary>
    public decimal Total { get; set; }
}
