namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc màn «Phụ phí đến sớm và về muộn»: mọi thứ của một nhóm đối tác trong khách sạn đang mở (F-04-03).</summary>
public class GetTicketPriceEALBoardCommand
{
    /// <summary>Nhóm đối tác muốn xem; trống hoặc không thuộc khách sạn đang mở ⇒ máy chủ tự chọn nhóm đầu.</summary>
    public int? PartnerGroupId { get; set; }
}
