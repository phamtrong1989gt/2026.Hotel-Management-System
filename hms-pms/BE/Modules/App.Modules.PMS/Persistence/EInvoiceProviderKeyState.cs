namespace App.Modules.PMS.Persistence;

/// <summary>Trạng thái MỘT khoá riêng đã lưu của cấu hình — chỉ tên và cờ đã đặt, không giá trị (R-09-04-38).</summary>
/// <param name="KeyName">Tên khoá.</param>
/// <param name="IsSet">Cột <c>ValueEnc</c> khác trống.</param>
public sealed record EInvoiceProviderKeyState(string KeyName, bool IsSet);
