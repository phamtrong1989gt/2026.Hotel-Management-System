namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả F-15-15 (M2).</summary>
public class GuestReportCancelPageDTO : GuestReportPageDTO<GuestReportCancelRowDTO>
{
    /// <summary>Cách tính đã dùng (0 Ngày nhận, 1 Ngày đặt).</summary>
    public int BasisMode { get; set; }

    /// <summary>Khách sạn chưa gán CANCEL_FEE và kỳ không có giao dịch phí huỷ ⇒ cột Phí huỷ «-» + cảnh báo.</summary>
    public bool CancelFeeNotConfigured { get; set; }
}
