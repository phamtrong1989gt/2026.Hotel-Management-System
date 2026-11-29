namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp xác nhận xoá giá trị khoá của cấu hình đã có hoá đơn dùng (R-09-04-10). Xác nhận = gửi lại kèm <c>ConfirmRemoveValues</c> = true.</summary>
public class EInvoiceRemoveConfirmDTO
{
    /// <summary>Tên giá trị sẽ xoá.</summary>
    public List<string> KeyNames { get; set; } = [];

    /// <summary>Số hoá đơn dùng cấu hình.</summary>
    public int UsedCount { get; set; }

    /// <summary>Câu xác nhận.</summary>
    public string Message { get; set; } = string.Empty;
}
