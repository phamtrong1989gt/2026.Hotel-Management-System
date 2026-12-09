using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Kiểm GATE-12 (4) GIẢ luôn lỗi — giả lập MOD-09 không trả kết quả (R-06-14-7, R-06-15-9) để chứng minh Reservation đổi thành vướng Chặn <c>GATE_UNAVAILABLE</c> (A-146).</summary>
public sealed class ThrowingReservationInvoiceGate : IReservationInvoiceGate
{
    /// <summary>Số lần được gọi.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<ReservationInvoiceGateIssue?> CheckAsync(int reservationId, string? bookingReference, CancellationToken ct = default)
    {
        Calls++;
        throw new InvalidOperationException("MOD-09 không trả lời (giả)");
    }
}
