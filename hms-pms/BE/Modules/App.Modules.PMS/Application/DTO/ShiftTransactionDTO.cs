namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng «Giao dịch của ca» (R-10-05-28): chỉ đọc, sắp theo giờ ghi tăng dần.</summary>
public class ShiftTransactionDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Mã đơn đặt phòng (MOD-10 không đọc VW-04).</summary>
    public int ReservationId { get; set; }

    /// <summary>Tên dịch vụ / phương thức đã chép vào giao dịch.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Giao dịch tiền mặt.</summary>
    public bool IsCash { get; set; }

    /// <summary>Có tiền mặt thật (0 = dòng sửa sổ).</summary>
    public bool HasRealCash { get; set; }

    /// <summary>Mã tham chiếu thanh toán (trống nếu không có).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Số tiền có dấu (âm = thu, dương = chi).</summary>
    public decimal Total { get; set; }
}
