namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc thông tin khách của một bill (GET GetPageInfo; M3): giá trị đang có và <c>UpdatedDate ?? CreatedDate</c> làm <c>ExpectedUpdatedDate</c> (R-08-01-25); chưa có dòng ⇒ trống, không tạo.</summary>
public class FolioPageInfoQuery
{
    /// <summary>Id đơn (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Folio: 0 = sổ quỹ chung (MAIN), số khác = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Trang (bill) 1..99.</summary>
    public int Page { get; set; } = 1;
}
