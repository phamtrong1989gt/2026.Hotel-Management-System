namespace App.Modules.PMS.Application.DTO;

/// <summary>Một thẻ Trang (bill) của Folio đang chọn (R-08-01-8): «TRANG n» kèm số dư; trang 100 «HỦY» (số dư 0); bill chưa có giao dịch «CHƯA TẠO» (kèm dấu «có thông tin khách» nếu đã có <c>FolioPageInfo</c>).</summary>
public class FolioPageTabDTO
{
    /// <summary>Số trang 1..99, hoặc 100 (đã huỷ).</summary>
    public int Page { get; set; }

    /// <summary>Số dư bill (trang 100 tự bằng 0).</summary>
    public decimal Balance { get; set; }

    /// <summary>Số giao dịch của bill (0 = «CHƯA TẠO»).</summary>
    public int Count { get; set; }

    /// <summary>Bill đã có thông tin khách.</summary>
    public bool HasInfo { get; set; }
}
