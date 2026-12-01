using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn khối «Điều kiện trả phòng» trên thẻ Folio (GET CheckoutCondition; F-08-09 R-08-09-67, 68, M24): chạy cùng kiểm của GATE-03 (phòng-đơn đang ở) hoặc GATE-04 (phòng-đơn Booked) ở chế độ XEM TRƯỚC, chỉ đọc.</summary>
public class FolioCheckoutConditionQuery
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int ReservationId { get; set; }

    /// <summary>Folio phòng cần kiểm: Id phòng-đơn (&gt; 0; sổ quỹ chung không có điều kiện trả phòng).</summary>
    [Required(ErrorMessage = "Hãy chọn Folio")]
    public int FolioKey { get; set; }
}
