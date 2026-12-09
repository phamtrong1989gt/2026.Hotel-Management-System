namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng của lệnh Lưu nháp (R-12-04-18): số đếm (null = xoá số đếm) + ghi chú dòng (≤ 400).</summary>
public class StockCountDraftLineItem
{
    /// <summary>Id dòng.</summary>
    public int LineId { get; set; }

    /// <summary>Số đếm 0…9,999,999.999, ≤ 3 số lẻ; null = chưa có.</summary>
    public decimal? CountedQuantity { get; set; }

    /// <summary>Ghi chú dòng (cắt khoảng trắng; rỗng = xoá).</summary>
    public string? Note { get; set; }
}
