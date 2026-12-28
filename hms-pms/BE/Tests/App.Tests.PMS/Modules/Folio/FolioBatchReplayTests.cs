using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// GỬI LẠI một lô (decisions #105): giao diện giữ nguyên mã khi mất phản hồi, kể cả người dùng đã đổi trang hay số tiền. Bảng trả về phải nói ĐÚNG khoản đã ghi trong sổ, không chép lại lệnh vừa gửi;
/// không ghi tiền lần hai; đổi loại tiền phòng thì từ chối chứ không báo «đã ghi».
/// </summary>
public sealed class FolioBatchReplayTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <summary>Gieo khách sạn, dịch vụ tiền phòng ngày (thuế 8, phí 5) và giá đêm của phòng chính.</summary>
    public FolioBatchReplayTests()
    {
        _rig.SetHotel();
        _rig.SeedBound(FolioRules.BindingRoomDay, tax: 8, charge: 5);
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var (zone, floor, type) = _rig.Base.SeedBasics(1, "A");
        var room = _rig.Base.SeedRoom(1, zone, floor, type, "101");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {room} WHERE Id = {_rig.Room}");   // ghi dịch vụ theo số phòng đòi phòng đã xếp
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static decimal Expected(decimal price) => FolioMath.Compute(price, 1, 0, 0, 8, 5, false).Total;

    private static PostFolioRoomChargeCommand RoomDay(string requestId, int page, string? retryOf, params (int Room, decimal Total)[] lines)
    {
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, requestId, lines);
        command.Page = page;
        command.RetryOfRequestId = retryOf;
        return command;
    }

    /// <summary>Lệnh ghi nước suối theo số phòng cho phòng-đơn chính.</summary>
    private PostFolioServiceByRoomCommand Water(string requestId, decimal quantity, int page) => new()
    {
        Preview = false, ExpectedDate = FolioRig.Today, RequestId = requestId, Lines = [new FolioServiceByRoomLine { ReservationRoomId = _rig.Room, ServiceId = _rig.WaterService, Quantity = quantity, Page = page }],
    };

    private string Scalar(string sql) => _rig.Base.Rows(sql).Single();

    [Fact]
    public async Task GuiLaiCungMa_DaDoiTrangVaSoTien_TraDungKhoanDaGhi_KhongGhiLanHai()
    {
        var first = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-1", 1, null, (_rig.Room, Expected(1_000_000m))));
        var written = first.Data.Rows.Single();
        (written.Result, written.Page, written.Total).Should().Be(((byte)EBatchItemResult.Processed, 1, Expected(1_000_000m)), first.Message);

        var again = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-1", 2, null, (_rig.Room, 999_999m)));

        (again.Status, again.Data.ResultCode, again.Data.IsDuplicate).Should().Be((true, "ERR-DUP", true), again.Message);
        var row = again.Data.Rows.Single();
        row.Page.Should().Be(1, "khoản đã ghi nằm ở trang 1, không phải trang vừa đổi");
        row.Total.Should().Be(Expected(1_000_000m), "số tiền trong sổ, không phải số vừa gửi");
        row.FolioReservationRoomId.Should().Be(_rig.Room);
        row.TransactionId.Should().Be(written.TransactionId).And.NotBeNull();
        again.Data.Total.Should().Be(Expected(1_000_000m));
        _rig.Transactions().Should().Be(1);
        _rig.Base.Rows("SELECT Page FROM \"Transaction\"").Should().Equal(["1"]);
    }

    [Fact]
    public async Task GuiLaiCungMa_KhacLoaiTienPhong_TuChoi_KhongBaoDaGhi()
    {
        _rig.SeedBound(FolioRules.BindingEarlyIn);
        await _rig.Request().Service.PostRoomCharge(RoomDay("rp-2", 1, null, (_rig.Room, Expected(1_000_000m))));

        var other = FolioDot3Kit.RoomCharge(FolioRules.BindingEarlyIn, "rp-2", (_rig.Room, 50_000m));
        var r = await _rig.Request(earlyLatePrices: new FakeEarlyLatePriceLookup()).Service.PostRoomCharge(other);

        r.Status.Should().BeFalse("phụ phí đến sớm chưa hề ghi");
        r.Data.ResultCode.Should().Be(FolioRules.CodeItemsMismatch);
        r.Message.Should().Contain("tiền phòng theo ngày").And.Contain("chưa ghi gì");
        r.Data.Rows.Should().BeEmpty();
        _rig.Transactions().Should().Be(1);

        other.RequestId = "rp-2b";
        other.RetryOfRequestId = "rp-2";
        (await _rig.Request(earlyLatePrices: new FakeEarlyLatePriceLookup()).Service.PostRoomCharge(other)).Data.ResultCode.Should().Be(FolioRules.CodeItemsMismatch, "Thử lại cũng không được đổi loại");
        _rig.Transactions().Should().Be(1);
        _rig.Batches().Should().Be(1);
    }

    [Fact]
    public async Task ThuLaiNhieuLan_MoiLanMotTrang_BangNaoCungTraDungTrangVaSoCuaTungDong()
    {
        var second = _rig.SeedStay(_rig.Reservation);
        var third = _rig.SeedStay(_rig.Reservation);
        var lines = new[] { (_rig.Room, Expected(1_000_000m)), (second, Expected(800_000m)), (third, Expected(700_000m)) };
        (await _rig.Request().Service.PostRoomCharge(RoomDay("rp-3", 1, null, lines))).Data.CountProcessed.Should().Be(1, "hai phòng sau chưa có giá đêm");

        _rig.SeedNight(second, 800_000m);
        var retry1 = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-3a", 2, "rp-3", lines));
        retry1.Data.Rows.Take(2).Select(x => (x.Page, x.Total)).Should().Equal([(1, Expected(1_000_000m)), (2, Expected(800_000m))], "dòng ghi ở lượt đầu giữ trang 1 dù lần Thử lại gửi trang 2");

        _rig.SeedNight(third, 700_000m);
        var retry2 = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-3b", 3, "rp-3", lines));
        var expected = new[] { (1, Expected(1_000_000m)), (2, Expected(800_000m)), (3, Expected(700_000m)) };
        retry2.Data.Rows.Select(x => (x.Page!.Value, x.Total!.Value)).Should().Equal(expected);
        retry2.Data.CountProcessed.Should().Be(3);

        // Gửi lại mã gốc, rồi gửi lại mã của lần Thử lại cuối, đều với nội dung đã đổi:
        var changed = lines.Select(x => (x.Item1, 1m)).ToArray();
        foreach (var resend in new[] { RoomDay("rp-3", 4, null, changed), RoomDay("rp-3b", 4, "rp-3", changed) })
        {
            var again = await _rig.Request().Service.PostRoomCharge(resend);
            again.Data.ResultCode.Should().Be("ERR-DUP", again.Message);
            again.Data.Rows.Select(x => (x.Page!.Value, x.Total!.Value)).Should().Equal(expected, "tìm được khoản của TỪNG lần chạy");
            again.Data.Rows.Select(x => x.TransactionId).Should().OnlyHaveUniqueItems().And.NotContainNulls();
            again.Data.Total.Should().Be(expected.Sum(x => x.Item2));
        }

        _rig.Transactions().Should().Be(3);
    }

    [Fact]
    public async Task MatDienGiuaChung_TienDaGhiMaDongLoChuaLuu_GuiLaiVoiTrangKhac_TraTrangDaGhi()
    {
        await _rig.Request().Service.PostRoomCharge(RoomDay("rp-4", 1, null, (_rig.Room, Expected(1_000_000m))));
        _rig.Base.Execute("UPDATE \"BatchOperationItem\" SET Result = 0, ResultCode = NULL");   // máy chủ dừng sau khi ghi tiền, trước khi lưu kết quả dòng

        var again = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-4", 2, null, (_rig.Room, 999_999m)));

        var row = again.Data.Rows.Single();
        (row.Result, row.Page, row.Total).Should().Be(((byte)EBatchItemResult.Processed, 1, Expected(1_000_000m)), "khoá con trả lại kết quả cũ thì trang và số tiền cũng phải là của khoản cũ");
        again.Data.Total.Should().Be(Expected(1_000_000m));
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task LoTaoTruocBanNay_KhongCoThamSo_VanTraDungKhoanDaGhi_VaThuLaiDuoc()
    {
        var second = _rig.SeedStay(_rig.Reservation);
        var lines = new[] { (_rig.Room, Expected(1_000_000m)), (second, Expected(800_000m)) };
        await _rig.Request().Service.PostRoomCharge(RoomDay("rp-5", 1, null, lines));
        _rig.Base.Execute("UPDATE \"BatchOperation\" SET ParamsJson = NULL");
        var old = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-5", 3, null, (_rig.Room, 1m), (second, 1m)));
        (old.Data.ResultCode, old.Data.Rows[0].Page, old.Data.Rows[0].Total).Should().Be(("ERR-DUP", 1, Expected(1_000_000m)), "lô cũ không ghi mã lượt thì tìm theo chính mã gốc");

        _rig.SeedNight(second, 800_000m);
        var retry = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-5a", 2, "rp-5", lines));
        retry.Data.Rows.Select(x => (x.Page!.Value, x.Total!.Value)).Should().Equal([(1, Expected(1_000_000m)), (2, Expected(800_000m))], retry.Message);

        var again = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-5", 3, null, lines));
        again.Data.Rows.Select(x => x.Page!.Value).Should().Equal([1, 2]);
        FolioBatchParams.Read(Scalar("SELECT ParamsJson FROM \"BatchOperation\"")).RunIds.Should().Equal(["rp-5", "rp-5a"]);
    }

    [Fact]
    public async Task ThamSoLo_NhoLoaiTienPhongVaMaLuot_KhongNhoGhiChu()
    {
        var command = RoomDay("rp-6", 1, null, (_rig.Room, Expected(1_000_000m)));
        command.Note = "Khách Nguyễn Văn A";
        (await _rig.Request().Service.PostRoomCharge(command)).Data.CountProcessed.Should().Be(1);

        Scalar("SELECT ParamsJson FROM \"BatchOperation\"").Should().Be("{\"BindingCode\":\"ROOM_DAY\",\"RunIds\":[\"rp-6\"]}", "chỉ mã kỹ thuật, không ghi chú hay tên khách");
    }

    [Fact]
    public async Task DichVuTheoSoPhong_GuiLaiVoiSoLuongKhac_TraSoDaGhi()
    {
        var first = await _rig.Request().Service.PostServiceByRoom(Water("rp-7", 1, 1));
        first.Data.Total.Should().Be(20_000m, first.Message);

        var again = await _rig.Request().Service.PostServiceByRoom(Water("rp-7", 5, 2));

        again.Data.ResultCode.Should().Be("ERR-DUP", again.Message);
        (again.Data.Rows.Single().Page, again.Data.Rows.Single().Total, again.Data.Total).Should().Be((1, 20_000m, 20_000m), "đã ghi 1 chai ở trang 1, không phải 5 chai ở trang 2");
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task ThuLai_LanGuiKhacVuaGhiXongTruocKhiNhanLo_KhongGhiLanHai_KhongDeMaLuot()
    {
        var command = Water("rp-8", 1, 1);
        var failing = _rig.Request();
        failing.Locks.TimeoutOnSystemDate = true;
        (await failing.Service.PostServiceByRoom(command)).Data.CountError.Should().Be(1, "lượt đầu hỏng vì chờ khoá quá hạn");

        // Phiên A đã Thử lại xong (tiền + kết quả khoá con đã ở CSDL); phiên B đọc dòng lô TRƯỚC khi A lưu, nên chỉ thấy khi nhận được khoá.
        var paid = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, useRoom: _rig.Room);
        _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "rp-8a#1.1"), ("ResultCode", "OK"), ("ResultJson", $"{{\"TransactionIds\":[{paid}]}}"), ("IsUsed", 0), ("CreatedDate", "2026-01-01 00:00:00"));
        var session = _rig.Request();
        var runs = new FolioBatchParams().WithRuns("rp-8", "rp-8a").Write();
        session.Locks.OnBatchesLock = () =>
        {
            session.Db.Database.ExecuteSql($"UPDATE \"BatchOperationItem\" SET Result = 1, ResultCode = 'OK'");
            session.Db.Database.ExecuteSql($"UPDATE \"BatchOperation\" SET Status = 2, ParamsJson = {runs}");
        };
        command.RequestId = "rp-8b";
        command.RetryOfRequestId = "rp-8";

        var b = await session.Service.PostServiceByRoom(command);

        _rig.Transactions().Should().Be(1, "dòng phiên A đã ghi không được ghi thêm dưới mã lượt của phiên B");
        var row = b.Data.Rows.Single();
        (row.Result, row.TransactionId, row.Total).Should().Be(((byte)EBatchItemResult.Processed, (int?)paid, (decimal?)20_000m), b.Message + session.Errors);
        FolioBatchParams.Read(Scalar("SELECT ParamsJson FROM \"BatchOperation\"")).RunIds.Should().Equal(["rp-8", "rp-8a", "rp-8b"], "không đè mã lượt của phiên A");
    }

    [Fact]
    public async Task NhieuLoCon_PhatLai_MoiDongDungTrangVaSoCuaMinh()
    {
        _rig.SetHotel(batchSize: 2);
        var second = _rig.SeedStay(_rig.Reservation);
        var third = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(second, 800_000m);
        _rig.SeedNight(third, 700_000m);
        var first = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-9", 1, null, (_rig.Room, Expected(1_000_000m)), (second, Expected(800_000m)), (third, Expected(700_000m))));
        (first.Data.BatchCount, first.Data.CountProcessed).Should().Be((2, 3), first.Message);

        var again = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-9", 2, null, (_rig.Room, 1m), (second, 1m), (third, 1m)));

        again.Data.Rows.Select(x => (x.BatchNo, x.Page, x.Total, x.TransactionId)).Should().Equal(first.Data.Rows.Select(x => (x.BatchNo, x.Page, x.Total, x.TransactionId)), "dòng 1 của lô con 2 không được nhận số của dòng 1 lô con 1");
        _rig.Transactions().Should().Be(3);
    }

    [Fact]
    public async Task PhatLai_KhoanDaChuyenTrang_TraTrangHienTai_KhoanDaHuy_DeTrongVaKhongCongVaoTong()
    {
        var first = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-10", 1, null, (_rig.Room, Expected(1_000_000m))));
        var id = first.Data.Rows.Single().TransactionId!.Value;

        var moved = await _rig.Request().Service.MoveTransaction(_rig.Move("rp-10-mv", "page", 2, null, id));
        moved.Status.Should().BeTrue(moved.Message);
        (await _rig.Request().Service.PostRoomCharge(RoomDay("rp-10", 1, null, (_rig.Room, 1m)))).Data.Rows.Single().Page.Should().Be(2, "người dùng tìm khoản ở trang đang chứa nó");

        var cancelled = await _rig.Request().Service.CancelTransaction(_rig.Cancel("rp-10-x", "Ghi nhầm", id));
        cancelled.Status.Should().BeTrue(cancelled.Message);
        var again = await _rig.Request().Service.PostRoomCharge(RoomDay("rp-10", 1, null, (_rig.Room, Expected(1_000_000m))));

        again.Data.IsDuplicate.Should().BeTrue();
        (again.Data.Rows.Single().Page, again.Data.Rows.Single().Total, again.Data.Total).Should().Be(((int?)null, (decimal?)null, 0m), "không hiện trang 100, không cộng khoản đã huỷ vào tiền đã ghi");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DichVuTheoSoPhong_GuiLaiKhiPhongDaTraHoacOBiSua_VanTraKhoanDaGhi(bool checkedOut)
    {
        (await _rig.Request().Service.PostServiceByRoom(Water("rp-11", 1, 1))).Data.CountProcessed.Should().Be(1);
        if (checkedOut)
            _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);

        var again = await _rig.Request().Service.PostServiceByRoom(Water("rp-11", checkedOut ? 1 : 0, 1));   // số lượng 0: dòng không hợp lệ nếu là lệnh mới

        (again.Status, again.Data.ResultCode, again.Data.Total).Should().Be((true, "ERR-DUP", 20_000m), "báo «dòng bị chặn» thì người dùng tưởng chưa ghi: " + again.Message);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task ThuLaiBangMaMoi_KhiLuotTruocDaGhiTienMaDongChuaLuu_NhanLaiKhoanCu_KhongGhiLanHai()
    {
        var first = await _rig.Request().Service.PostServiceByRoom(Water("rp-12", 1, 1));
        _rig.Base.Execute("UPDATE \"BatchOperationItem\" SET Result = 3, ResultCode = 'ERR-ROW'");   // tiền đã ghi nhưng máy chủ không nhận được trả lời của CSDL nên ghi dòng là Lỗi
        var retry = Water("rp-12b", 1, 1);
        retry.RetryOfRequestId = "rp-12";

        var r = await _rig.Request().Service.PostServiceByRoom(retry);

        _rig.Transactions().Should().Be(1, "dịch vụ theo số phòng không có chỉ mục chống trùng, chỉ khoá con của lượt trước biết đã ghi");
        (r.Data.Rows.Single().TransactionId, r.Data.Total, r.Data.Status).Should().Be((first.Data.Rows.Single().TransactionId, 20_000m, (byte)EBatchStatus.Completed), r.Message);
    }

    [Fact]
    public async Task DichVuTheoSoPhong_GuiLaiKhiDongLoiNayBiChan_TraBangCu_KhongBaoChanCaLenh()
    {
        var failing = _rig.Request();
        failing.Locks.TimeoutOnSystemDate = true;
        (await failing.Service.PostServiceByRoom(Water("rp-13", 1, 1))).Data.CountError.Should().Be(1);
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);

        var again = await _rig.Request().Service.PostServiceByRoom(Water("rp-13", 1, 1));

        (again.Status, again.Data.ResultCode, again.Data.CountError).Should().Be((true, "ERR-DUP", 1), "gửi lại cùng mã không chạy lại dòng Lỗi nên không đòi dòng đó hợp lệ: " + again.Message);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task ThuLai_LanGuiKhacVuaChoDongBoQua_KhongChayLaiDongDo()
    {
        var failing = _rig.Request();
        failing.Locks.TimeoutOnSystemDate = true;
        (await failing.Service.PostServiceByRoom(Water("rp-14", 1, 1))).Data.CountError.Should().Be(1);
        var session = _rig.Request();
        session.Locks.OnBatchesLock = () => session.Db.Database.ExecuteSql($"UPDATE \"BatchOperationItem\" SET Result = 2, ResultCode = 'TRUNG'");
        var retry = Water("rp-14b", 1, 1);
        retry.RetryOfRequestId = "rp-14";

        var r = await session.Service.PostServiceByRoom(retry);

        r.Data.Rows.Single().Result.Should().Be((byte)EBatchItemResult.Skipped, "kết quả của dòng đọc lại sau khi nhận lô: " + r.Message + session.Errors);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task DongDuocLanGuiKhacGhiXenGiua_TraTrangVaSoCuaKhoanDaGhi()
    {
        var second = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(second, 800_000m);
        var paid = _rig.SeedTransaction(_rig.Reservation, second, _rig.WaterService, 777_000m, page: 3, useRoom: second);
        _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "cho-gan"), ("ResultCode", "OK"), ("ResultJson", $"{{\"TransactionIds\":[{paid}]}}"), ("IsUsed", 0), ("CreatedDate", "2026-01-01 00:00:00"));
        var session = _rig.Request();
        session.Locks.OnReservationLock = _ => session.Db.Database.ExecuteSql($"UPDATE \"CommandRequest\" SET RequestId = 'rp-15#1.2' WHERE RequestId = 'cho-gan'");   // lúc đang ghi dòng 1 thì lần gửi kia ghi xong dòng 2

        var r = await session.Service.PostRoomCharge(RoomDay("rp-15", 1, null, (_rig.Room, Expected(1_000_000m)), (second, Expected(800_000m))));

        r.Data.Rows.Select(x => (x.Page, x.Total)).Should().Equal([(1, Expected(1_000_000m)), (3, 777_000m)], "dòng 2 nói khoản lần gửi kia đã ghi: " + r.Message + session.Errors);
        r.Data.Rows[1].TransactionId.Should().Be(paid);
        r.Data.Total.Should().Be(Expected(1_000_000m) + 777_000m);
        _rig.Transactions().Should().Be(2);
    }
}
