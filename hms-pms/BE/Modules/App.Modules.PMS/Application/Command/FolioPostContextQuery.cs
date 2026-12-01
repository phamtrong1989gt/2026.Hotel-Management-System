namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc ngữ cảnh các hộp ghi (GET GetPostContext; M5, M8, M9, M10): ngày hệ thống (làm <c>ExpectedDate</c>), cấu hình, danh sách dịch vụ theo loại hộp, điều kiện mở nút của đơn.</summary>
public class FolioPostContextQuery
{
    /// <summary>Id đơn (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Loại hộp: <c>service</c> (M5) · <c>compensation</c> (M8) · <c>discount</c> (M9) · <c>payment</c> (M10, kèm <see cref="PaymentKind"/>).</summary>
    public string Kind { get; set; } = "service";

    /// <summary>Loại giao dịch thanh toán của hộp M10: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác.</summary>
    public byte? PaymentKind { get; set; }
}
