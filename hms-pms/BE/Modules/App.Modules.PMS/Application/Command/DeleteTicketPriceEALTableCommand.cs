using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xoá một bảng phụ phí cùng mọi mốc của hai phần.</summary>
public class DeleteTicketPriceEALTableCommand
{
    /// <summary>Id bảng.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id bảng phụ phí không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mốc khoá lạc quan của bảng lúc bấm xoá.</summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
