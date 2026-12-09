using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lấy số giấy tờ của khách (R-09-01-23, VW-18).</summary>
public class EInvoiceIdCardQuery
{
    /// <summary>Mã khách.</summary>
    [Required(ErrorMessage = "Khách không được để trống")]
    public int? CustomerId { get; set; }
}
