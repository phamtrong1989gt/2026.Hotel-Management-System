namespace App.Modules.PMS.Application;

/// <summary>Kế hoạch ghi khoá của một lệnh Thêm / Sửa cấu hình (hàm thuần <see cref="EInvoiceProviderKeyPlanner"/>).</summary>
/// <param name="Secret">Việc làm với <c>ApiSecret</c>.</param>
/// <param name="Keys">Việc làm với từng khoá riêng (gồm khoá đang lưu không còn trong bộ mới khi đổi nhà cung cấp).</param>
/// <param name="Removed">Tên giá trị ĐANG CÓ mà người dùng bỏ (<c>ApiUsername</c> · <c>ApiSecret</c> · tên khoá) — nền của hộp xác nhận R-09-04-10.</param>
public sealed record EInvoiceProviderKeyPlan(EInvoiceSecretChange Secret, IReadOnlyList<EInvoiceSecretChange> Keys, IReadOnlyList<string> Removed);
