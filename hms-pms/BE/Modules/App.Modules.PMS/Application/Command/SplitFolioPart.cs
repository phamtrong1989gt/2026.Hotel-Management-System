namespace App.Modules.PMS.Application.Command;

/// <summary>Một phần chuyển sang bill khác.</summary>
public class SplitFolioPart
{
    /// <summary>Folio đích: 0 = sổ quỹ chung, còn lại = Id phòng-đơn của cùng đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Trang đích.</summary>
    public int Page { get; set; }

    /// <summary>Số tiền (số dương, tròn đồng).</summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Phòng được TÍNH phần này (R-08-05-38, dev 2026-12-11): trống = theo Folio đích; 0 = không gắn phòng; &gt; 0 = phòng-đơn của cùng đơn.
    /// Phần ở NGAY bill đang giữ phiếu (cùng Folio, cùng trang) bắt buộc mang phòng này — chỉ gắn phòng, tiền không đổi chỗ.
    /// </summary>
    public int? UseRoomKey { get; set; }
}
