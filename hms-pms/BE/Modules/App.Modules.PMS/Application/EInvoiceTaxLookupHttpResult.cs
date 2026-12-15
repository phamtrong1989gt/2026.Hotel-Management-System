namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lời gọi: mã HTTP (0 khi không tới được), thân, và câu lỗi đọc được (null khi nhận đủ phản hồi 2xx).</summary>
public sealed record EInvoiceTaxLookupHttpResult(int Status, string? Body, string? Error)
{
    /// <summary>Nhận được phản hồi 2xx trọn vẹn.</summary>
    public bool Ok => Error is null;
}
