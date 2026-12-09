namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một dòng của lần Điều chỉnh sau Check-out / sau đóng ngày (F-08-08): <see cref="Kind"/> = <c>edit</c> (dạng a, có gốc — R-08-08-5, 9) · <c>add</c> (dạng b, dòng bổ sung — R-08-08-10, 11) · <c>reverse</c> (dạng c, đảo dấu thanh toán của ngày đã đóng — R-08-08-12…14).
/// Dòng cân KHÔNG khai ở đây (xem <see cref="FolioAdjustBalanceLine"/>).
/// </summary>
public class FolioAdjustLine
{
    /// <summary>edit · add · reverse.</summary>
    public string? Kind { get; set; }

    /// <summary>Giao dịch gốc (edit, reverse).</summary>
    public int? RootId { get; set; }

    /// <summary>Kiểu nhập của edit: quantity · amount · percent · products.</summary>
    public string? Mode { get; set; }

    /// <summary>Số lượng (edit quantity: số giảm q &gt; 0; add: số lượng &gt; 0).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Số tiền giảm D (edit amount).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Phần trăm p (edit percent; 0 &lt; p ≤ 100, ≤ 3 chữ số thập phân).</summary>
    public decimal? Percent { get; set; }

    /// <summary>Sản phẩm (edit products: số lượng trả từng sản phẩm; add với dịch vụ <c>BillType</c> 1).</summary>
    public List<FolioProductLine>? Products { get; set; }

    /// <summary>Dịch vụ (add).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Giá do kế toán nhập (add; trống = giá niêm yết; KHÔNG áp IsAllowEditPrice — R-08-08-11).</summary>
    public decimal? Price { get; set; }

    /// <summary>Phòng phát sinh (add; bắt buộc khi dịch vụ RequireRoom; bất kỳ phòng-đơn của đơn).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Có trả / nhận tiền mặt thật (reverse; chỉ false cho tiền mặt thuộc ca đã chốt số đếm — R-08-08-14).</summary>
    public bool? HasRealCash { get; set; }

    /// <summary>Trang (bill điều chỉnh) của dòng; trống = trang của lệnh.</summary>
    public int? Page { get; set; }
}
