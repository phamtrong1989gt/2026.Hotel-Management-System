using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần chung của dòng ĐIỀU CHỈNH (<c>ReferentType</c> Edit) còn dùng cho «Điều chỉnh sau Check-out / sau đóng ngày» (<c>AdjustAfter</c>, F-08-08) và đọc dữ liệu cũ (số lượng còn lại, huỷ).
/// Lệnh «Điều chỉnh một phần» (<c>AdjustPartial</c>, M6) đã GỠ theo Folio decisions #55 (gỡ lối vào) và #68 (sai thì huỷ rồi ghi mới): không còn đường sửa số tiền tại chỗ.
/// </summary>
public partial class FolioService
{
    private const byte ReferentCancel = 0;
    private const byte ReferentCreateCancel = 1;
    private const byte ReferentEdit = 2;
    private const byte ReferentReplace = 3;
    private const string ModeQuantity = "quantity";
    private const string ModeProducts = "products";
    private const string ModePercent = "percent";
    private const string ModeAmount = "amount";

    /// <summary>Phần còn lại của một giao dịch gốc sau các dòng điều chỉnh còn hiệu lực đã trỏ về nó (R-08-02-27): số lượng và từng thành phần tiền.</summary>
    private sealed record AdjustRemain(decimal Quantity, decimal Discount, decimal First, decimal Service, decimal Tax, decimal Total);

    private static AdjustRemain RemainOf(Transaction root, List<Transaction> adjustments) => new(
        root.Quantity - adjustments.Sum(x => Math.Abs(x.Quantity)),
        root.TotalDiscount + adjustments.Sum(x => x.TotalDiscount),
        root.TotalFirstTax + adjustments.Sum(x => x.TotalFirstTax),
        root.TotalService + adjustments.Sum(x => x.TotalService),
        root.TotalTax + adjustments.Sum(x => x.TotalTax),
        root.Total + adjustments.Sum(x => x.Total));

    /// <summary>Dòng điều chỉnh lấy từ gốc (R-08-02-27): dịch vụ, giá, thuế, phí, Folio, trang, phòng-đơn phát sinh; số lượng và các thành phần tiền ÂM; <c>ReferentId</c> = gốc, <c>ReferentType</c> Edit; <c>Note</c> = lý do.</summary>
    private Transaction NewAdjustment(Transaction root, decimal quantity, decimal discount, decimal first, decimal service, decimal tax, string reason, DateTime date) => new()
    {
        HotelId = root.HotelId, ReservationId = root.ReservationId, UseReservationRoomId = root.UseReservationRoomId, FolioReservationRoomId = root.FolioReservationRoomId, RoomId = root.RoomId,
        ServiceId = root.ServiceId, ServiceName = root.ServiceName, BindingCode = root.BindingCode, IsDiscountTrans = root.IsDiscountTrans,
        Nature = root.Nature, PaymentKind = root.PaymentKind, IsCash = false, BillType = root.BillType, Page = root.Page,
        Price = root.Price, Quantity = quantity, TaxRate = root.TaxRate, ServiceRate = root.ServiceRate, DiscountRate = root.DiscountRate, DiscountPrice = root.DiscountPrice,
        TotalDiscount = discount, TotalFirstTax = first, TotalService = service, TotalTax = tax, Total = first + service + tax, IsNET = root.IsNET,
        ReferentId = root.Id, ReferentType = ReferentEdit, DateSystem = date, ShiftId = null, PaymentRef = null, PostMode = 0, HasRealCash = true, TaxFormulaVersion = root.TaxFormulaVersion,
        Note = reason, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
    };
}
