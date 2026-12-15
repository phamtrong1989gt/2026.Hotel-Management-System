using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>Cách gọi nguồn tra cứu mã số thuế (quyết định EInvoice #41; <c>tinyint</c>; <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02).</summary>
[CategoryEnum]
public enum EInvoiceTaxLookupMethod : byte
{
    /// <summary>GET.</summary>
    [Display(Name = "GET")]
    Get = 0,

    /// <summary>POST.</summary>
    [Display(Name = "POST")]
    Post = 1,
}
