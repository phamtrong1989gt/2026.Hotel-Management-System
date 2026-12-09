using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Vòng sửa A-129 của #20 đợt 2 — test HÀNH VI: khoá hàng khách (ERR-BUSY không lưu, GATE-11 chạy SAU khoá, thứ tự Id tăng dần), lô «nhận» bằng khoá, sao chép lưu kết quả từng dòng
/// (gửi lại sau khi bị ngắt không sao trùng), nguồn sao chép chỉ khách sạn có vai trò (IDOR), bên đăng ký GATE-11 MOD-06 / MOD-07, bên nhận EV-24 / EV-30 phía Reservation / StayDeclaration.
/// </summary>
public sealed class CustomerErasureFixTests
{
    private static AnonymizeCustomerCommand Anonymize(int id, string requestId = "fix-1") => new() { CustomerId = id, Reason = "Khách yêu cầu", RequestId = requestId };

    private static int Last(CustomerServiceRig rig, string table, string key = "Id") => int.Parse(rig.Rows($"SELECT MAX({key}) FROM \"{table}\"").Single(), CultureInfo.InvariantCulture);

    private static int Reservation(CustomerServiceRig rig, int? ordererId, string reference)
    {
        rig.Rows("INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, OrdererFullName, OrdererPhone, OrdererEmail, OrdererCustomerId, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) " +
                 $"VALUES (1, '{reference}', 1, 1, 10, 'Người Đặt Thật', '0901111111', 'dat@example.com', {(ordererId is { } o ? o.ToString(CultureInfo.InvariantCulture) : "NULL")}, 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");
        return Last(rig, "Reservation");
    }

    private static int Room(CustomerServiceRig rig, int reservationId, EReservationRoomStatus status)
    {
        rig.Rows("INSERT INTO \"ReservationRoom\" (ReservationId, HotelId, RoomTypeId, Status, RentalType, CheckInTime, CheckOutTime, Adults, Childrens, Babies, IsBreakfast, IsDefaultPrice, Price, CheckInUndoCount, CreatedDate, CreatedUser) " +
                 $"VALUES ({reservationId}, 1, 1, {(int)status}, 0, '2026-01-01 00:00:00', '2026-01-02 00:00:00', 2, 0, 0, 0, 1, 0, 0, '2026-01-01 00:00:00', 0)");
        return Last(rig, "ReservationRoom");
    }

    private static void Guest(CustomerServiceRig rig, int roomId, int customerId)
        => rig.Rows($"INSERT INTO \"ReservationRoomCustomer\" (ReservationRoomId, HotelId, CustomerId, CheckInTime, NoIdDocument, CreatedDate, CreatedUser) VALUES ({roomId}, 1, {customerId}, '2026-01-01 00:00:00', 0, '2026-01-01 00:00:00', 0)");

    private static int Declaration(CustomerServiceRig rig, int reservationId, int roomId, int customerId, EStayDeclarationStatus status)
    {
        rig.Rows("INSERT INTO \"StayDeclaration\" (HotelId, ReservationId, ReservationRoomId, CustomerId, FullName, IdentificationCard, Note, NoIdDocument, Status, ContentVersion, IsObsolete, IsPersonalDataCleared, CreatedDate, CreatedUser) " +
                 $"VALUES (1, {reservationId}, {roomId}, {customerId}, 'Người Khai Báo', '079000111222', 'ghi chú riêng', 0, {(int)status}, 1, 0, 0, '2026-01-01 00:00:00', 0)");
        return Last(rig, "StayDeclaration");
    }

    private static ICustomerGateCheck[] Mod06And07(CustomerRequest request)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var db = request.Db;
        var hotel = request.Hotel;
        return
        [
            new ReservationCustomerGateCheck(new ReservationRoomCustomerRepository(db, cache, hotel), new ReservationRoomRepository(db, cache, hotel), new ReservationRepository(db, cache, hotel)),
            new DeclarationCustomerGateCheck(new StayDeclarationRepository(db, cache, hotel)),
        ];
    }

    private static void WireReceivers(CustomerErasureHarness h)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var db = h.Request.Db;
        var hotel = h.Request.Hotel;
        var reservation = new ReservationCustomerErasureHandler(new ReservationRepository(db, cache, hotel), new ReservationRoomCustomerRepository(db, cache, hotel), new ReservationRoomRepository(db, cache, hotel), h.Request.Log);
        var declaration = new StayDeclarationPersonalDataHandler(new StayDeclarationRepository(db, cache, hotel), new StayDeclarationHistoryRepository(db, cache, hotel));
        h.Events.OnPublish = async e =>
        {
            if (e is CustomerAnonymizedEvent a) { await reservation.HandleAsync(a); await declaration.HandleAsync(a); }
            if (e is CustomerMergedEvent m) { await reservation.HandleAsync(m); await declaration.HandleAsync(m); }
        };
    }

    // ── mục 1: khoá hàng khách ──

    [Fact]
    public async Task Anonymize_KhachDangBiKhoa_ErrBusy_KhongLuuRequestId_KhongDoi()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Bận", "BUSY0001"));
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        h.Locks.BusyCustomers.Add(id);

        var result = await h.Erasure.Anonymize(Anonymize(id));

        result.Status.Should().BeFalse();
        result.Data!.ResultCode.Should().Be(CustomerErasureRules.CodeBusy);
        rig.Rows("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Equal(["0"], "ERR-BUSY KHÔNG lưu theo RequestId — gửi lại được");
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal("0");

        h.Locks.BusyCustomers.Clear();
        (await h.Erasure.Anonymize(Anonymize(id))).Status.Should().BeTrue("gửi lại cùng RequestId sau khi hết bận thì chạy");
    }

    [Fact]
    public async Task Gate11_ChaySauKhiGiuKhoa_GopKhoaTheoIdTangDan()
    {
        using var rig = new CustomerServiceRig();
        var a = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "ORD00001"));
        var b = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B", "ORD00002"));
        CustomerErasureHarness? h = null;
        var lockedWhenSecondGate = -1;
        var check = new FakeGateCheck { Decide = (_, call) => { if (call == 2) lockedWhenSecondGate = h!.Locks.Locked.Count; return []; } };
        h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);

        (await h.Erasure.Merge(new MergeCustomerCommand { KeepCustomerId = b, MergedCustomerId = a, Reason = "trùng", RequestId = "m-order" })).Status.Should().BeTrue();

        h.Locks.Locked.Should().ContainSingle().Which.Should().Equal([a, b], "TX-20 khoá theo Id TĂNG DẦN dù hồ sơ giữ có Id lớn hơn");
        lockedWhenSecondGate.Should().Be(1, "GATE-11 lần hai chạy SAU khi đã giữ khoá (A-129 mục 2)");
    }

    // ── mục 2: lô «nhận» bằng khoá ──

    [Fact]
    public async Task Lo_DangBiLanChayKhacGiu_KhongGhiGi_LanSauChiChayDongChuaXuLy_DongMotLan()
    {
        using var rig = new CustomerServiceRig();
        var ids = new List<int>();
        for (var i = 0; i < 3; i++)
            ids.Add(await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer($"Lô {i}", $"CLAIM{i:000}")));
        var first = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        first.Locks.OnClaim = id => first.Locks.BusyBatches.Add(id);   // lần chạy khác giữ lô ngay từ đầu

        var busy = await first.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = ids, Reason = "x", RequestId = "claim-1" });

        busy.Status.Should().BeTrue();
        busy.Data!.RunningElsewhere.Should().BeTrue();
        rig.Rows($"SELECT COUNT(*) FROM \"Customer\" WHERE IsAnonymized = 1").Should().Equal("0");
        first.Events.Published.Should().BeEmpty();

        // «Lần chạy khác» đã xử lý dòng 1 (khách đầu) — lần sau KHÔNG xử lý lại dòng đó.
        rig.Rows($"UPDATE \"BatchOperationItem\" SET Result = {(int)EBatchItemResult.Processed} WHERE TargetId = {ids[0]}");
        var second = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        var done = await second.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = ids, Reason = "x", RequestId = "claim-1" });

        done.Data!.RunningElsewhere.Should().BeFalse();
        second.Events.Published.OfType<CustomerAnonymizedEvent>().Select(x => x.CustomerId).Should().Equal(ids[1], ids[2]);
        second.Events.Published.OfType<CustomerAnonymizeBatchFinishedEvent>().Should().ContainSingle();

        var third = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        await third.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = ids, Reason = "x", RequestId = "claim-1" });
        await third.Erasure.RetryAnonymizeBatch(new RetryAnonymizeBatchCommand { BatchRequestId = "claim-1", Reason = "x" });
        third.Events.Published.Should().BeEmpty("lô đã đóng ⇒ không EV-26 / nhật ký lô lần hai");
        rig.ActivityLog().Count(x => x.Contains("đã xử lý,", StringComparison.Ordinal)).Should().Be(1, "MỘT dòng nhật ký đóng lô");
    }

    // ── mục 3: sao chép lưu kết quả từng dòng ──

    [Fact]
    public async Task SaoChep_BiNgatTruocKhiLuuKetQuaCuoi_GuiLai_KhongSaoTrung()
    {
        using var rig = new CustomerServiceRig();
        var a = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Một", "CPY00001"));
        var b = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Hai", "CPY00002"));
        var command = new CopyCustomersCommand { SourceHotelId = 2, CustomerIds = [a, b], RequestId = "copy-cut" };
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(command)).Data!.CopiedCount.Should().Be(2);
        rig.Rows("DELETE FROM \"CommandRequest\" WHERE RequestId = 'copy-cut'");   // giả lập: yêu cầu bị huỷ SAU khi ghi các dòng, TRƯỚC khi lưu kết quả cả lệnh

        var again = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.Copy(command);

        again.Status.Should().BeTrue(again.Message);
        again.Data!.Rows.Select(x => x.Result).Should().Equal(ECustomerCopyResult.Copied, ECustomerCopyResult.Copied);
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal(["2"], "gửi lại KHÔNG sao trùng hồ sơ (A-129 mục 6)");
        rig.ActivityLog().Count(x => x.Contains("CopyCustomer", StringComparison.Ordinal)).Should().Be(2, "MỘT dòng nhật ký mỗi khách sao (R-03-08-23)");
    }

    // ── mục 4: nguồn chỉ khách sạn có vai trò ──

    [Fact]
    public async Task SaoChep_NguonNgoaiTapVaiTro_TuChoiCaLenh_CaXemTruoc()
    {
        using var rig = new CustomerServiceRig();
        var a = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Ngoài", "IDOR0001"));
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, _ => [], [CustomerServiceRig.Dept1]);   // KHÔNG có vai trò ở khách sạn 2
        var command = new CopyCustomersCommand { SourceHotelId = 2, CustomerIds = [a], RequestId = "idor" };

        (await h.Copy.PreviewCopy(command)).Field.Should().Be(nameof(CopyCustomersCommand.SourceHotelId));
        (await h.Copy.Copy(command)).Field.Should().Be(nameof(CopyCustomersCommand.SourceHotelId));
        rig.Rows("SELECT COUNT(*) FROM \"Customer\" WHERE HotelId = 1").Should().Equal("0");
        (await h.Copy.CopySourceHotelIdsAsync()).Should().BeEmpty();
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy.CopySourceHotelIdsAsync()).Should().Equal([2], "có vai trò ở khách sạn 2, KHÔNG gồm khách sạn của chính mình");
    }

    // ── mục 5: bên đăng ký GATE-11 MOD-06 / MOD-07 ──

    [Fact]
    public async Task Gate11_KhachDangO_HoacKhaiBaoChuaGui_ChanAnDanh_GopVaLo()
    {
        using var rig = new CustomerServiceRig();
        var staying = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Đang ở", "STAY0001"));
        var pending = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Chờ khai", "DECL0001"));
        var free = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Tự do", "FREE0001"));
        var reservation = Reservation(rig, null, "BK-STAY");
        var inRoom = Room(rig, reservation, EReservationRoomStatus.Checkin);
        Guest(rig, inRoom, staying);
        var booked = Room(rig, reservation, EReservationRoomStatus.Booked);
        Guest(rig, booked, free);   // phòng-đơn Booked: KHÔNG chặn
        Declaration(rig, reservation, booked, pending, EStayDeclarationStatus.Ready);
        Declaration(rig, reservation, inRoom, free, EStayDeclarationStatus.Declared);   // Đã khai báo: KHÔNG chặn

        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, Mod06And07);
        var one = await h.Erasure.Anonymize(Anonymize(staying));
        one.Data!.Issues.Should().ContainSingle(x => x.Code == ReservationCustomerGateCheck.CodeCheckedIn && x.Level == ECustomerGateLevel.Block);
        var two = await h.Erasure.Merge(new MergeCustomerCommand { KeepCustomerId = free, MergedCustomerId = pending, Reason = "trùng", RequestId = "m-gate" });
        two.Data!.Issues.Should().ContainSingle(x => x.Code == DeclarationCustomerGateCheck.CodePending);
        var batch = await h.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = [staying, pending, free], Reason = "x", RequestId = "lo-gate" });
        batch.Data!.Items.Select(x => (x.CustomerId, x.ResultCode)).Should().Equal(
            (staying, ReservationCustomerGateCheck.CodeCheckedIn), (pending, DeclarationCustomerGateCheck.CodePending), (free, (string?)null));
        rig.Rows($"SELECT Id FROM \"Customer\" WHERE IsAnonymized = 1").Should().Equal([free.ToString(CultureInfo.InvariantCulture)]);
    }

    // ── mục 6: bên nhận EV-24 / EV-30 ──

    [Fact]
    public async Task Ev24_CheBanSaoNguoiDat_VaHoSoKhaiBao_KhongConGiaTriCaNhan()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Người Đặt Thật", "EV24C001"));
        var reservation = Reservation(rig, id, "BK-EV24");
        var room = Room(rig, reservation, EReservationRoomStatus.Checkout);
        var open = Declaration(rig, reservation, room, id, EStayDeclarationStatus.Incomplete);
        var declared = Declaration(rig, Reservation(rig, null, "BK-EV24B"), room + 1000, id, EStayDeclarationStatus.Declared);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        WireReceivers(h);

        (await h.Erasure.Anonymize(Anonymize(id))).Status.Should().BeTrue(string.Join(" | ", h.Logs.Entries.Select(x => x.Message + x.Exception?.Message)));

        rig.Rows($"SELECT OrdererFullName, IFNULL(OrdererPhone, '-'), IFNULL(OrdererEmail, '-'), OrdererCustomerId FROM \"Reservation\" WHERE Id = {reservation}")
            .Should().Equal($"{CustomerRules.AnonymizedLabel}|-|-|{id}");
        rig.Rows($"SELECT IFNULL(FullName, '-'), IFNULL(IdentificationCard, '-'), IFNULL(Note, '-'), IsPersonalDataCleared, Status FROM \"StayDeclaration\" WHERE Id = {open}")
            .Should().Equal($"-|-|-|1|{(int)EStayDeclarationStatus.Incomplete}");
        rig.Rows($"SELECT IFNULL(ErasureRequestedAt, '-') = '-', FullName FROM \"StayDeclaration\" WHERE Id = {declared}").Should().Equal(["0|Người Khai Báo"], "Đã khai báo giữ nguyên tới hết CF-25, chỉ đặt ErasureRequestedAt (R-07-06-6)");
        rig.Rows("SELECT Trigger FROM \"StayDeclarationHistory\"").Should().AllBe(StayDeclarationPersonalDataHandler.TriggerAnonymized);
        string.Join("\n", rig.ActivityLog()).Should().NotContain("0901111111").And.NotContain("dat@example.com");
    }

    [Fact]
    public async Task Ev30_ChuyenThamChieuSangHoSoGiu_PhongDaCoHoSoGiu_HetHieuLuc()
    {
        using var rig = new CustomerServiceRig();
        var keep = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Giữ", "EV30K001"));
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Bị gộp", "EV30M001"));
        var reservation = Reservation(rig, merged, "BK-EV30");
        var roomA = Room(rig, reservation, EReservationRoomStatus.Checkout);
        var roomB = Room(rig, reservation, EReservationRoomStatus.Checkout);
        Guest(rig, roomA, merged);
        Guest(rig, roomB, merged);
        Guest(rig, roomB, keep);
        var moved = Declaration(rig, reservation, roomA, merged, EStayDeclarationStatus.Declared);
        var clash = Declaration(rig, reservation, roomB, merged, EStayDeclarationStatus.Incomplete);
        Declaration(rig, reservation, roomB, keep, EStayDeclarationStatus.Incomplete);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        WireReceivers(h);

        (await h.Erasure.Merge(new MergeCustomerCommand { KeepCustomerId = keep, MergedCustomerId = merged, Reason = "trùng", RequestId = "m-ev30" })).Status.Should().BeTrue();

        rig.Rows($"SELECT OrdererCustomerId FROM \"Reservation\" WHERE Id = {reservation}").Should().Equal([keep.ToString(CultureInfo.InvariantCulture)]);
        rig.Rows($"SELECT ReservationRoomId, CustomerId FROM \"ReservationRoomCustomer\" WHERE CustomerId = {keep} ORDER BY ReservationRoomId").Should().Equal($"{roomA}|{keep}", $"{roomB}|{keep}");
        rig.Rows($"SELECT CustomerId, Status, IsObsolete FROM \"StayDeclaration\" WHERE Id = {moved}").Should().Equal($"{keep}|{(int)EStayDeclarationStatus.Declared}|0");
        rig.Rows($"SELECT CustomerId, IsObsolete, IsPersonalDataCleared FROM \"StayDeclaration\" WHERE Id = {clash}").Should().Equal($"{merged}|1|1");
    }

    [Fact]
    public async Task BenNhanReservation_ChayLap_KhongDoiLanHai()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Lặp", "REP00001"));
        Reservation(rig, id, "BK-REP");
        var request = rig.Request(CustomerServiceRig.Dept1);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new ReservationCustomerErasureHandler(new ReservationRepository(request.Db, cache, request.Hotel), new ReservationRoomCustomerRepository(request.Db, cache, request.Hotel), new ReservationRoomRepository(request.Db, cache, request.Hotel), request.Log);
        var ev = new CustomerAnonymizedEvent(id, 1, DateTime.UtcNow, CustomerServiceRig.ActorId, null);

        await handler.HandleAsync(ev);
        var logCount = rig.ActivityLog().Count;
        await handler.HandleAsync(ev);

        rig.ActivityLog().Should().HaveCount(logCount);
    }
}
