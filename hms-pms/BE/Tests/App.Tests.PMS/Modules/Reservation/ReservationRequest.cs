using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Bộ phụ thuộc của MỘT request (một DbContext, một ngữ cảnh khách sạn) cho test hành vi đơn đặt phòng.</summary>
public sealed record ReservationRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ReservationService Service,
    FakeReservationRowLock Locks,
    FakeBookingReferenceSequence Sequence,
    FakeDayPriceLookup DayPrices,
    FakeHourPriceLookup HourPrices,
    FakeCustomerDirectory Customers,
    FakeCustomerCommands CustomerCommands,
    RecordingReservationPublisher Events,
    List<string> Journal,
    ListLogger<ReservationService> ServiceLog,
    Moq.Mock<PTCore.Application.IExportService> Export,
    RecordingFolioCheckoutGate Gate,
    FakeCurrentUserService User,
    IFolioBalanceView BalanceView)
{
    /// <summary>VW-02 của CHÍNH request (cùng đồng hồ tiêm vào — decisions #107) — đọc Tồn theo đêm như RoomPlan / dashboard / báo cáo.</summary>
    public IReservationAvailability Availability { get; init; } = null!;

    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}
