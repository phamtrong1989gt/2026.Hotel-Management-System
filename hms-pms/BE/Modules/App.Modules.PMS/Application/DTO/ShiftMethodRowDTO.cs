namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng «theo phương thức thanh toán» của kết quả Xem chênh lệch / báo cáo bàn giao (R-10-02-20, R-10-05-18): nhóm theo <c>ServiceId</c>, tên là <c>ServiceName</c> đã chép vào giao dịch.</summary>
public class ShiftMethodRowDTO
{
    /// <summary>Mã dịch vụ thanh toán.</summary>
    public int ServiceId { get; set; }

    /// <summary>Tên phương thức (đã chép vào giao dịch).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Cột Tiền mặt «có» khi <c>IsCash</c>.</summary>
    public bool IsCash { get; set; }

    /// <summary>Số giao dịch thu (<c>Total</c> âm).</summary>
    public int ReceiptCount { get; set; }

    /// <summary>Tổng thu (giá trị tuyệt đối).</summary>
    public decimal ReceiptTotal { get; set; }

    /// <summary>Số giao dịch chi (<c>Total</c> dương).</summary>
    public int PaymentCount { get; set; }

    /// <summary>Tổng chi.</summary>
    public decimal PaymentTotal { get; set; }

    /// <summary>Thu trừ chi.</summary>
    public decimal Net { get; set; }
}
