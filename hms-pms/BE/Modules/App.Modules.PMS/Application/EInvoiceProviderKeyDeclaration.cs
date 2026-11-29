namespace App.Modules.PMS.Application;

/// <summary>Khai báo MỘT khoá riêng của một bộ chuyển đổi nhà cung cấp hoá đơn (R-09-04-7, -8).</summary>
/// <param name="KeyName">Tên khoá (đúng chữ, phân biệt hoa thường).</param>
/// <param name="IsRequired">Bắt buộc phải có giá trị.</param>
/// <param name="DataType">Kiểu của giá trị (<c>text</c> = chữ).</param>
/// <param name="DefaultValue">Giá trị mặc định của nhà cung cấp (giao diện điền sẵn; máy chủ KHÔNG tự chèn), <c>null</c> = không có.</param>
public sealed record EInvoiceProviderKeyDeclaration(string KeyName, bool IsRequired, string DataType = "text", string? DefaultValue = null);
