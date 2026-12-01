namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh Xoá thông tin khách của đơn (R-08-01-27): số bill (dòng <c>FolioPageInfo</c>) đã xoá.</summary>
public class FolioClearResultDTO
{
    /// <summary>Số bill đã xoá thông tin khách.</summary>
    public int Deleted { get; set; }
}
