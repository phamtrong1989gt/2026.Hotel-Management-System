namespace App.Modules.PMS.Application;

/// <summary>
/// (THÊM 2026-12-04 — decisions #94.6, dev: «giao dịch tính trong bảng Transaction») Khối tiền của MỘT đơn trên danh sách đơn MOD-06, đọc qua VW-06 <see cref="IFolioBalanceView.GetListMoneyAsync"/>:
/// tổng <c>Total</c> CÓ DẤU như trong sổ của các giao dịch chưa huỷ (không ở trang 100). <see cref="Charges"/> + <see cref="Paid"/> = số dư Folio toàn đơn.
/// </summary>
/// <param name="Charges">Tổng tiền dịch vụ = mọi giao dịch PHÍ (<c>Nature</c> 0): tiền phòng đã ghi, dịch vụ / sản phẩm, phí huỷ, phụ thu, giảm giá / điều chỉnh (âm).</param>
/// <param name="RoomPosted">Phần tiền phòng đã ghi trong <paramref name="Charges"/> (BindingCode ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT).</param>
/// <param name="Paid">Tổng tiền đã thu = mọi giao dịch THANH TOÁN (<c>Nature</c> 1: thanh toán, đặt cọc, hoàn tiền, công nợ đối tác), giữ dấu sổ (thu âm, hoàn dương).</param>
/// <param name="Deposit">Phần đặt cọc trong <paramref name="Paid"/> (PaymentKind 1, giữ dấu).</param>
/// <param name="Receivable">Phần công nợ đối tác trong <paramref name="Paid"/> (PaymentKind 3, giữ dấu).</param>
public sealed record FolioListMoney(decimal Charges, decimal RoomPosted, decimal Paid, decimal Deposit, decimal Receivable)
{
    /// <summary>Phí trừ tiền đã thu, làm tròn 2 số lẻ: dương = còn thiếu, âm = thu thừa. MỘT định nghĩa «phòng lệch tiền» (Reservation decisions #148) cho cổng trả phòng, ô «Trả cho phòng» và «Việc hôm nay».</summary>
    public decimal Due => Math.Round(Charges + Paid, 2, MidpointRounding.AwayFromZero);
}
