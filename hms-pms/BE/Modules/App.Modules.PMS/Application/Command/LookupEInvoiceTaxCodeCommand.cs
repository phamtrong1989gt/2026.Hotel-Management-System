using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tra cứu người mua theo mã số thuế (gửi trong thân — mã không nằm trên địa chỉ, nhật ký truy cập).</summary>
public class LookupEInvoiceTaxCodeCommand
{
    [Required(ErrorMessage = "Nhập mã số thuế cần tra cứu")]
    [MaxLength(20, ErrorMessage = "Mã số thuế tối đa 20 ký tự")]
    public string TaxCode { get; set; } = string.Empty;
}
