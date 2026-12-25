namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Gieo thẳng DÒNG ĐIỀU CHỈNH (<c>ReferentType</c> Edit = 2, <c>PostMode</c> 0, <c>Quantity</c> và tiền ÂM, <c>ReferentId</c> = gốc) đúng hình dòng mà lệnh «Điều chỉnh một phần» từng ghi (R-08-02-27).
/// Lệnh đó đã gỡ (Folio decisions #55 / #68 — sai thì huỷ rồi ghi mới) nhưng DỮ LIỆU CŨ còn dòng như vậy và các chỗ đọc (số lượng còn lại, Chuyển cặp gốc – dòng, Huỷ chặn HAS_ADJUSTMENT)
/// vẫn phải đúng ⇒ test của chúng gieo dòng này thay vì gọi lệnh.
/// </summary>
public static class FolioAdjustmentSeedKit
{
    /// <summary>Gieo một dòng điều chỉnh âm trỏ về giao dịch gốc <paramref name="rootId"/>; trả Id dòng.</summary>
    /// <param name="rig">Giàn Folio.</param>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="folioRoom">Folio (phòng-đơn).</param>
    /// <param name="serviceId">Dịch vụ của gốc.</param>
    /// <param name="rootId">Giao dịch gốc.</param>
    /// <param name="quantity">Số lượng trả (dương; dòng ghi ÂM).</param>
    /// <param name="total">Thành tiền trả (dương; dòng ghi ÂM).</param>
    /// <param name="page">Trang bill.</param>
    /// <returns>Id dòng điều chỉnh.</returns>
    public static int SeedAdjustmentLine(this FolioRig rig, int reservationId, int? folioRoom, int serviceId, int rootId, decimal quantity, decimal total, int page = 1)
        => rig.Base.SeedRaw("Transaction", ("HotelId", 1), ("ReservationId", reservationId), ("FolioReservationRoomId", folioRoom), ("ServiceId", serviceId), ("ServiceName", "Dịch vụ gieo"),
            ("IsDiscountTrans", 0), ("Nature", 0), ("ReferentId", rootId), ("ReferentType", 2), ("IsCash", 0), ("BillType", 0), ("Page", page), ("Price", FolioRig.Num(total / quantity)),
            ("Quantity", FolioRig.Num(-quantity)), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", FolioRig.Num(-total)), ("TotalService", "0.0"),
            ("TotalTax", "0.0"), ("Total", FolioRig.Num(-total)), ("IsNET", 0), ("DateSystem", FolioRig.Text(FolioRig.Today)), ("PostMode", 0), ("HasRealCash", 1),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    /// <summary>Gieo một dòng chi tiết ÂM (trả lại sản phẩm) của dòng điều chỉnh <paramref name="transactionId"/>.</summary>
    /// <param name="rig">Giàn Folio.</param>
    /// <param name="transactionId">Dòng điều chỉnh.</param>
    /// <param name="productId">Sản phẩm.</param>
    /// <param name="productName">Tên sản phẩm.</param>
    /// <param name="quantity">Số lượng trả (dương; dòng ghi ÂM).</param>
    /// <param name="price">Đơn giá.</param>
    /// <returns>Id dòng chi tiết.</returns>
    public static int SeedAdjustmentItem(this FolioRig rig, int transactionId, int productId, string productName, decimal quantity, decimal price)
        => rig.Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", transactionId), ("ProductId", productId), ("ProductName", productName), ("Quantity", FolioRig.Num(-quantity)),
            ("Price", FolioRig.Num(price)), ("Total", FolioRig.Num(-quantity * price)), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
}
