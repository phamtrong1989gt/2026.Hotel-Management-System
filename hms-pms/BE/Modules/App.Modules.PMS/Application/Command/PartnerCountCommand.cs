namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đếm cho hàng chip trạng thái (GET Count): CÙNG bộ lọc với <see cref="PartnerSearchPagedCommand"/> (kể cả <c>HotelId</c> đọc chéo); dịch vụ bỏ qua cột chip <c>Status</c> và phân trang.</summary>
public class PartnerCountCommand : PartnerSearchPagedCommand
{
}
