namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc màn «Giá theo giờ»: mọi thứ của một nhóm đối tác trong khách sạn đang mở (F-04-02).</summary>
public class GetTicketPriceForHourBoardCommand
{
    /// <summary>Nhóm đối tác muốn xem; trống hoặc không thuộc khách sạn đang mở ⇒ máy chủ tự chọn nhóm đầu.</summary>
    public int? PartnerGroupId { get; set; }
}
