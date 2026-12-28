namespace App.Modules.PMS.Application;

/// <summary>Mã và nhãn các dòng ở phần tổng của Phiếu thanh toán (R-08-07-9). Bản in lấy nhãn ở đây; giao diện dịch khoá <c>folio.receipt.total.[mã]</c> (test FE so hai bên).</summary>
public static class FolioReceiptTotalKeys
{
    /// <summary>Tổng «Thành tiền» của bảng dịch vụ.</summary>
    public const string Service = "service";

    /// <summary>Giảm giá toàn đơn và đền bù.</summary>
    public const string Discount = "discount";

    /// <summary>Điều chỉnh giảm mà dòng gốc không cùng trang.</summary>
    public const string Adjustment = "adjustment";

    /// <summary>Tiền dịch vụ sau khi trừ các khoản giảm.</summary>
    public const string Payable = "payable";

    /// <summary>Thay <see cref="Payable"/> khi các khoản giảm lớn hơn tiền dịch vụ.</summary>
    public const string PayableBack = "payableBack";

    /// <summary>Thanh toán và đặt cọc, không gồm công nợ đối tác.</summary>
    public const string Paid = "paid";

    /// <summary>Hoàn tiền.</summary>
    public const string Refunded = "refunded";

    /// <summary>Thay <see cref="Refunded"/> khi trong đó có khoản thu bị huỷ.</summary>
    public const string RefundedOrVoided = "refundedOrVoided";

    /// <summary>Công nợ đối tác.</summary>
    public const string Receivable = "receivable";

    /// <summary>Thay <see cref="Receivable"/> khi phạm vi in chỉ còn phần đảo công nợ.</summary>
    public const string ReceivableBack = "receivableBack";

    /// <summary>Số khách còn phải trả (luôn in, kể cả 0).</summary>
    public const string Remaining = "remaining";

    /// <summary>Thay <see cref="Remaining"/> khi khách trả thừa.</summary>
    public const string RemainingBack = "remainingBack";

    /// <summary>Nhãn tiếng Việt in trên phiếu.</summary>
    /// <param name="key">Mã dòng.</param>
    /// <returns>Nhãn.</returns>
    public static string Label(string key) => key switch
    {
        Service => "Tiền dịch vụ",
        Discount => "Giảm giá",
        Adjustment => "Điều chỉnh giảm",
        Payable => "Phải thanh toán",
        PayableBack => "Khách sạn phải hoàn khách",
        Paid => "Khách đã trả",
        Refunded => "Đã hoàn lại khách",
        RefundedOrVoided => "Đã hoàn / huỷ khoản thu",
        Receivable => "Công ty trả sau",
        ReceivableBack => "Giảm khoản công ty trả sau",
        Remaining => "Còn phải trả",
        RemainingBack => "Khách sạn còn phải hoàn khách",
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Mã dòng tổng của phiếu không có nhãn."),
    };
}
