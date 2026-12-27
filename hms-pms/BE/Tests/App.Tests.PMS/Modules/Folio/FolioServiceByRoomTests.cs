using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI M7 «Ghi dịch vụ theo số phòng» (F-08-02 R-08-02-31…35; ĐỢT 3 A-136 mục 3): xem trước (Hợp lệ / Chặn kèm mã) không ghi; còn dòng Chặn ⇒ không tạo lô; ghi theo lô mỗi dòng MỘT lệnh K13 (cùng đường thuế phí / chặn mã gán),
/// phòng-đơn PHẢI còn Checkin dưới khoá; IDOR phòng khách sạn 2 bị chặn trước khi tạo lô.
/// </summary>
public sealed class FolioServiceByRoomTests : IDisposable
{
    private readonly FolioRig _rig = new();
    private readonly int _room101;
    private readonly int _room102;

    public FolioServiceByRoomTests()
    {
        _rig.SetHotel();
        var (zone, floor, type) = _rig.Base.SeedBasics(1, "A");
        _room101 = _rig.Base.SeedRoom(1, zone, floor, type, "101");
        _room102 = _rig.Base.SeedRoom(1, zone, floor, type, "102");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {_room101} WHERE Id = {_rig.Room}");
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private PostFolioServiceByRoomCommand Command(bool preview, string? requestId, params (int Room, int Service, decimal Qty)[] lines) => new()
    {
        Preview = preview, ExpectedDate = FolioRig.Today, RequestId = requestId,
        Lines = [.. lines.Select(x => new FolioServiceByRoomLine { RoomId = x.Room, ServiceId = x.Service, Quantity = x.Qty })],
    };

    [Fact]
    public async Task XemTruoc_PhongKhongCheckin_Chan_DongHopLe_CoTien_KhongGhi()
    {
        var r = await _rig.Request().Service.PostServiceByRoom(Command(true, null, (_room101, _rig.WaterService, 2), (_room102, _rig.WaterService, 1)));

        r.Status.Should().BeTrue(r.Message);
        r.Data.Rows[0].ResultCode.Should().Be(FolioRules.RowValid);
        r.Data.Rows[0].Total.Should().Be(40_000m);
        r.Data.Rows[0].FolioReservationRoomId.Should().Be(_rig.Room, "DC-17: Folio của phòng của đơn");
        r.Data.Rows[1].ResultCode.Should().Be(FolioRules.RowNotCheckin);
        r.Data.Rows[1].Message.Should().Be("Phòng 102 không có đơn đang In-house");
        _rig.Transactions().Should().Be(0);
        _rig.Batches().Should().Be(0);
    }

    [Fact]
    public async Task Ghi_ConDongChan_TuChoiCaLenh_KhongTaoLo()
    {
        var r = await _rig.Request().Service.PostServiceByRoom(Command(false, "m7-1", (_room101, _rig.WaterService, 1), (_room102, _rig.WaterService, 1)));

        r.Status.Should().BeFalse();
        r.Data.ResultCode.Should().Be("ROWS_BLOCKED");
        _rig.Batches().Should().Be(0);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task Ghi_HaiDongCungPhong_LaHaiGiaoDichDocLap_GanPhongPhatSinh()
    {
        var request = _rig.Request();
        var r = await request.Service.PostServiceByRoom(Command(false, "m7-2", (_room101, _rig.WaterService, 1), (_room101, _rig.WaterService, 3)));

        r.Data.CountProcessed.Should().Be(2, r.Message + request.Errors);
        r.Data.Total.Should().Be(80_000m);
        var rows = await request.RowsAsync();
        rows.Should().HaveCount(2);
        rows.Should().OnlyContain(x => x.UseReservationRoomId == _rig.Room && x.FolioReservationRoomId == _rig.Room && x.PostMode == 0 && x.Page == 1);
        rows.Select(x => x.Total).Should().Equal([20_000m, 60_000m], "giá niêm yết, không chiết khấu (R-08-02-35); cùng phòng theo thứ tự bảng nhập");
        _rig.Base.Rows("SELECT OperationType FROM \"BatchOperation\"").Should().Equal([FolioRules.OperationServiceByRoom]);

        var again = await _rig.Request().Service.PostServiceByRoom(Command(false, "m7-2", (_room101, _rig.WaterService, 1), (_room101, _rig.WaterService, 3)));
        (again.Data.ResultCode, again.Data.CountProcessed, again.Data.Total).Should().Be(("ERR-DUP", 2, 80_000m), "gửi lặp ⇒ bảng cũ với ĐÚNG tổng, không 0");
        _rig.Transactions().Should().Be(2, "gửi lặp không ghi lần hai");
    }

    [Fact]
    public async Task DichVuMaGanDacBiet_Chan_VaIdorPhongKhachSan2_TuChoi()
    {
        var roomDay = _rig.SeedBound(FolioRules.BindingRoomDay);
        var special = await _rig.Request().Service.PostServiceByRoom(Command(true, null, (_room101, roomDay, 1)));
        special.Data.Rows.Single().ResultCode.Should().Be(FolioRules.CodeServiceRoute, "R-08-02-5: tiền phòng chỉ ghi ở màn tính tiền phòng");

        var (zone2, floor2, type2) = _rig.Base.SeedBasics(2, "B");
        var foreign = _rig.Base.SeedRoom(2, zone2, floor2, type2, "201");
        var idor = await _rig.Request().Service.PostServiceByRoom(Command(false, "m7-3", (foreign, _rig.WaterService, 1)));
        idor.Data.ResultCode.Should().Be(FolioRules.CodeHotelMismatch);
        _rig.Batches().Should().Be(0);
    }

    [Fact]
    public async Task ChonThangPhongDon_DongHopLe_PhongDonKhongCheckin_Chan()
    {
        var booked = _rig.SeedStay(_rig.Reservation, status: (int)EReservationRoomStatus.Booked, roomId: _room102);
        var cmd = new PostFolioServiceByRoomCommand
        {
            Preview = true, ReservationId = _rig.Reservation, ExpectedDate = FolioRig.Today,
            Lines = [new FolioServiceByRoomLine { ReservationRoomId = _rig.Room, ServiceId = _rig.WaterService, Quantity = 1 }, new FolioServiceByRoomLine { ReservationRoomId = booked, ServiceId = _rig.WaterService, Quantity = 1 }],
        };

        var r = await _rig.Request().Service.PostServiceByRoom(cmd);

        r.Data.Rows[0].ResultCode.Should().Be(FolioRules.RowValid);
        r.Data.Rows[0].ReservationRoomId.Should().Be(_rig.Room);
        r.Data.Rows[1].ResultCode.Should().Be(FolioRules.RowNotCheckin, "phòng của đơn chọn thẳng vẫn phải đang In-house (R-08-02-31)");
    }

    /// <summary>Lệnh ghi theo phòng-đơn (phạm vi khách sạn) — dòng 1 phòng-đơn chính (P101), dòng 2 phòng-đơn của đơn thứ hai (P102).</summary>
    private (PostFolioServiceByRoomCommand Cmd, int Res2, int Stay2) TwoStays(string requestId)
    {
        var (res2, stay2) = _rig.SeedOtherBooking(1, "BK-2");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {_room102} WHERE Id = {stay2}");
        var cmd = new PostFolioServiceByRoomCommand
        {
            Preview = false, ExpectedDate = FolioRig.Today, RequestId = requestId,
            Lines = [new FolioServiceByRoomLine { ReservationRoomId = _rig.Room, ServiceId = _rig.WaterService, Quantity = 1 }, new FolioServiceByRoomLine { ReservationRoomId = stay2, ServiceId = _rig.WaterService, Quantity = 2 }],
        };
        return (cmd, res2, stay2);
    }

    [Fact]
    public async Task ThuLai_DongDaGhi_NayPhongDaCheckout_KhongChanCaLenh_ChayLaiDongLoi()
    {
        var (cmd, res2, stay2) = TwoStays("m7-r1");
        var first = _rig.Request();
        first.Locks.OnRoomsLock = rid => { if (rid == res2) Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSql(first.Db.Database, $"UPDATE \"ReservationRoom\" SET Status = {(int)EReservationRoomStatus.Booked} WHERE Id = {stay2}"); };
        var r1 = await first.Service.PostServiceByRoom(cmd);
        r1.Data.Rows.Select(x => x.Result).Should().Equal([(byte)EBatchItemResult.Processed, (byte)EBatchItemResult.Error], r1.Message);

        _rig.SetStatus(stay2, (int)EReservationRoomStatus.Checkin);
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);   // dòng ĐÃ ghi: phòng nay đã trả
        cmd.RequestId = "m7-r2";
        cmd.RetryOfRequestId = "m7-r1";
        var retry = await _rig.Request().Service.PostServiceByRoom(cmd);

        retry.Status.Should().BeTrue(retry.Message);
        retry.Data.ResultCode.Should().NotBe("ROWS_BLOCKED", "chỉ dòng SẼ chạy lại phải hợp lệ (blocker review)");
        retry.Data.Rows.Should().OnlyContain(x => x.Result == (byte)EBatchItemResult.Processed);
        _rig.Transactions().Should().Be(2, "dòng đã ghi KHÔNG ghi lại; dòng lỗi được ghi");
        _rig.Batches().Should().Be(1);
    }

    [Fact]
    public async Task TiepTucSauErrDay_DongDaGhiNayCheckout_KhongChan()
    {
        var (cmd, res2, _) = TwoStays("m7-d1");
        var first = _rig.Request();
        first.Locks.OnRoomsLock = rid => { if (rid == _rig.Reservation) first.Locks.SystemDate = FolioRig.Today.AddDays(1); };   // Đóng ngày chen sau dòng 1
        var r1 = await first.Service.PostServiceByRoom(cmd);
        r1.Data.Rows.Select(x => (x.Result, x.ResultCode)).Should().Equal([((byte)EBatchItemResult.Processed, "OK"), ((byte)EBatchItemResult.NotProcessed, FolioRules.CodeErrDay)]);
        _ = res2;

        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        _rig.Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{FolioRig.Text(FolioRig.Today.AddDays(1))}' WHERE HotelId = 1");
        cmd.RequestId = "m7-d2";
        cmd.RetryOfRequestId = "m7-d1";
        cmd.ExpectedDate = FolioRig.Today.AddDays(1);
        var next = await _rig.Request(systemDate: FolioRig.Today.AddDays(1)).Service.PostServiceByRoom(cmd);

        next.Status.Should().BeTrue(next.Message);
        next.Data.CountProcessed.Should().Be(2);
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task ThuLai_DongSeChayLaiBiChan_VanTuChoi_RowsBlocked()
    {
        var (cmd, res2, stay2) = TwoStays("m7-b1");
        var first = _rig.Request();
        first.Locks.OnRoomsLock = rid => { if (rid == res2) Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSql(first.Db.Database, $"UPDATE \"ReservationRoom\" SET Status = {(int)EReservationRoomStatus.Booked} WHERE Id = {stay2}"); };
        await first.Service.PostServiceByRoom(cmd);
        cmd.RequestId = "m7-b2";
        cmd.RetryOfRequestId = "m7-b1";
        var retry = await _rig.Request().Service.PostServiceByRoom(cmd);   // phòng-đơn 2 vẫn Booked ⇒ dòng sẽ chạy lại bị Chặn
        retry.Data.ResultCode.Should().Be("ROWS_BLOCKED");
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task PhongDonDoiTrangThaiDuoiKhoa_DongLoi_KhongGhi()
    {
        var request = _rig.Request();
        request.Locks.OnRoomsLock = _ => Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSql(request.Db.Database,
            $"UPDATE \"ReservationRoom\" SET Status = {(int)EReservationRoomStatus.Booked} WHERE Id = {_rig.Room}");

        var r = await request.Service.PostServiceByRoom(Command(false, "m7-4", (_room101, _rig.WaterService, 1)));

        r.Data.Rows.Single().Result.Should().Be((byte)EBatchItemResult.Error);
        r.Data.Rows.Single().ResultCode.Should().Be(FolioRules.RowNotCheckin, "lô ghi theo số phòng đòi phòng của đơn còn Checkin DƯỚI khoá (R-08-02-31)");
        _rig.Transactions().Should().Be(0);
    }
}
