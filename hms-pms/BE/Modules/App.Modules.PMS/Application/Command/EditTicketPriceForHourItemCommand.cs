using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa mốc giờ. <c>TicketPriceForHourId</c> chỉ để đối chiếu: mốc không thuộc tiêu đề đã nêu coi như không tìm thấy (R-04-02-20).</summary>
public class EditTicketPriceForHourItemCommand : TicketPriceForHourItemCommandBase
{
    /// <summary>Id mốc.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id mốc giờ không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Giờ + bảy giá của mốc LÚC MỞ hộp Sửa (khoá lạc quan của bảng mốc — A-142, Dev chốt theo đề xuất reviewer 2026-12-03): lệch giá trị đang lưu ⇒ ERR-STATE, giao diện nạp lại mốc.</summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public TicketPriceItemExpected? Expected { get; set; }
}
