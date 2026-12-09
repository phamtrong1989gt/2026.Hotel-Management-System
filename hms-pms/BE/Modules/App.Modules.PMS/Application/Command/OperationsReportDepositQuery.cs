namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc thẻ Tiền cọc nhận trước (F-15-05, LedgerType 2 — R-15-05-11, 12).</summary>
public class OperationsReportDepositQuery : OperationsReportPagedQuery
{
    /// <summary>Tìm kiếm: trống hoặc 2–100 ký tự (mã đặt phòng, người đặt, tên đối tác).</summary>
    public string? Keyword { get; set; }
}
