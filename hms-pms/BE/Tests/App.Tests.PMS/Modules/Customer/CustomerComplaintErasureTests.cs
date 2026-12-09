using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Phần MOD-13 của đợt 2 (A-121 mục 2 — K56 / OQ-M13-009): kiểm GATE-11 của khiếu nại (chỉ CẢNH BÁO khiếu nại chưa đóng, chỉ khách sạn của lời gọi) và bộ nhận EV-24
/// (che <c>Description</c> mọi khiếu nại, thêm <c>ResolvedNote</c> khi đã đóng, chạy lặp không đổi gì, nhật ký «đã đổi» không chép nội dung).
/// </summary>
public sealed class CustomerComplaintErasureTests
{
    private const string Secret = "Khách kể bệnh tim, số 0912000000";

    private static int Reservation(CustomerServiceRig rig, int hotelId, string reference, int? ordererId)
    {
        rig.Rows($"INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, OrdererFullName, OrdererCustomerId, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) " +
                 $"VALUES ({hotelId}, '{reference}', 1, 1, 10, 'Khach', {(ordererId is { } o ? o.ToString(System.Globalization.CultureInfo.InvariantCulture) : "NULL")}, 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");
        return int.Parse(rig.Rows("SELECT MAX(Id) FROM \"Reservation\"").Single(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static int Complaint(CustomerServiceRig rig, int hotelId, int reservationId, EComplaintStatus status)
    {
        var resolved = status == EComplaintStatus.Resolved;
        rig.Rows($"INSERT INTO \"Complaint\" (HotelId, ReservationId, ComplaintCategoryId, Severity, Description, Status, AssignedUserId, ResolvedNote, ResolvedDate, CreatedDate, CreatedUser) " +
                 $"VALUES ({hotelId}, {reservationId}, 1, 1, '{Secret}', {(int)status}, {(status == EComplaintStatus.InProgress ? "7" : "NULL")}, {(resolved ? $"'{Secret}'" : "NULL")}, {(resolved ? "'2026-01-02 00:00:00'" : "NULL")}, '2026-01-01 00:00:00', 0)");
        return int.Parse(rig.Rows("SELECT MAX(Id) FROM \"Complaint\"").Single(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static (ComplaintCustomerGateCheck Check, ComplaintCustomerAnonymizedHandler Handler) Build(CustomerRequest request)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var db = request.Db;
        var hotel = request.Hotel;
        var complaints = new ComplaintRepository(db, cache, hotel);
        var reservations = new ReservationRepository(db, cache, hotel);
        var roomCustomers = new ReservationRoomCustomerRepository(db, cache, hotel);
        var rooms = new ReservationRoomRepository(db, cache, hotel);
        return (new ComplaintCustomerGateCheck(complaints, reservations, roomCustomers, rooms),
                new ComplaintCustomerAnonymizedHandler(complaints, reservations, roomCustomers, rooms, request.Log, NullLogger<ComplaintCustomerAnonymizedHandler>.Instance));
    }

    [Fact]
    public async Task GateCheck_CanhBaoKhieuNaiChuaDong_KhongChan_ChiKhachSanCuaLoiGoi()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách KN", "KN000001"));
        var reservation = Reservation(rig, 1, "BK-001", customer);
        var open = Complaint(rig, 1, reservation, EComplaintStatus.Open);
        Complaint(rig, 1, reservation, EComplaintStatus.Resolved);
        var (check, _) = Build(rig.Request(CustomerServiceRig.Dept1));

        var result = await check.CheckAsync(new CustomerGateRequest { Operation = ECustomerGateOperation.Anonymize, HotelId = 1, CustomerIds = [customer] }, CancellationToken.None);

        result.Issues.Should().ContainSingle();
        var issue = result.Issues[0];
        issue.Level.Should().Be(ECustomerGateLevel.Warn, "MOD-13 KHÔNG trả vướng chặn (R-13-01-30)");
        issue.Code.Should().Be(ComplaintCustomerGateCheck.CodeOpenComplaint);
        issue.Message.Should().Contain($"mã {open}").And.Contain("BK-001").And.NotContain(Secret);
    }

    [Fact]
    public async Task Ev24_CheMoTa_MoiKhieuNai_DaDongCheThemCachXuLy_ChayLapKhongDoi()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách KN", "KN000002"));
        var reservation = Reservation(rig, 1, "BK-002", customer);
        var open = Complaint(rig, 1, reservation, EComplaintStatus.Open);
        var closed = Complaint(rig, 1, reservation, EComplaintStatus.Resolved);
        var otherReservation = Reservation(rig, 1, "BK-003", null);
        var untouched = Complaint(rig, 1, otherReservation, EComplaintStatus.Open);
        var (_, handler) = Build(rig.Request(CustomerServiceRig.Dept1));

        await handler.HandleAsync(new CustomerAnonymizedEvent(customer, 1, new DateTime(2026, 12, 1, 9, 0, 0), CustomerServiceRig.ActorId, null));

        rig.Rows($"SELECT Id, Description, IFNULL(ResolvedNote, '-') FROM \"Complaint\" ORDER BY Id").Should().Equal(
            $"{open}|{ComplaintRules.Anonymized}|-", $"{closed}|{ComplaintRules.Anonymized}|{ComplaintRules.Anonymized}", $"{untouched}|{Secret}|-");
        rig.Rows($"SELECT IFNULL(UpdatedDate, '-') FROM \"Complaint\" WHERE Id = {closed}").Should().Equal(["-"], "khiếu nại đã đóng giữ UpdatedDate (R-13-01-34)");
        var log = string.Join("\n", rig.ActivityLog().Where(x => x.StartsWith(ComplaintCustomerAnonymizedHandler.LogObject, StringComparison.Ordinal)));
        log.Should().Contain("Description: đã đổi").And.Contain("ResolvedNote: đã đổi").And.NotContain(Secret);

        var logCount = rig.ActivityLog().Count;
        var (_, again) = Build(rig.Request(CustomerServiceRig.Dept1));
        await again.HandleAsync(new CustomerAnonymizedEvent(customer, 1, new DateTime(2026, 12, 2), CustomerServiceRig.ActorId, null));
        rig.ActivityLog().Should().HaveCount(logCount, "đã che ⇒ không đổi gì (R-13-01-35)");
    }

    [Fact]
    public async Task Anonymize_QuaCong_CanhBaoKhieuNai_VaBenNhanK56_CheTrongCungGiaoDich()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách KN", "KN000003"));
        Complaint(rig, 1, Reservation(rig, 1, "BK-004", customer), EComplaintStatus.Open);
        var gated = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, request => [Build(request).Check]);
        var (_, handler) = Build(gated.Request);   // CÙNG DbContext ⇒ chạy trong giao dịch ẩn danh hoá
        gated.Events.OnPublish = e => e is CustomerAnonymizedEvent a ? handler.HandleAsync(a) : Task.CompletedTask;

        var checkResult = await gated.Erasure.CheckAnonymize(new AnonymizeCustomerCommand { CustomerId = customer });
        checkResult.Data!.Issues.Should().ContainSingle(x => x.Code == ComplaintCustomerGateCheck.CodeOpenComplaint);
        checkResult.Data.HasBlocking.Should().BeFalse();

        var result = await gated.Erasure.Anonymize(new AnonymizeCustomerCommand { CustomerId = customer, Reason = "Yêu cầu của khách", RequestId = "kn-1" });

        result.Status.Should().BeTrue(result.Message);
        rig.Rows("SELECT Description FROM \"Complaint\"").Should().Equal(ComplaintRules.Anonymized);
    }
}
