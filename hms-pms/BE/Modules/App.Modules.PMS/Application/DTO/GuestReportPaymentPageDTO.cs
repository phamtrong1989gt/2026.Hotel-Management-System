namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả F-15-18 (M5): bảng giao dịch (trang) + hai bảng tổng (toàn kết quả, chỉ ở lần gọi đầu).</summary>
public class GuestReportPaymentPageDTO : GuestReportPageDTO<GuestReportPaymentRowDTO>
{
    /// <summary>Bảng theo hình thức.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportPaymentMethodRowDTO> Methods { get; set; } = [];

    /// <summary>Hàng Tổng cộng của bảng theo hình thức.</summary>
    public GuestReportPaymentMethodRowDTO? MethodTotal { get; set; }

    /// <summary>Bảng tiền mặt theo ca.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportShiftRowDTO> Shifts { get; set; } = [];

    /// <summary>Hàng Tổng cộng của bảng ca.</summary>
    public GuestReportShiftRowDTO? ShiftTotal { get; set; }

    /// <summary>Phép kiểm chéo R-15-18-29 không chạy (ô Ca có giá trị và hộp huỷ tắt) ⇒ hiện chú thích.</summary>
    public bool CrossCheckSkipped { get; set; }
}
