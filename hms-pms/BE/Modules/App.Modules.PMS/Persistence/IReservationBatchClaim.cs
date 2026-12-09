namespace App.Modules.PMS.Persistence;

/// <summary>
/// «Nhận» lô MOD-06 trong giao dịch đang mở (A-137 mục 3, khuôn <c>ICustomerRowLock.TryClaimBatchAsync</c> của #20 — A-129 mục 6): khoá độc quyền hàng <c>BatchOperation</c>
/// KHÔNG chờ; lần chạy khác đang giữ ⇒ <c>false</c> (lần này dừng lô đó, không ghi thêm). Cài ở <c>ReservationRepository</c> (cùng DbContext / giao dịch của dịch vụ).
/// </summary>
public interface IReservationBatchClaim
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền hàng lô, thời hạn 0. Tham số: <paramref name="batchId"/> — lô (đã nạp có phạm vi); <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> khi giữ được; <c>false</c> khi bận hoặc không thấy (khách sạn khác). Tác dụng phụ: khoá giữ tới hết giao dịch.
    /// </summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giữ được lô hay không.</returns>
    Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default);
}
