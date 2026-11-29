namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm khách (POST CreateCustomer, key K68) — ĐƯỜNG THÊM của hộp thoại và MỖI DÒNG của Nhập Excel. Mười hai ô nhập ở <see cref="CustomerInputCommand"/>.
/// KHÔNG có <c>IsAnonymized</c> / <c>IdDocRevision</c> / <c>MergedIntoId</c> / cột kiểm toán (máy chủ đặt).
/// </summary>
public class CreateCustomerCommand : CustomerInputCommand
{
    /// <summary>Khách sạn giao diện đang XEM — chỉ để ĐỐI CHIẾU: khác khách sạn của vai trò ⇒ 403 (R-03-03-3/5). Không bao giờ ghi vào bản ghi.</summary>
    public int? HotelId { get; set; }

    /// <summary>true = người dùng đã chọn «Vẫn tạo mới» ở hộp cảnh báo trùng (R-03-03-25); không mở được chặn «trùng giấy tờ và quốc tịch» (R-03-03-26).</summary>
    public bool? ConfirmWarnings { get; set; }

    /// <summary>Ô tick «Khách đồng ý nhận thông báo qua Email, SMS» — mặc định không tick (R-03-03-28).</summary>
    public bool AllowNotification { get; set; }
}
