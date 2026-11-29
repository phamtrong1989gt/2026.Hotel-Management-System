namespace App.Modules.PMS.Application;

/// <summary>Một lỗi đầu vào của module hoá đơn điện tử: mã kỹ thuật (bảng «Ngoại lệ &amp; mã lỗi» của F-09-04 / F-09-05), câu hiện cho người dùng, ô đặt lỗi. KHÔNG bao giờ chứa giá trị khoá.</summary>
/// <param name="Code">Mã lỗi.</param>
/// <param name="Message">Câu lỗi.</param>
/// <param name="Field">Tên ô (thuộc tính lệnh hoặc tên khoá riêng); <c>null</c> = lỗi chung.</param>
public sealed record EInvoiceInputError(string Code, string Message, string? Field = null);
