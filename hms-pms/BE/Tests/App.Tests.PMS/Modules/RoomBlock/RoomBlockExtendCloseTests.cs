using App.Modules.PMS.Persistence;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// HÀNH VI gia hạn K79 và đóng khoá K80 (F-02-06; R-02-06-9…11, 15…21, 24): gia hạn ĐÓNG khoá cũ TRƯỚC rồi ghi khoá mới (nếu đảo thứ tự, chỉ mục duy nhất làm hỏng giao dịch) và phát ĐÚNG MỘT EV-21 «gia hạn»; chỉ <c>OutOfOrder</c> chưa đóng gia hạn được;
/// ngày mới phải lớn hơn ngày cuối hiện tại; khoá chưa bắt đầu giữ <c>StartDate</c> / đóng bằng ngày <c>StartDate</c>; đóng điền <c>ActualEndDate</c> theo ngày LỚN HƠN trong hai ngày, không đổi người tạo; đã đóng ⇒ <c>ERR-STATE</c>; cô lập khách sạn.
/// </summary>
public sealed class RoomBlockExtendCloseTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;

    private readonly RoomBlockRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static ExtendRoomBlockCommand Extend(int id, DateTime newEnd, string requestId, string reason = "Cho linh kien")
        => new() { Id = id, Reason = reason, NewPlannedEndDate = newEnd, RequestId = requestId };

    [Fact]
    public async Task GiaHan_DongKhoaCuTruoc_GhiKhoaMoi_DungMotSuKienGiaHan_KhongKhoangHo()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25), reason: "Hong dieu hoa");

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-EXT", reason: "  Cho linh kien  "));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var fresh = response.Data!.Block!;
        fresh.Id.Should().BeGreaterThan(oldId);
        _rig.Base.Rows($"SELECT Id, Type, Reason, StartDate, PlannedEndDate, ActualEndDate, CreatedUser, UpdatedUser FROM \"RoomBlock\" WHERE RoomId = {room} ORDER BY Id").Should().Equal(
            $"{oldId}|0|Hong dieu hoa|2026-11-20 00:00:00|2026-11-25 00:00:00|2026-11-23 00:00:00|0|{RoomBlockRig.ActorId}",
            $"{fresh.Id}|0|Cho linh kien|2026-11-23 00:00:00|2026-11-30 00:00:00||{RoomBlockRig.ActorId}|");
        request.Events.Events.Should().ContainSingle("gia hạn phát đúng MỘT EV-21 thay cho hai (R-02-06-24)").Which.Should()
            .Match<RoomBlockChangedEvent>(e => e.ChangeType == "GIA_HAN" && e.BlockId == fresh.Id && e.PreviousBlockId == oldId && e.PlannedEndDate == new DateTime(2026, 11, 30));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ExtendRoomBlock:%' AND ObjectId IN ('{oldId}', '{fresh.Id}')").Should().Be(2, "nhật ký ghi theo cả khoá cũ và khoá mới");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-EXT|OK"]);

        // không khoảng hở: EffectiveTo của khoá cũ = EffectiveFrom của khoá mới (R-02-06-19)
        var list = await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(new RoomBlockSearchPagedCommand { RoomId = room });
        var oldDto = list.Data!.Single(x => x.Id == oldId);
        var newDto = list.Data!.Single(x => x.Id == fresh.Id);
        (oldDto.EffectiveTo, newDto.EffectiveFrom).Should().Be((Today, Today));
    }

    [Fact]
    public async Task GiaHan_KhoaCuChuaBatDau_KhoaMoiGiuStartDateCu_KhoaCuDongBangStartDate()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 27), new DateTime(2026, 11, 29));

        var response = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 12, 3), "REQ-EXT"));

        response.Status.Should().BeTrue(response.Message);
        _rig.Base.Rows($"SELECT StartDate, ActualEndDate FROM \"RoomBlock\" WHERE Id = {oldId}").Should().Equal(["2026-11-27 00:00:00|2026-11-27 00:00:00"], "khoá cũ chưa bắt đầu đóng ⇒ ActualEndDate = ngày StartDate (hiệu lực rỗng)");
        response.Data!.Block!.StartDate.Should().Be(new DateTime(2026, 11, 27), "khoá cũ chưa bắt đầu ⇒ khoá mới GIỮ StartDate của khoá cũ, phòng không bị khoá sớm");
    }

    [Fact]
    public async Task GiaHan_OutOfService_KhoaDaDong_TuChoiErrState_NgayMoiSaiKhongLuu_RequestIdDaOkTraKetQuaCu()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var service = _rig.SeedBlock(1, room, 1, Today);
        var closed = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 10), new DateTime(2026, 11, 15), new DateTime(2026, 11, 16));
        var open = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));

        var notExtendable = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(service, new DateTime(2026, 12, 1), "REQ-1"));
        (notExtendable.Status, notExtendable.Message, notExtendable.Data!.ResultCode).Should().Be((false, "Chỉ gia hạn được khoá hỏng tạm thời", "ERR-STATE"), "OutOfService không gia hạn được (R-02-06-17)");
        var alreadyClosed = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(closed, new DateTime(2026, 12, 1), "REQ-2"));
        (alreadyClosed.Status, alreadyClosed.Message, alreadyClosed.Data!.ResultCode).Should().Be((false, "Khoá này đã được đóng", "ERR-STATE"));
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\" ORDER BY RequestId").Should().Equal("REQ-1|ERR-STATE", "REQ-2|ERR-STATE");

        foreach (var (day, field, message) in new[] { (25, "NewPlannedEndDate", "Ngày cuối khoá dự kiến mới phải lớn hơn ngày cuối hiện tại"), (24, "NewPlannedEndDate", "Ngày cuối khoá dự kiến mới phải lớn hơn ngày cuối hiện tại") })
        {
            var bad = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(open, new DateTime(2026, 11, day), "REQ-3"));
            (bad.Status, bad.Field, bad.Message).Should().Be((false, field, message));
        }

        _rig.RequestCount().Should().Be(2, "ngày mới không đạt KHÔNG lưu theo RequestId (chỉ ERR-STATE / OK)");
        _rig.BlockCount(room).Should().Be(3, "không khoá nào được ghi / đóng");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"RoomBlock\" WHERE ActualEndDate IS NULL").Should().Be(2);

        var good = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(open, new DateTime(2026, 11, 26), "REQ-4"));
        good.Status.Should().BeTrue(good.Message);
        var replay = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(open, new DateTime(2026, 11, 28), "REQ-4"));
        (replay.Status, replay.Data!.IsDuplicate, replay.Data.Block!.Id).Should().Be((true, true, good.Data!.Block!.Id), "cùng RequestId đã OK ⇒ trả kết quả cũ, KHÔNG gia hạn lần hai");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"RoomBlock\" WHERE RoomId = {room} AND Type = 0 AND ActualEndDate IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task GiaHan_CongChan_KhongGhiGi_KhoaCuVanMo_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var gate = ScriptedBlockGate.Always(ERoomGateVerdict.Blocked, "Phòng đang In-house");

        var request = _rig.Request(RoomBlockRig.Dept1, gate);
        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-G"));

        (response.Status, response.Message).Should().Be((false, "Phòng đang In-house"));
        _rig.Base.Rows($"SELECT Id, ActualEndDate FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|"], "chặn ⇒ không đóng khoá cũ, không ghi khoá mới");
        _rig.RequestCount().Should().Be(0, "chặn là từ chối thường — KHÔNG lưu RequestId");
        request.Events.Events.Should().BeEmpty();
        var call = gate.Calls.Should().ContainSingle("GATE-08 chạy cho KHOÁ MỚI").Subject;
        (call.Start, call.End).Should().Be((Today, (DateTime?)new DateTime(2026, 11, 30)));
    }

    [Fact]
    public async Task Dong_KhoaDangHieuLuc_ActualEndDateLaNgayHeThong_KhongDoiNguoiTao_NhatKy_SuKienDong()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var id = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = id });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows($"SELECT ActualEndDate, CreatedUser, CreatedDate, UpdatedUser FROM \"RoomBlock\" WHERE Id = {id}").Should().Equal([$"2026-11-23 00:00:00|0|2026-01-01 00:00:00|{RoomBlockRig.ActorId}"], "chỉ điền ActualEndDate / UpdatedDate / UpdatedUser; CreatedUser / CreatedDate không đổi (R-02-06-16)");
        (response.Data!.State, response.Data.EffectiveTo, response.Data.IsOverdue).Should().Be((ERoomBlockState.Closed, (DateTime?)Today, false));
        request.Events.Events.Should().ContainSingle().Which.Should().Match<RoomBlockChangedEvent>(e => e.ChangeType == "DONG" && e.BlockId == id && e.ActualEndDate == Today);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CloseRoomBlock:%' AND ObjectId = '{id}'").Should().Be(1);
    }

    [Fact]
    public async Task Dong_KhoaChuaBatDau_ActualEndDateLaNgayStartDate_KhongBaoGioNhoHonStartDate()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var id = _rig.SeedBlock(1, room, 1, new DateTime(2026, 12, 5));

        var response = await _rig.Request(RoomBlockRig.Dept1).Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = id });

        response.Status.Should().BeTrue(response.Message);
        response.Data!.ActualEndDate.Should().Be(new DateTime(2026, 12, 5), "khoá chưa bắt đầu đóng ⇒ ActualEndDate = ngày StartDate (hiệu lực rỗng; R-02-06-15)");
        (response.Data.EffectiveFrom, response.Data.EffectiveTo).Should().Be((new DateTime(2026, 12, 5), (DateTime?)new DateTime(2026, 12, 5)));
    }

    [Fact]
    public async Task Dong_DaDong_ErrState_KhongGhi_KhongSuKien_KhongLuu_KhachSanKhac403_KhongTonTai()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var closed = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 10), new DateTime(2026, 11, 15), new DateTime(2026, 11, 16));
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var foreignRoom = _rig.Base.SeedRoom(2, zone, floor, type, "201");
        var foreign = _rig.SeedBlock(2, foreignRoom, 0, Today, Today);

        var request = _rig.Request(RoomBlockRig.Dept1);
        var again = await request.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = closed });
        (again.Status, again.Message).Should().Be((false, "Khoá này đã được đóng"));
        _rig.Base.Rows($"SELECT ActualEndDate, UpdatedUser FROM \"RoomBlock\" WHERE Id = {closed}").Should().Equal(["2026-11-16 00:00:00|"], "không ghi lại");
        request.Events.Events.Should().BeEmpty();
        _rig.RequestCount().Should().Be(0, "lệnh Đóng không mang RequestId");

        var cross = _rig.Request(RoomBlockRig.Dept1);
        (await cross.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = foreign })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("khoá của khách sạn khác ⇒ 403");
        var crossExtend = _rig.Request(RoomBlockRig.Dept1);
        (await crossExtend.Service.ExtendRoomBlock(Extend(foreign, new DateTime(2026, 12, 1), "REQ-X"))).Status.Should().BeFalse();
        crossExtend.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.Base.Count($"SELECT COUNT(*) FROM \"RoomBlock\" WHERE Id = {foreign} AND ActualEndDate IS NULL").Should().Be(1, "khoá khách sạn khác không bị đụng");

        var missing = await _rig.Request(RoomBlockRig.Dept1).Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = 99999 });
        (missing.Status, missing.Message).Should().Be((false, "Dữ liệu không tồn tại"));
    }


    [Fact]
    public async Task Dong_HaiNguoiMoKhoaCungLuc_NguoiSauNhanErrState_ChiMotNhatKyVaKhongGhiDe()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var id = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        // Người thứ nhất đóng khoá NGAY SAU khi người thứ hai nạp khoá (còn mở) và TRƯỚC khi người thứ hai vào giao dịch ghi.
        var time = new Mock<ITimeSystemRepository>();
        time.Setup(x => x.GetBusinessDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            _rig.Base.Execute($"UPDATE \"RoomBlock\" SET ActualEndDate = '2026-11-23 00:00:00', UpdatedDate = '2026-11-23 08:00:00', UpdatedUser = 99 WHERE Id = {id}");
            return (DateTime?)Today;
        });

        var request = _rig.Request(RoomBlockRig.Dept1, timeSystem: time.Object);
        var response = await request.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = id });

        (response.Status, response.Message).Should().Be((false, "Khoá này đã được đóng"), "đọc lại ActualEndDate TRONG giao dịch ⇒ người sau nhận ERR-STATE" + request.Errors);
        _rig.Base.Rows($"SELECT ActualEndDate, UpdatedUser FROM \"RoomBlock\" WHERE Id = {id}").Should().Equal(["2026-11-23 00:00:00|99"], "không ghi đè người đóng trước");
        request.Events.Events.Should().BeEmpty("chỉ MỘT EV-21 «đóng» (của người đóng trước, ngoài request này)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CloseRoomBlock:%'").Should().Be(0, "người sau không ghi dòng nhật ký nào");
    }

    [Fact]
    public async Task Dong_KhoaBiXoaGiuaLucNapVaLuu_BaoKhongTonTai_KhongNemLoi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var id = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var time = new Mock<ITimeSystemRepository>();
        time.Setup(x => x.GetBusinessDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            _rig.Base.Execute($"DELETE FROM \"RoomBlock\" WHERE Id = {id}");
            return (DateTime?)Today;
        });

        var request = _rig.Request(RoomBlockRig.Dept1, timeSystem: time.Object);
        var response = await request.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = id });

        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"), request.Errors);
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task GiaHan_ChiMucDuyNhatVoDongThoi_SauKhiDocLai_ErrState_LuuErrState_KhongGhiGi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        // Khe còn lại SAU lần đọc lại đầu giao dịch (ca «đóng giữa chừng» do ReloadEntityAsync bắt — xem ca bên dưới): ngay trước lần ghi nhật ký đầu của giao dịch,
        // người khác gia hạn xong — đóng khoá cũ và ghi khoá mới cùng loại ⇒ khoá mới của request này vỡ chỉ mục duy nhất. (Điều kiện dùng làm MÓC: chạy việc của «người khác» rồi trả false — không ném.)
        var raced = false;
        var request = _rig.Request(RoomBlockRig.Dept1, wrapLog: inner => new ThrowingLogService(inner, action =>
        {
            if (!raced && action.StartsWith("ExtendRoomBlock:", StringComparison.Ordinal))
            {
                raced = true;
                _rig.Base.Execute($"UPDATE \"RoomBlock\" SET ActualEndDate = '2026-11-23 00:00:00' WHERE Id = {oldId}");
                _rig.SeedBlock(1, room, 0, Today, new DateTime(2026, 11, 28), reason: "Gia han song song");
            }

            return false;
        }));
        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-RACE"));

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, "Phòng đã có khoá loại này đang hiệu lực", "ERR-STATE"), "vỡ chỉ mục duy nhất khi gia hạn ⇒ ERR-STATE, không phải lỗi hệ thống" + request.Errors);
        _rig.BlockCount(room).Should().Be(1, "giao dịch huỷ: móc chạy CÙNG kết nối nên việc của «người khác» cũng bị hoàn lại — khoá cũ vẫn là khoá duy nhất, không khoá nào được ghi thêm");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-RACE|ERR-STATE"]);
        request.Events.Events.Should().BeEmpty();
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ExtendRoomBlock:%'").Should().Be(0, "giao dịch huỷ không để lại nhật ký");
    }

    [Fact]
    public async Task GiaHan_KhoaCuBiXoaGiuaLucNapVaLuu_BaoKhongTonTai_KhongGhiKhoaMoi_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        _rig.BeforeNextTransaction = () => _rig.Base.Execute($"DELETE FROM \"RoomBlock\" WHERE Id = {oldId}");   // xoá GIỮA lúc nạp và lúc vào giao dịch (cổng GATE-08 nay chạy TRONG giao dịch ghi)

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-DEL"));

        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"), request.Errors);
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L), "không ghi khoá mới, không lưu RequestId");
        request.Events.Events.Should().BeEmpty();
    }


    [Fact]
    public async Task GiaHan_NguoiKhacDongKhoaCuGiuaLucNapVaGiaoDich_ErrState_KhongGhiDe_KhongKhoaMoi_DungMotSuKienDong()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var other = _rig.Request(RoomBlockRig.Dept1);   // người A: «Mở khoá» xong GIỮA lúc người B nạp khoá và lúc B vào giao dịch ghi — chỉ ĐÓNG, KHÔNG chèn khoá mở nào (khác ca vỡ chỉ mục duy nhất)
        _rig.BeforeNextTransaction = () =>   // GIỮA lúc nạp và lúc vào giao dịch ghi (cổng GATE-08 nay chạy TRONG giao dịch)
        {
            var closed = Task.Run(() => other.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = oldId })).GetAwaiter().GetResult();
            closed.Status.Should().BeTrue(closed.Message);
        };

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-LATE"));

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, "Khoá này đã được đóng", "ERR-STATE"), request.Errors);
        _rig.Base.Rows($"SELECT Id, ActualEndDate, UpdatedUser FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|2026-11-23 00:00:00|{RoomBlockRig.ActorId}"], "không ghi khoá mới; khoá cũ giữ nguyên bản ghi của người đóng trước");
        request.Events.Events.Should().BeEmpty("người B không phát EV-21");
        other.Events.Events.Should().ContainSingle().Which.ChangeType.Should().Be("DONG", "toàn bộ chỉ có MỘT EV-21 «đóng» (của người A)");
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["REQ-LATE|ERR-STATE|ALREADY_CLOSED"], "ERR-STATE lưu theo RequestId như các ERR-STATE khác");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ExtendRoomBlock:%'").Should().Be(0);
    }

    [Fact]
    public async Task GiaHan_VaDong_DungDtoLoiSauKhiLuu_Rollback_KhongConSuKienDaPhat()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));

        var extend = _rig.Request(RoomBlockRig.Dept1, userMapping: new ThrowingUserMappingService());
        (await extend.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-X"))).Status.Should().BeFalse();
        extend.Events.Events.Should().BeEmpty("ToDto lỗi sau lần lưu ⇒ rollback; EV-21 phát CUỐI giao dịch nên không còn sự kiện «đã phát»");
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((1L, 0L));
        _rig.Base.Rows($"SELECT ActualEndDate FROM \"RoomBlock\" WHERE Id = {oldId}").Should().Equal([""], "khoá cũ vẫn mở");

        var close = _rig.Request(RoomBlockRig.Dept1, userMapping: new ThrowingUserMappingService());
        (await close.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = oldId })).Status.Should().BeFalse();
        close.Events.Events.Should().BeEmpty();
        _rig.Base.Rows($"SELECT ActualEndDate FROM \"RoomBlock\" WHERE Id = {oldId}").Should().Equal([""]);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ExtendRoomBlock:%' OR Action LIKE 'CloseRoomBlock:%'").Should().Be(0);
    }
}
