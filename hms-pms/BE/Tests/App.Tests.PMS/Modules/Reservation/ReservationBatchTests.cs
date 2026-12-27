using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// HÀNH VI khung lô F-06-11 (A-137): mỗi dòng GỌI lệnh đơn lẻ (CommandRequest con «B{lô}-{dòng}» + khoá hàng của TX gốc), partial (dòng Chặn vào lô Lỗi, dòng khác vẫn chạy),
/// Thử lại chỉ dòng Lỗi + RequestId mới, phí huỷ KHÔNG ghi lại (OQ-M06-072), Dừng do ERR-DAY + Tiếp tục, TryClaim hai phiên, đóng lô + EV-26 MỘT lần, trần CF-10, IDOR khách sạn 2,
/// lô Housekeeping / Customer không bị đụng.
/// </summary>
public sealed class ReservationBatchTests : IDisposable
{
    private const int Guest = 500;
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    private (int Reservation, int R1, int R2) TwoRooms(int? room1 = null, int? room2 = null)
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00001", roomId: room1);
        var r2 = Rig.SeedRoom(reservation, roomId: room2);
        return (reservation, r1, r2);
    }

    private static ReservationBatchRunCommand Command(int reservation, EReservationBatchOperation type, string requestId, params int[] rooms)
        => new() { ReservationId = reservation, OperationType = type, ReservationRoomIds = [.. rooms], AcknowledgedWarnings = true, RequestId = requestId };

    private long Items(int batchId, EBatchItemResult result) => _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {batchId} AND Result = {(int)result}");

    [Fact]
    public async Task CheckIn_MoiDongGoiLenhDonLe_DongChanVaoLoLoi_DongKhacVanChay_Ev26SauCung()
    {
        var (reservation, r1, r2) = TwoRooms(Rig.Room101, Rig.Room102);
        var (r, batch, _, log) = _rig.Request();
        r.Customers.Add(1, Guest, "Trần Thị B");
        Rig.SeedGuest(r1, Guest);   // r2 chưa có khách ⇒ Chặn ở xem trước

        var command = Command(reservation, EReservationBatchOperation.CheckIn, "lo-ci-1", r2, r1);
        var preview = await batch.Preview(command, ReservationBatchPermissions.All);
        preview.Status.Should().BeTrue(preview.Message);
        preview.Data!.Rows.Select(x => x.ReservationRoomId).Should().Equal([r1, r2], "chạy theo mã phòng của đơn tăng dần");
        preview.Data.Rows[1].Level.Should().Be(EReservationBatchRowLevel.Block);
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0, "xem trước KHÔNG tạo lô (A-137 mục 3)");

        var result = await batch.Run(command, ReservationBatchPermissions.All);

        result.Status.Should().BeTrue(result.Message + r.Errors + string.Join("|", log.Entries.Select(x => x.Message)));
        var id = result.Data!.BatchIds.Single();
        result.Data.Status.Should().Be(EBatchStatus.CompletedWithErrors);
        (result.Data.Processed, result.Data.Errors).Should().Be((1, 1));
        _rig.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'B{id}-1'").Should().Be(1, "dòng 1 gọi ĐÚNG lệnh Check-in đơn lẻ (CommandRequest con theo (BatchId, ItemNo))");
        r.Journal.Should().Contain($"reservationRoom:{r1}", "khoá hàng của TX-03 đơn lẻ");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r1} AND Status = 3").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r2} AND Status = 1").Should().Be(1, "dòng Chặn không đổi gì");
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 2 AND Result = 3 AND TargetId = {r2} AND ResultCode IS NOT NULL").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperation\" WHERE BatchId = {id} AND ReservationId = {reservation} AND ParamsJson IS NOT NULL AND date(ExpectedDate) = '2026-11-21' AND OperationType = 'M06-BATCH_CHECKIN' AND CreatedUser = {ReservationRig.ActorId}").Should().Be(1);
        r.Events.Published.Count(x => x.Event is ReservationRoomCheckedInEvent).Should().Be(1);
        var finished = r.Events.Published.Last().Event.Should().BeOfType<ReservationBatchFinishedEvent>().Subject;
        (finished.BatchId, finished.Processed, finished.Error, finished.ReservationId).Should().Be((id, 1, 1, reservation));
    }

    [Fact]
    public async Task ThuLai_ChiChayDongLoi_RequestIdMoi_GuiLaiKhongChayLai_LoHoanTatKhongThuLaiDuoc()
    {
        var (reservation, r1, r2) = TwoRooms(Rig.Room101, Rig.Room102);
        var (r, batch, _, _) = _rig.Request();
        r.Customers.Add(1, Guest, "Trần Thị B");
        Rig.SeedGuest(r1, Guest);
        var first = await batch.Run(Command(reservation, EReservationBatchOperation.CheckIn, "lo-ci-2", r1, r2), ReservationBatchPermissions.All);
        var id = first.Data!.BatchIds.Single();
        Rig.SeedGuest(r2, Guest);   // sửa nguyên nhân

        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-1", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);

        retry.Status.Should().BeTrue(retry.Message + r.Errors);
        retry.Data!.Status.Should().Be(EBatchStatus.Completed);
        retry.Data.BatchIds.Should().Equal([id], "Thử lại cập nhật CHÍNH lô, không tạo lô mới");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(1);
        Items(id, EBatchItemResult.Processed).Should().Be(2);
        r.Events.Published.Count(x => x.Event is ReservationRoomCheckedInEvent).Should().Be(2, "dòng Đã xử lý trước KHÔNG chạy lại");
        r.Events.Published.Count(x => x.Event is ReservationBatchFinishedEvent).Should().Be(2, "mỗi lần lô kết thúc phát MỘT EV-26 mới (R-06-11-34)");

        var again = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-1", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);
        again.Data!.IsDuplicate.Should().BeTrue("gửi lại cùng RequestId của Thử lại ⇒ trả bảng, không chạy lại");
        r.Events.Published.Count(x => x.Event is ReservationBatchFinishedEvent).Should().Be(2);
        (await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-2" }, ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("ERR-STATE");
    }

    [Fact]
    public async Task HuyCoPhi_DongLoiRoiThuLai_KhongGhiLaiPhi_RequestIdPhiXacDinh()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1, r2) = TwoRooms();
        Rig.SeedTransaction(reservation, r1, r1, -100_000m, nature: 1, paymentKind: 1);   // cọc đúng bằng phí: cổng huỷ chỉ qua khi số dư sau phí bằng 0 (R-06-11-17)
        var (r, batch, claim, log) = _rig.Request();
        r.Locks.TimeoutOnSystemDate = true;   // TX-06 chờ khoá quá hạn ⇒ ERR-BUSY (phí đã ghi ở TX-05 riêng của Folio TRƯỚC đó)
        var command = Command(reservation, EReservationBatchOperation.Cancel, "lo-huy-1", r1, r2);
        command.Reason = "Khách báo huỷ cả đoàn";
        command.Fees = [new ReservationBatchFeeLine { ReservationRoomId = r1, Amount = 100_000 }];

        var first = await batch.Run(command, ReservationBatchPermissions.All);

        first.Status.Should().BeTrue(first.Message + r.Errors + string.Join("|", log.Entries.Select(x => x.Message)));
        var id = first.Data!.BatchIds.Single();
        first.Data.Items.Select(x => x.ResultCode).Should().AllBe("ERR-BUSY", "ERR-BUSY là Lỗi Thử lại được, KHÔNG dừng lô (R-06-11-30)");
        Fees(reservation).Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 1 AND CAST(FeeAmount AS REAL) = 100000").Should().Be(1, "phí đã ghi lưu ở dòng (R-06-11-17)");

        r.Locks.TimeoutOnSystemDate = false;
        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-huy-1", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);

        retry.Status.Should().BeTrue(retry.Message + r.Errors);
        Fees(reservation).Should().Be(1, "Thử lại KHÔNG ghi lại phí (OQ-M06-072)");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r2} AND Status = 2").Should().Be(1, "dòng không phí huỷ được ở lần Thử lại");
        r.Events.Published.Where(x => x.Event is ReservationRoomCancelledEvent).Select(x => ((ReservationRoomCancelledEvent)x.Event).ReservationRoomId).Should().Contain(r2);
    }

    [Fact]
    public async Task PhiDaGhiNhungChuaLuuVaoDong_GuiLaiCungLo_FolioPhatLai_KhongGhiPhiLanHai()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00009");
        Rig.SeedTransaction(reservation, r1, r1, -50_000m, nature: 1, paymentKind: 1);   // cọc đúng bằng phí
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 1) claim.BusyBatches.Add(batchId); };   // lần chạy khác giữ lô ngay sau khi phí đã ghi
        var command = Command(reservation, EReservationBatchOperation.Cancel, "lo-huy-2", r1);
        command.Fees = [new ReservationBatchFeeLine { ReservationRoomId = r1, Amount = 50_000 }];

        var first = await batch.Run(command, ReservationBatchPermissions.All);
        first.Data!.RunningElsewhere.Should().BeTrue();
        Fees(reservation).Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE FeeAmount IS NOT NULL").Should().Be(0);

        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        var again = await batch.Run(command, ReservationBatchPermissions.All);

        again.Data!.IsDuplicate.Should().BeTrue("cùng RequestId của lô ⇒ chỉ chạy dòng chưa có kết quả");
        Fees(reservation).Should().Be(1, "RequestId của lệnh phí xác định theo (BatchId, phòng của đơn, FEE) ⇒ Folio phát lại, không ghi lần hai");
    }

    [Fact]
    public async Task DoiNgayGiuaChung_DungDoErrDay_TiepTucSauXacNhanNgayMoi_ChiChayDongChuaCoKetQua()
    {
        var (reservation, r1, r2) = TwoRooms();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 2) claim.BusyBatches.Add(batchId); };   // tạm dừng sau dòng 1 (ngoài giao dịch)
        var command = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-xep-1", AcknowledgedWarnings = true,
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }, new() { ReservationRoomId = r2, RoomId = Rig.Room102 }],
        };
        var first = await batch.Run(command, ReservationBatchPermissions.All);
        first.Data!.RunningElsewhere.Should().BeTrue();
        var id = first.Data.BatchIds.Single();
        Items(id, EBatchItemResult.Processed).Should().Be(1);

        Rig.Base.Execute("UPDATE \"TimeSystem\" SET Date = '2026-11-22 00:00:00' WHERE HotelId = 1");   // Đóng ngày xen giữa
        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        var stopped = await batch.Run(command, ReservationBatchPermissions.All);

        stopped.Data!.Status.Should().Be(EBatchStatus.StoppedByDayError);
        stopped.Data.CurrentSystemDate.Should().Be(new DateTime(2026, 11, 22));
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND ItemNo = 2 AND Result = 0 AND ResultCode = 'ERR-DAY'").Should().Be(1, "dòng chưa chạy «Chưa xử lý (ERR-DAY)»");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r2} AND RoomId IS NULL").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultCode = 'ERR-DAY'").Should().Be(0, "ERR-DAY không lưu theo RequestId");

        (await batch.Resume(new ReservationBatchResumeCommand { BatchId = id, ConfirmedDate = "2026-11-21", RequestId = "rs-0" }, ReservationBatchPermissions.All))
            .Data!.ResultCode.Should().Be("ERR-DAY", "phải xác nhận đúng ngày hệ thống mới");
        var resumed = await batch.Resume(new ReservationBatchResumeCommand { BatchId = id, ConfirmedDate = "2026-11-22", RequestId = "rs-1" }, ReservationBatchPermissions.All);

        resumed.Status.Should().BeTrue(resumed.Message + r.Errors);
        resumed.Data!.Status.Should().Be(EBatchStatus.Completed);
        Items(id, EBatchItemResult.Processed).Should().Be(2);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperation\" WHERE BatchId = {id} AND date(ExpectedDate) = '2026-11-22'").Should().Be(1, "Tiếp tục đổi ExpectedDate sang ngày mới");
        r.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(2, "dòng 1 KHÔNG chạy lại");
        r.Events.Published.Count(x => x.Event is ReservationBatchFinishedEvent).Should().Be(2);
    }

    [Fact]
    public async Task TryClaim_PhienKhacDangGiu_KhongGhiGi_DongLoMotLan()
    {
        var (reservation, r1, r2) = TwoRooms();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, _) => claim.BusyBatches.Add(batchId);
        var command = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-xep-2",
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }, new() { ReservationRoomId = r2, RoomId = Rig.Room102 }],
        };

        var blocked = await batch.Run(command, ReservationBatchPermissions.All);
        blocked.Data!.RunningElsewhere.Should().BeTrue();
        blocked.Data.Status.Should().Be(EBatchStatus.Running);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId IS NOT NULL").Should().Be(0, "phiên giữ lô là phiên khác ⇒ phiên này không ghi gì");

        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        (await batch.Run(command, ReservationBatchPermissions.All)).Data!.Status.Should().Be(EBatchStatus.Completed);
        var (other, otherBatch, _, _) = _rig.Request();
        (await otherBatch.Run(command, ReservationBatchPermissions.All)).Data!.IsDuplicate.Should().BeTrue();
        r.Events.Published.Count(x => x.Event is ReservationBatchFinishedEvent).Should().Be(1, "đóng lô + EV-26 MỘT lần");
        other.Events.Published.Should().BeEmpty("phiên thứ hai gửi lại không đóng lô lần hai");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%(lô) kết thúc%'").Should().Be(1, "MỘT dòng nhật ký kết thúc lô");
    }

    [Fact]
    public async Task XemTruoc_TranCf10_LyDoBatBuoc_QuyenDongDonLe_KhongTaoLo()
    {
        var (reservation, r1, r2) = TwoRooms();
        Rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 1 WHERE Id = 1");
        var (_, batch, _, _) = _rig.Request();

        var limit = await batch.Run(Command(reservation, EReservationBatchOperation.NoShow, "lo-l", r1, r2), ReservationBatchPermissions.All);
        limit.Status.Should().BeFalse();
        limit.Message.Should().Contain("Vượt giới hạn");
        Rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 100 WHERE Id = 1");

        var reason = await batch.Run(Command(reservation, EReservationBatchOperation.Cancel, "lo-r", r1, r2), ReservationBatchPermissions.All);
        reason.Message.Should().Be(ReservationBatchRules.MsgReasonRequired, "lô Huỷ từ 2 phòng bắt buộc lý do (R-06-11-13), kể cả gọi thẳng API");

        var noRight = new ReservationBatchPermissions(new HashSet<string> { "CheckIn" });
        var forbidden = await batch.Run(Command(reservation, EReservationBatchOperation.NoShow, "lo-q", r1), noRight);
        forbidden.Status.Should().BeFalse("mỗi dòng phải được phép theo quyền của lệnh đơn lẻ gốc (R-06-11-6)");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
    }

    [Fact]
    public async Task HuyCoPhi_ThieuQuyenChargeCancelFee_TuChoiXemTruocVaChay_KhongGhiPhi_KhongTaoLo()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00021");
        var (_, batch, _, _) = _rig.Request();
        var noFeeRight = new ReservationBatchPermissions(new HashSet<string> { "Cancel" });
        var command = Command(reservation, EReservationBatchOperation.Cancel, "lo-phi-q", r1);
        command.Fees = [new ReservationBatchFeeLine { ReservationRoomId = r1, Amount = 70_000 }];

        (await batch.Preview(command, noFeeRight)).Message.Should().Be(ReservationBatchRules.MsgFeeForbidden, "phí > 0 cần quyền ChargeCancelFee (OQ-M06-028, R-06-08-31)");
        (await batch.Run(command, noFeeRight)).Status.Should().BeFalse();
        Fees(reservation).Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);

        command.Fees = [new ReservationBatchFeeLine { ReservationRoomId = r1, Amount = 0 }];
        (await batch.Run(command, noFeeRight)).Status.Should().BeTrue("phí 0 = không ghi phí ⇒ không cần quyền ghi phí");
    }

    [Fact]
    public async Task LoKetDangChay_TiepTucKhiNhanDuocLo_ChayNotDongConLai()
    {
        var (reservation, r1, r2) = TwoRooms();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 2) claim.BusyBatches.Add(batchId); };   // phiên chạy bị bỏ dở sau dòng 1
        var first = await batch.Run(new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-ket",
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }, new() { ReservationRoomId = r2, RoomId = Rig.Room102 }],
        }, ReservationBatchPermissions.All);
        var id = first.Data!.BatchIds.Single();
        first.Data.Status.Should().Be(EBatchStatus.Running);
        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        (await batch.GetBatch(id)).Data!.CurrentSystemDate.Should().Be(ReservationRig.Today, "lô Đang chạy hiện ngày hệ thống để xác nhận Tiếp tục");

        var resumed = await batch.Resume(new ReservationBatchResumeCommand { BatchId = id, ConfirmedDate = "2026-11-21", RequestId = "rs-ket" }, ReservationBatchPermissions.All);

        resumed.Status.Should().BeTrue(resumed.Message + r.Errors);
        resumed.Data!.Status.Should().Be(EBatchStatus.Completed, "lô kẹt Đang chạy được Tiếp tục khi «nhận» được lô (review major 4)");
        Items(id, EBatchItemResult.Processed).Should().Be(2);
        r.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(2, "dòng 1 không chạy lại");
    }

    [Fact]
    public async Task DoiNgayTra_RutNganPhongDangO_CanLyDoChung_VaQuyenShortenStay()
    {
        var (reservation, booked) = Rig.SeedBooking("BK-2026-00005");
        var staying = Rig.SeedRoom(reservation, status: 3, roomId: Rig.Room101, days: 3);
        var (_, batch, _, _) = _rig.Request();
        var command = Command(reservation, EReservationBatchOperation.ChangeCheckOutDate, "lo-ngay", booked, staying);
        command.NewCheckOutDate = ReservationRig.Today.AddDays(2);

        var preview = await batch.Preview(command, ReservationBatchPermissions.All);
        preview.Data!.ReasonRequired.Should().BeTrue("rút ngày trả phòng của đơn Checkin gộp MỘT lý do chung (R-06-11-11)");
        (await batch.Run(command, ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be(ReservationBatchRules.CodeReasonRequired);
        var noShorten = new ReservationBatchPermissions(new HashSet<string> { "EditRoom" });
        (await batch.Preview(command, noShorten)).Data!.Rows.Single(x => x.ReservationRoomId == staying).Code.Should().Be(ReservationBatchRules.CodeShortenForbidden);
        command.NewCheckOutDate = ReservationRig.Today;
        (await batch.Preview(command, ReservationBatchPermissions.All)).Data!.Rows.Select(x => x.Code).Should().AllBe(ReservationBatchRules.CodeBadCheckOut, "ngày trả mới không sau ngày nhận / < ngày hệ thống + 1 (R-06-11-21)");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
    }

    [Fact]
    public async Task IdorKhachSan2_KhongThayDonLoCuaKhachSanKhac()
    {
        var (other, otherRoom) = Rig.SeedBooking("BK-2026-00077", hotelId: 2, typeId: Rig.Type2);
        var foreignBatch = Rig.Base.SeedRaw("BatchOperation", ("HotelId", 2), ("OperationType", "M06-BATCH_CHECKIN"), ("Status", 3), ("RequestId", "x2"), ("ReservationId", other), ("CreatedDate", "2026-11-21 00:00:00"));
        Rig.Base.SeedRaw("BatchOperationItem", ("BatchId", foreignBatch), ("ItemNo", 1), ("TargetId", otherRoom), ("Result", 3), ("ResultCode", "ERR-BUSY"));
        var (_, batch, _, _) = _rig.Request();

        (await batch.Preview(Command(other, EReservationBatchOperation.CheckIn, "p", otherRoom), ReservationBatchPermissions.All)).Message.Should().Be(ReservationBatchRules.MsgNotFound);
        (await batch.Run(Command(other, EReservationBatchOperation.CheckIn, "lo-x", otherRoom), ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("NOT_FOUND");
        (await batch.GetBatch(foreignBatch)).Data!.ResultCode.Should().Be("NOT_FOUND");
        (await batch.Retry(new ReservationBatchRetryCommand { BatchId = foreignBatch, RequestId = "rt-x" }, ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("NOT_FOUND");
        (await batch.SuggestRooms(other)).Status.Should().BeFalse();
        (await batch.SearchBatches(new ReservationBatchLogCommand { ReservationId = other, PageIndex = 1, PageSize = 20 })).Status.Should().BeFalse();
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {foreignBatch} AND Result = 3").Should().Be(1, "lô khách sạn khác không bị đụng");
    }

    [Fact]
    public async Task LoHousekeepingVaCustomer_KhongBiDung_NhatKyLoChiLoMod06()
    {
        var (reservation, r1, _) = TwoRooms();
        var housekeeping = Rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", "M05-HOUSEKEEPING_UPDATE"), ("Status", 3), ("RequestId", "hk-1"), ("CreatedDate", "2026-11-21 00:00:00"));
        Rig.Base.SeedRaw("BatchOperationItem", ("BatchId", housekeeping), ("ItemNo", 1), ("TargetId", Rig.Room101), ("Result", 3), ("ResultCode", "ERR-BUSY"));
        var anonymize = Rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", "M03-ANONYMIZE"), ("Status", 3), ("RequestId", "cu-1"), ("ReservationId", reservation), ("CreatedDate", "2026-11-21 00:00:00"));
        var (_, batch, _, _) = _rig.Request();
        var run = await batch.Run(new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-xep-3",
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }],
        }, ReservationBatchPermissions.All);
        run.Status.Should().BeTrue(run.Message);

        var log = await batch.SearchBatches(new ReservationBatchLogCommand { ReservationId = reservation, PageIndex = 1, PageSize = 20 });
        log.Data!.Select(x => x.BatchId).Should().Equal(run.Data!.BatchIds, "tab nhật ký chỉ lô MOD-06 (lọc tiền tố OperationType)");
        (log.Data!.Single().Total, log.Data!.Single().Processed, log.Data!.Single().Errors).Should().Be((1, 1, 0), "đếm dòng theo lô bằng GROUP BY ở SQL (review minor 10)");
        (await batch.GetBatch(housekeeping)).Data!.ResultCode.Should().Be("NOT_FOUND");
        (await batch.Retry(new ReservationBatchRetryCommand { BatchId = anonymize, RequestId = "rt-cu" }, ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("NOT_FOUND");
        (await batch.Run(Command(reservation, EReservationBatchOperation.CheckIn, "hk-1", r1), ReservationBatchPermissions.All)).Data!.ResultCode.Should().Be("ERR-STATE", "RequestId trùng lô buồng phòng ⇒ không tái dùng");
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {housekeeping} AND Result = 3 AND ResultCode = 'ERR-BUSY'").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperation\" WHERE BatchId IN ({housekeeping}, {anonymize}) AND Status = 3 AND ParamsJson IS NULL").Should().Be(2);
    }

    private long Fees(int reservation) => _rig.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE ReservationId = {reservation} AND BindingCode = 'CANCEL_FEE'");

    public void Dispose() => _rig.Dispose();
}
