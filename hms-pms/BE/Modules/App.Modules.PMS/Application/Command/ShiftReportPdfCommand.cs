using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh in báo cáo bàn giao ca ra PDF (M15).</summary>
public class ShiftReportPdfCommand
{
    /// <summary>Mã ca.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ca")]
    public int Id { get; set; }

    /// <summary>In kèm danh sách giao dịch của ca (bỏ qua khi số tiền đang bị ẩn với người xem).</summary>
    public bool WithAppendix { get; set; }
}
