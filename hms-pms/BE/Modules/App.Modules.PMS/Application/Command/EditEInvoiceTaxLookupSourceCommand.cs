using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Sửa một nguồn tra cứu mã số thuế.</summary>
public class EditEInvoiceTaxLookupSourceCommand : CreateEInvoiceTaxLookupSourceCommand
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu nguồn cần sửa")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Thiếu mốc dữ liệu, vui lòng mở lại hộp")]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
