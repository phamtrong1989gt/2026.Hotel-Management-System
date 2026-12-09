using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tiêu chí khớp của một khách trùng — lấy nhãn đầu tiên theo thứ tự (R-03-03-24).</summary>
public enum ECustomerDuplicateType
{
    /// <summary>Trùng cả số giấy tờ và quốc tịch.</summary>
    [Display(Name = "Trùng giấy tờ và quốc tịch")]
    IdAndNationality = 0,

    /// <summary>Trùng số giấy tờ, khác quốc tịch.</summary>
    [Display(Name = "Trùng giấy tờ, khác quốc tịch")]
    IdOtherNationality = 1,

    /// <summary>Trùng điện thoại.</summary>
    [Display(Name = "Trùng điện thoại")]
    Phone = 2,

    /// <summary>Trùng họ tên, ngày sinh và quốc tịch — CHỈ ở Xem trước sao chép, cho khách không số giấy tờ và không điện thoại (F-03-08 R-03-08-10).</summary>
    [Display(Name = "Trùng họ tên, ngày sinh và quốc tịch")]
    NameBirthdayNationality = 3,
}
