using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.HotelScope;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Nguồn của module khác cho GetOverview (giả lập STRICT: gọi nguồn chưa khai ⇒ ném ⇒ cả lệnh lỗi). <see cref="WithData"/> khai số mẫu: mỗi số KHÁC nhau để bắt nhầm ô;
/// chip «Tất cả» mang số khác chip cần lấy.
/// </summary>
public sealed class OperationsReportOverviewSources
{
    public Mock<IRoomPlanService> RoomPlan { get; } = new(MockBehavior.Strict);

    public Mock<INightAuditService> NightAudit { get; } = new(MockBehavior.Strict);

    public Mock<IShiftService> Shift { get; } = new(MockBehavior.Strict);

    public Mock<IReservationService> Reservation { get; } = new(MockBehavior.Strict);

    public Mock<IComplaintService> Complaint { get; } = new(MockBehavior.Strict);

    public ListLogger<OperationsReportOverviewService> Log { get; } = new();

    /// <summary>Số lần gọi vào mọi nguồn.</summary>
    public int Calls => RoomPlan.Invocations.Count + NightAudit.Invocations.Count + Shift.Invocations.Count + Reservation.Invocations.Count + Complaint.Invocations.Count;

    public OperationsReportOverviewSources WithData()
    {
        RoomPlan.Setup(x => x.GetSummary(It.Is<RoomPlanFilterQuery>(q => q.RoomTypeIds.Count == 0 && q.ZoneIds.Count == 0 && q.FloorIds.Count == 0 && q.BookingReference == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<RoomPlanSummaryDTO>.StatusOk(new RoomPlanSummaryDTO
            {
                Counts = new RoomPlanCountsDTO { Total = 40, Occupied = 18, DueOut = 6, Reserved = 5, Vacant = 11, OutOfOrder = 2, Dirty = 7, Cleaning = 3, UrgentClean = 4 },
            }));
        NightAudit.Setup(x => x.GetCurrentDate(It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<NightAuditCurrentDateDTO>.StatusOk(new NightAuditCurrentDateDTO { LagDays = 2 }));
        Shift.Setup(x => x.Count(It.Is<ShiftSearchPagedCommand>(c => c.Id == null && c.OpenedAtFrom == null && c.OpenedAtTo == null && c.UserId == null && c.Status == null && c.Unclosed == null && c.ClosedAt == null
                && c.ClosedAtFrom == null && c.ClosedAtTo == null && c.CloseKind == null && c.OpeningCash == null && c.RecountCount == null && c.Filter == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<List<StatusCountDTO<EShiftStatus>>>.StatusOk(
                [new() { Status = null, Count = 99 }, new() { Status = EShiftStatus.Open, Count = 3 }, new() { Status = EShiftStatus.PendingClose, Count = 8 }]));
        Shift.Setup(x => x.CountCloseRequestsAsync(It.IsAny<ShiftCloseRequestSearchPagedCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<List<StatusCountDTO<EShiftCloseRequestStatus>>>.StatusOk(
                [new() { Status = null, Count = 98 }, new() { Status = EShiftCloseRequestStatus.Pending, Count = 1 }, new() { Status = EShiftCloseRequestStatus.Approved, Count = 9 }]));
        Reservation.Setup(x => x.GetOverdueHoldCount(It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ReservationHoldAlertDTO>.StatusOk(new ReservationHoldAlertDTO { Count = 12 }));
        Complaint.Setup(x => x.Summary(It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ComplaintSummaryDTO>.StatusOk(new ComplaintSummaryDTO { OpenCount = 15, HighCount = 14, MineCount = 13 }));
        return this;
    }
}
