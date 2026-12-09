namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM MÓC phát EV-12 (DEV CHỐT 3): gọi TRONG giao dịch TX-15 mỗi lần một hoá đơn sang Issued (R-09-02-16). Outbox dùng chung của lõi chưa có (A-55) ⇒ bản đăng ký hiện là <see cref="NoOpEInvoiceIssuedPublisher"/>; nối outbox = thay bản đăng ký, KHÔNG sửa dịch vụ.
/// </summary>
public interface IEInvoiceIssuedPublisher
{
    /// <summary>Hàm làm gì: ghi EV-12 vào hàng đợi sự kiện (cùng giao dịch). Tham số: <paramref name="issued"/>; <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: theo bản cài.</summary>
    /// <param name="issued">Nội dung sự kiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task PublishAsync(EInvoiceIssuedEvent issued, CancellationToken ct);
}
