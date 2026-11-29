using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm khách trùng cho hộp cảnh báo (POST FindDuplicates — R-03-03-24…26, 31). POST để số giấy tờ / điện thoại không nằm trên URL. Bộ gán chuẩn hoá như lệnh ghi.
/// </summary>
public class FindCustomerDuplicatesCommand
{
    private string? _identificationCard;
    private string? _phone;

    /// <summary>Id khách đang sửa; trống = chế độ thêm.</summary>
    public int? Id { get; set; }

    /// <summary>Khách sạn đang xem — chỉ để đối chiếu (403 khi khác khách sạn của vai trò).</summary>
    public int? HotelId { get; set; }

    /// <summary>Số giấy tờ đang nhập.</summary>
    [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
    public string? IdentificationCard
    {
        get => _identificationCard;
        set => _identificationCard = CustomerRules.NormalizeIdentificationCard(value);
    }

    /// <summary>Quốc tịch đang chọn.</summary>
    public int? NationalityId { get; set; }

    /// <summary>Điện thoại đang nhập.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = CustomerRules.BlankToNull(value);
    }
}
