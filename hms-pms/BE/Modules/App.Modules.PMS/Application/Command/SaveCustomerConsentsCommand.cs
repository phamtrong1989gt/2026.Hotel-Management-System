using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lưu hộp «Đồng ý nhận thông báo» (PUT SaveConsents — F-03-04, R-03-04-9/11).</summary>
public class SaveCustomerConsentsCommand
{
    /// <summary>Khách.</summary>
    [Range(1, int.MaxValue, ErrorMessage = CustomerRules.RequiredMessage)]
    public int CustomerId { get; set; }

    /// <summary>Khách sạn đang xem — chỉ để đối chiếu (403 khi khác khách sạn của vai trò).</summary>
    public int? HotelId { get; set; }

    /// <summary>Giá trị công tắc của từng kênh; kênh không đổi không ghi.</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    public List<CustomerConsentItemCommand> Channels { get; set; } = [];
}
