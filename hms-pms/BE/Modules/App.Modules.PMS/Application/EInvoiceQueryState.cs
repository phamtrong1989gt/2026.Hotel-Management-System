namespace App.Modules.PMS.Application;

/// <summary>Trạng thái hoá đơn ở nhà cung cấp theo Tra cứu (R-09-02-19, 20).</summary>
public enum EInvoiceQueryState
{
    /// <summary>Chưa có hoá đơn ở nhà cung cấp.</summary>
    NotFound = 0,

    /// <summary>Đã phát hành.</summary>
    Issued = 1,

    /// <summary>Đang xử lý.</summary>
    Processing = 2,

    /// <summary>Đã huỷ (tra cứu sau lệnh Huỷ quá hạn — R-09-03-16).</summary>
    Cancelled = 3,
}
