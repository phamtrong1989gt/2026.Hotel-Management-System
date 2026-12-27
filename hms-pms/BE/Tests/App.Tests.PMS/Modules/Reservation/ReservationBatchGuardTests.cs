using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// HÀNH VI các chốt chặn của khung lô sau review R3 (A-146): Thử lại lô Dừng do ERR-DAY bị từ chối (dòng ERR-DAY không kẹt — phải Tiếp tục trước), Thử lại khi lô đang chạy trả bảng
/// hiện tại (RunningElsewhere) chứ không ERR-STATE, phí huỷ / phòng gợi ý khai trùng phòng-đơn hoặc phí ngoài tập chọn ⇒ từ chối cả lệnh (Xem trước và Chạy cùng một từ điển),
/// gửi lại cùng RequestId phải có quyền của lệnh đơn lẻ gốc.
/// </summary>
public sealed class ReservationBatchGuardTests : IDisposable
{
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    /// <summary>Đơn: rr1 chưa xếp phòng (xếp 101 chạy được) + rr2 ĐÃ có phòng 102 (xem trước Chặn ⇒ dòng Lỗi ngay khi tạo lô).</summary>
    private (int Reservation, int Free, int Assigned) Seed()
    {
        var (reservation, free) = Rig.SeedBooking("BK-2026-00031");
        var assigned = Rig.SeedRoom(reservation, roomId: Rig.Room102);
        return (reservation, free, assigned);
    }

    private ReservationBatchRunCommand Assign(int reservation, int free, int assigned, string requestId) => new()
    {
        ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = requestId, AcknowledgedWarnings = true,
        Assignments = [new() { ReservationRoomId = free, RoomId = Rig.Room101 }, new() { ReservationRoomId = assigned, RoomId = Rig.Room102 }],
    };

    [Fact]
    public async Task ThuLai_LoDungDoNgay_TuChoi_TiepTucRoiThuLai_DongErrDayKhongKet()
    {
        var (reservation, free, assigned) = Seed();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 1) claim.BusyBatches.Add(batchId); };   // phiên chạy bị bỏ dở trước dòng 1
        var command = Assign(reservation, free, assigned, "lo-g-1");
        var first = await batch.Run(command, ReservationBatchPermissions.All);
        var id = first.Data!.BatchIds.Single();
        Rig.Base.Execute("UPDATE \"TimeSystem\" SET Date = '2026-11-22 00:00:00' WHERE HotelId = 1");   // Đóng ngày xen giữa
        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        var stopped = await batch.Run(command, ReservationBatchPermissions.All);
        stopped.Data!.Status.Should().Be(EBatchStatus.StoppedByDayError);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND Result = 0 AND ResultCode = 'ERR-DAY'").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND Result = 3").Should().Be(1, "dòng Chặn vào lô Lỗi");

        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-g-1", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);

        retry.Status.Should().BeFalse();
        retry.Data!.ResultCode.Should().Be("ERR-STATE");
        retry.Message.Should().Be(ReservationBatchRules.MsgRetryStopped, "lô Dừng do ERR-DAY phải Tiếp tục trước — Thử lại đóng lô sẽ để dòng ERR-DAY kẹt vĩnh viễn (review R3 major 1)");
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperation\" WHERE BatchId = {id} AND Status = 4").Should().Be(1, "Thử lại bị từ chối KHÔNG đổi lô");

        var resumed = await batch.Resume(new ReservationBatchResumeCommand { BatchId = id, ConfirmedDate = "2026-11-22", RequestId = "rs-g-1" }, ReservationBatchPermissions.All);
        resumed.Status.Should().BeTrue(resumed.Message + r.Errors);
        resumed.Data!.Status.Should().Be(EBatchStatus.CompletedWithErrors);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND Result = 0").Should().Be(0, "Tiếp tục chạy hết dòng ERR-DAY");

        var after = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-g-2", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);
        after.Status.Should().BeTrue(after.Message + r.Errors);
        after.Data!.Status.Should().Be(EBatchStatus.CompletedWithErrors, "dòng còn Chặn giữ Lỗi với mã mới (R-06-11-32)");
        r.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(1);
    }

    [Fact]
    public async Task ThuLai_LoDangChay_TraBangHienTai_RunningElsewhere_KhongErrState()
    {
        var (reservation, free, assigned) = Seed();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 1) claim.BusyBatches.Add(batchId); };
        var first = await batch.Run(Assign(reservation, free, assigned, "lo-g-2"), ReservationBatchPermissions.All);
        var id = first.Data!.BatchIds.Single();
        first.Data.Status.Should().Be(EBatchStatus.Running);

        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-g-3", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);

        retry.Status.Should().BeTrue("lô đang chạy (gửi lại Thử lại khi lượt trước chưa xong) ⇒ trả bảng hiện tại (review R3 minor 2)");
        retry.Data!.RunningElsewhere.Should().BeTrue();
        retry.Data.Status.Should().Be(EBatchStatus.Running);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND Result = 3").Should().Be(1, "không đụng dòng Lỗi");
        _rig.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'rt-g-3'").Should().Be(0, "chưa chạy ⇒ không lưu RequestId của Thử lại");
        r.Events.Published.Should().NotContain(x => x.Event is ReservationRoomAssignedEvent);
    }

    [Fact]
    public async Task PhiHuyKhaiTrung_HoacNgoaiTapChon_TuChoiCaLenh_XemTruocVaChay_KhongGhiPhi()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00032");
        var r2 = Rig.SeedRoom(reservation);
        var (_, batch, _, _) = _rig.Request();
        var twice = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.Cancel, ReservationRoomIds = [r1], RequestId = "lo-g-3", AcknowledgedWarnings = true,
            Fees = [new() { ReservationRoomId = r1, Amount = 0 }, new() { ReservationRoomId = r1, Amount = 90_000 }],   // Xem trước cũ lấy dòng ĐẦU (0), Chạy lấy dòng CUỐI (90.000)
        };

        var preview = await batch.Preview(twice, ReservationBatchPermissions.All);
        preview.Status.Should().BeFalse("phí khai hai lần cho cùng phòng của đơn ⇒ từ chối cả lệnh (review R3 major 2)");
        preview.Message.Should().Be(string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgFeeDuplicate, r1));
        (await batch.Run(twice, ReservationBatchPermissions.All)).Status.Should().BeFalse();

        var outside = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.Cancel, ReservationRoomIds = [r1], RequestId = "lo-g-4", AcknowledgedWarnings = true,
            Fees = [new() { ReservationRoomId = r2, Amount = 50_000 }],
        };
        (await batch.Preview(outside, ReservationBatchPermissions.All)).Message.Should().Be(string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgFeeOutside, r2));
        (await batch.Run(outside, ReservationBatchPermissions.All)).Status.Should().BeFalse("phí cho phòng của đơn ngoài tập chọn ⇒ từ chối");

        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE ReservationId = {reservation} AND BindingCode = 'CANCEL_FEE'").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE ReservationId = {reservation} AND Status = 1").Should().Be(2);
    }

    [Fact]
    public async Task PhongGoiYKhaiTrungPhongDon_TuChoiCaLenh_KhongXepPhong()
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00033");
        var (_, batch, _, _) = _rig.Request();
        var command = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-g-5", AcknowledgedWarnings = true,
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }, new() { ReservationRoomId = r1, RoomId = Rig.Room102 }],
        };

        var preview = await batch.Preview(command, ReservationBatchPermissions.All);
        preview.Status.Should().BeFalse("Xem trước cũ hiện phòng 101 (dòng đầu) nhưng Chạy xếp 102 (dòng cuối) — review R3 major 2");
        preview.Message.Should().Be(string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgAssignmentDuplicate, r1));
        (await batch.Run(command, ReservationBatchPermissions.All)).Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId IS NOT NULL").Should().Be(0);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ThieuQuyenLenhGoc_TuChoi_KhongChayDong()
    {
        var (reservation, free, assigned) = Seed();
        var (r, batch, claim, _) = _rig.Request();
        claim.OnClaim = (batchId, n) => { if (n == 1) claim.BusyBatches.Add(batchId); };
        var command = Assign(reservation, free, assigned, "lo-g-6");
        var id = (await batch.Run(command, ReservationBatchPermissions.All)).Data!.BatchIds.Single();
        claim.OnClaim = null;
        claim.BusyBatches.Clear();
        var noAssign = new ReservationBatchPermissions(new HashSet<string> { "BatchRun", "CheckIn" });

        var resent = await batch.Run(command, noAssign);

        resent.Status.Should().BeFalse("gửi lại không qua Xem trước ⇒ kiểm quyền lệnh gốc ở nhánh gửi lại (R-06-11-6, review R3 minor 1)");
        resent.Data!.ResultCode.Should().Be(ReservationBatchRules.CodeForbidden);
        _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {id} AND Result = 1").Should().Be(0, "không dòng nào chạy");
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId = " + Rig.Room101).Should().Be(0);
        (await batch.Run(command, ReservationBatchPermissions.All)).Data!.Status.Should().Be(EBatchStatus.CompletedWithErrors, "người có quyền gửi lại thì chạy tiếp");
        r.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(1);
    }

    public void Dispose() => _rig.Dispose();
}
