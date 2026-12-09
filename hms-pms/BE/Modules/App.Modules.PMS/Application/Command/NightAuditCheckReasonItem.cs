namespace App.Modules.PMS.Application.Command;

/// <summary>Một lý do của lệnh Đóng ngày: MỘT lý do cho MỘT mã kiểm (R-11-02-28) — 10 đến 500 ký tự sau khi bỏ khoảng trắng; lý do cho mã kiểm không vướng mức Cảnh báo cần lý do bị bỏ qua (R-11-02-31).</summary>
public class NightAuditCheckReasonItem
{
    /// <summary>Mã kiểm (<c>NA-nn</c>).</summary>
    public string? CheckCode { get; set; }

    /// <summary>Lý do.</summary>
    public string? Reason { get; set; }
}
