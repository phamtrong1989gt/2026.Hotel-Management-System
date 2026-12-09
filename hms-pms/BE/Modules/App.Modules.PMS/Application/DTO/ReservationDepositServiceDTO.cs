namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô «Phương thức cọc» ở form Tạo đơn (F-06-02 R-06-02-37): dịch vụ Payment + PaymentKind Deposit đang Sử dụng; <see cref="RequirePaymentRef"/> quyết định ô Mã tham chiếu có hiện / bắt buộc.</summary>
public class ReservationDepositServiceDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Dịch vụ tiền mặt — cần ca MỞ của người ghi (R-08-03-10).</summary>
    public bool IsCash { get; set; }

    /// <summary>Bắt buộc mã tham chiếu (R-08-03-17).</summary>
    public bool RequirePaymentRef { get; set; }
}
