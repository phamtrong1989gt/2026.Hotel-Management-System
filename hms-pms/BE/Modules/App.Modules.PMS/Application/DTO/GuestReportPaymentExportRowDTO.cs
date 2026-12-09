namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng Xuất F-15-18: ba khối (Theo hình thức · Tiền mặt theo ca · Giao dịch) chung MỘT trang tính (IExportService một kiểu dòng — GAP G2).</summary>
public class GuestReportPaymentExportRowDTO
{
    /// <summary>Khối.</summary>
    public string Section { get; set; } = string.Empty;

    /// <summary>Nhãn (hình thức / ca / mã đơn).</summary>
    public string? Label { get; set; }

    /// <summary>Ngày kinh doanh (giao dịch).</summary>
    public DateTime? DateSystem { get; set; }

    /// <summary>Ngày giờ ghi (giao dịch).</summary>
    public DateTime? CreatedDate { get; set; }

    /// <summary>Số phòng.</summary>
    public string? RoomLabel { get; set; }

    /// <summary>Khách thanh toán.</summary>
    public string? GuestName { get; set; }

    /// <summary>Hình thức.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Loại.</summary>
    public string? PaymentKindLabel { get; set; }

    /// <summary>Tiền mặt.</summary>
    public bool? IsCash { get; set; }

    /// <summary>Số tiền / Thực thu.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Thanh toán.</summary>
    public decimal? Payment { get; set; }

    /// <summary>Đặt cọc.</summary>
    public decimal? Deposit { get; set; }

    /// <summary>Hoàn tiền.</summary>
    public decimal? Refund { get; set; }

    /// <summary>Ghi công nợ.</summary>
    public decimal? Receivable { get; set; }

    /// <summary>Thu.</summary>
    public decimal? CashIn { get; set; }

    /// <summary>Chi.</summary>
    public decimal? CashOut { get; set; }

    /// <summary>Mã tham chiếu.</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Ca.</summary>
    public string? ShiftLabel { get; set; }

    /// <summary>Loại giao dịch.</summary>
    public string? TransactionKind { get; set; }

    /// <summary>Người thu.</summary>
    public string? CreatedUserName { get; set; }
}
