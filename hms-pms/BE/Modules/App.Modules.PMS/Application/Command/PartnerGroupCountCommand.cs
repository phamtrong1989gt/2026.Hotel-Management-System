namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh đếm cho hàng chip trạng thái (GET Count): CÙNG bộ lọc với <see cref="PartnerGroupSearchPagedCommand"/> (kể cả <c>HotelId</c> đọc chéo); dịch vụ bỏ qua cột chip <c>Status</c> và phân trang để mỗi chip tự đếm nhóm của nó (Rule 16).
/// </summary>
public class PartnerGroupCountCommand : PartnerGroupSearchPagedCommand
{
}
