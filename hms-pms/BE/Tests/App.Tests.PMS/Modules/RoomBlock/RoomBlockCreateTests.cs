using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// HÀNH VI khoá phòng K78 (F-02-06; R-02-06-1…5, 9…11, 13, 14, 24, 25, 27): ghi khoá (HotelId sao từ phòng, bỏ khoảng trắng lý do, ngày 00:00, người tạo), nhật ký «CreateRoomBlock» + EV-21 «đặt» + <c>CommandRequest</c> OK; khoá cùng loại đang hiệu lực ⇒ <c>ERR-STATE</c>
/// (kể cả khi chỉ mục duy nhất vỡ đồng thời); <c>RequestId</c> đã Thành công ⇒ <c>ERR-DUP</c> trả kết quả cũ, không ghi lần hai; CHỈ lưu Thành công / <c>ERR-STATE</c>; luật ngày; cổng GATE-08 (Chặn / null / ném lỗi ⇒ không ghi; Cảnh báo ⇒ vẫn ghi + danh sách); cô lập khách sạn (403).
/// </summary>
public sealed class RoomBlockCreateTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;
    private static readonly DateTime Plus2 = new(2026, 11, 25);

    private readonly RoomBlockRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static CreateRoomBlockCommand Cmd(int room, string requestId, ERoomBlockType? type = ERoomBlockType.OutOfOrder, DateTime? start = null, DateTime? planned = null, string reason = "Hong dieu hoa")
        => new() { RoomId = room, Type = type, Reason = reason, StartDate = start ?? Today, PlannedEndDate = planned ?? (type == ERoomBlockType.OutOfOrder ? Plus2 : null), RequestId = requestId };

    [Fact]
    public async Task Khoa_GhiDungKhoa_HotelIdSaoTuPhong_NhatKy_SuKienDat_CommandRequestOk()
    {
        var room = _rig.SeedRoom(1, "A", "101");

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1", reason: "  Hong dieu hoa  "));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data!.Block!.Id;
        (response.Data.ResultCode, response.Data.IsDuplicate).Should().Be(("OK", false));
        response.Data.Warnings.Should().BeEmpty();
        _rig.Base.Rows($"SELECT HotelId, RoomId, Type, Reason, StartDate, PlannedEndDate, ActualEndDate, CreatedUser FROM \"RoomBlock\" WHERE Id = {id}")
            .Should().Equal([$"1|{room}|0|Hong dieu hoa|2026-11-23 00:00:00|2026-11-25 00:00:00||{RoomBlockRig.ActorId}"], "HotelId sao từ phòng; lý do bỏ khoảng trắng; ngày 00:00; người tạo (R-02-06-1 / 3 / 27)");
        (response.Data.Block.Type, response.Data.Block.State, response.Data.Block.EffectiveFrom, response.Data.Block.EffectiveTo, response.Data.Block.IsOverdue)
            .Should().Be((ERoomBlockType.OutOfOrder, ERoomBlockState.Open, Today, Plus2.AddDays(1), false));
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%' AND ObjectId = '{id}'").Should().Be(1, "nhật ký quy trình CreateRoomBlock (K78) cùng giao dịch");
        request.Events.Events.Should().ContainSingle().Which.Should().Match<RoomBlockChangedEvent>(e => e.ChangeType == "DAT" && e.BlockId == id && e.RoomId == room && e.HotelId == 1 && e.PlannedEndDate == Plus2 && e.ActualEndDate == null && e.PreviousBlockId == null);
        _rig.Base.Rows("SELECT HotelId, RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["1|REQ-1|OK|"], "chỉ lưu kết quả Thành công (R-02-06-11)");
    }

    [Fact]
    public async Task Khoa_OutOfService_KhongNgayCuoi_HaiLoaiCungTonTai_KhoaChuaBatDauNhapDuoc()
    {
        var room = _rig.SeedRoom(1, "A", "101");

        var longTerm = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-S", ERoomBlockType.OutOfService, start: new DateTime(2026, 12, 1)));
        longTerm.Status.Should().BeTrue(longTerm.Message);
        (longTerm.Data!.Block!.PlannedEndDate, longTerm.Data.Block.EffectiveTo).Should().Be(((DateTime?)null, (DateTime?)null), "OutOfService không biết ngày cuối ⇒ hiệu lực tới khi đóng");
        var temporary = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-O"));
        temporary.Status.Should().BeTrue(temporary.Message + " — hai khoá KHÁC Type cùng tồn tại được (R-02-06-9)");
        _rig.BlockCount(room).Should().Be(2);
    }

    [Fact]
    public async Task Khoa_CungLoaiDangHieuLuc_ErrState_LuuTheoRequestId_GuiLaiTraDungCauCu()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SeedBlock(1, room, 0, Today, Plus2);

        var request = _rig.Request(RoomBlockRig.Dept1);
        var rejected = await request.Service.CreateRoomBlock(Cmd(room, "REQ-DUP-TYPE"));

        (rejected.Status, rejected.Message, rejected.Data!.ResultCode).Should().Be((false, "Phòng đã có khoá loại này đang hiệu lực", "ERR-STATE"));
        _rig.BlockCount(room).Should().Be(1, "không ghi khoá thứ hai cùng loại");
        request.Events.Events.Should().BeEmpty();
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["REQ-DUP-TYPE|ERR-STATE|OPEN_EXISTS"], "ERR-STATE được LƯU theo RequestId (R-02-06-11)");

        // gửi lại cùng RequestId: trả đúng câu cũ, không thêm dòng CommandRequest
        var again = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-DUP-TYPE"));
        (again.Status, again.Message, again.Data!.ResultCode).Should().Be((false, "Phòng đã có khoá loại này đang hiệu lực", "ERR-STATE"));
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task Khoa_ChiMucDuyNhatVoDongThoi_ErrState_KhongGhiKhoaThuHai_LuuErrState()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        // Giữa bước «kiểm khoá cùng loại» và bước GHI (NGAY TRƯỚC giao dịch ghi — cổng GATE-08 nay chạy TRONG giao dịch), một request khác chèn khoá cùng loại: chỉ mục UX_RoomBlock_RoomId_Type_Open là chốt cuối.
        _rig.BeforeNextTransaction = () => _rig.SeedBlock(1, room, 0, Today, Plus2, reason: "Khoa song song");

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-RACE"));

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, "Phòng đã có khoá loại này đang hiệu lực", "ERR-STATE"), "vỡ chỉ mục duy nhất ⇒ ERR-STATE, không phải lỗi hệ thống" + request.Errors);
        _rig.Base.Rows($"SELECT Reason FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal(["Khoa song song"], "chỉ còn khoá của request thắng");
        request.Events.Events.Should().BeEmpty("không phát EV-21 khi bị chặn");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-RACE|ERR-STATE"]);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%'").Should().Be(0, "giao dịch huỷ không để lại nhật ký");
    }

    [Fact]
    public async Task Khoa_RequestIdDaThanhCong_TraKetQuaCu_ErrDup_KhongGhiLanHai_KhongPhatSuKien()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var first = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-1"));
        first.Status.Should().BeTrue(first.Message);

        var second = _rig.Request(RoomBlockRig.Dept1);
        var again = await second.Service.CreateRoomBlock(Cmd(room, "REQ-1", reason: "Bam dup"));

        again.Status.Should().BeTrue("bấm đúp không hiện lỗi cho người dùng");
        (again.Data!.IsDuplicate, again.Data.ResultCode, again.Data.Block!.Id, again.Data.Block.Reason).Should().Be((true, "ERR-DUP", first.Data!.Block!.Id, "Hong dieu hoa"), "trả đúng kết quả LẦN ĐẦU");
        _rig.BlockCount(room).Should().Be(1, "không ghi lần hai");
        second.Events.Events.Should().BeEmpty("không phát EV-21 lần hai");
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task Khoa_TuChoiKhacKhongLuuRequestId_BamLaiCungRequestIdVanChay()
    {
        var room = _rig.SeedRoom(1, "A", "101");

        var early = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-RETRY", start: Today.AddDays(-1)));
        (early.Status, early.Field, early.Message).Should().Be((false, "StartDate", "Ngày bắt đầu không được trước ngày hệ thống"));
        var blocked = await _rig.Request(RoomBlockRig.Dept1, ScriptedBlockGate.Always(ERoomGateVerdict.Blocked, "Phòng 101 đang In-house")).Service.CreateRoomBlock(Cmd(room, "REQ-RETRY"));
        (blocked.Status, blocked.Message).Should().Be((false, "Phòng 101 đang In-house"));
        _rig.RequestCount().Should().Be(0, "chỉ lưu Thành công và ERR-STATE — mọi từ chối khác KHÔNG lưu (R-02-06-11)");

        var retry = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(room, "REQ-RETRY"));
        retry.Status.Should().BeTrue(retry.Message);
        (retry.Data!.IsDuplicate, _rig.BlockCount(room), _rig.RequestCount()).Should().Be((false, 1L, 1L), "bấm lại cùng RequestId sau từ chối thường vẫn CHẠY");
    }

    [Theory]
    [InlineData(null, "x", "2026-11-23", null, "Type", "Loại khoá không được để trống")]
    [InlineData(0, "  ", "2026-11-23", "2026-11-25", "Reason", "Lý do không được để trống")]
    [InlineData(0, "x", "2026-11-22", "2026-11-25", "StartDate", "Ngày bắt đầu không được trước ngày hệ thống")]
    [InlineData(0, "x", "2026-11-23", null, "PlannedEndDate", "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService")]
    [InlineData(0, "x", "2026-11-25", "2026-11-24", "PlannedEndDate", "Ngày cuối khoá dự kiến không được trước ngày bắt đầu")]
    [InlineData(1, "x", "2026-11-23", "2026-11-25", "PlannedEndDate", "Khoá dài hạn không có ngày cuối khoá dự kiến")]
    public async Task Khoa_LuatNgayVaLoai_TuChoiVoiThongDiepF0206_KhongGhi_KhongLuu(int? type, string reason, string start, string? planned, string field, string message)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var command = new CreateRoomBlockCommand
        {
            RoomId = room,
            Type = type is { } t ? (ERoomBlockType)t : null,
            Reason = reason,
            StartDate = DateTime.Parse(start),
            PlannedEndDate = planned is null ? null : DateTime.Parse(planned),
            RequestId = "REQ-BAD",
        };

        var request = _rig.Request(RoomBlockRig.Dept1);
        var response = await request.Service.CreateRoomBlock(command);

        (response.Status, response.Field, response.Message).Should().Be((false, field, message));
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L));
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task Khoa_ChuaCoNgayHeThong_BaoLoi_KhongGhi()
    {
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var other = _rig.Base.SeedRoom(2, zone, floor, type, "201");   // khách sạn 2 KHÔNG có dòng TimeSystem

        var response = await _rig.Request(RoomBlockRig.Dept2).Service.CreateRoomBlock(Cmd(other, "REQ-ND"));

        (response.Status, response.Message).Should().Be((false, "Khách sạn chưa có ngày hệ thống"));
        _rig.BlockCount(other).Should().Be(0);
    }

    [Fact]
    public async Task Khoa_CongChan_CongNull_CongNemLoi_KhongGhi_KhongLuu_KhongSuKien_CongCanhBaoVanGhiVaTraDanhSach()
    {
        var room = _rig.SeedRoom(1, "A", "101");

        var cases = new (string Name, ScriptedBlockGate Gate, string Expected)[]
        {
            ("Chặn", ScriptedBlockGate.Always(ERoomGateVerdict.Blocked, "Phòng 101 đang In-house, khách trả ngày 25"), "Phòng 101 đang In-house, khách trả ngày 25"),
            ("null", new((_, _, _) => null), "Không kiểm tra được phòng này; hãy thử lại"),
            ("ném lỗi", new((_, _, _) => throw new InvalidOperationException("MOD-06 timeout")), "Không kiểm tra được phòng này; hãy thử lại"),
        };
        foreach (var (name, gate, expected) in cases)
        {
            var request = _rig.Request(RoomBlockRig.Dept1, gate);
            var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-GATE-" + name));
            (response.Status, response.Message).Should().Be((false, expected), name);
            request.Events.Events.Should().BeEmpty(name);
            var call = gate.Calls.Should().ContainSingle(name).Subject;
            (call.RoomIds.SequenceEqual([room]), call.Start, call.End).Should().Be((true, Today, (DateTime?)Plus2), name);
        }

        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L), "cổng Chặn / hỏng ⇒ KHÔNG ghi khoá, KHÔNG lưu RequestId");

        var warn = ScriptedBlockGate.Always(ERoomGateVerdict.Warning, "Khách trả ngày 24",
            new RoomBlockOrderWarning("BK-0001", new DateTime(2026, 11, 24), new DateTime(2026, 11, 26)), new RoomBlockOrderWarning("BK-0002", Plus2, Plus2, IsDeparting: true));
        var warned = _rig.Request(RoomBlockRig.Dept1, warn);
        var ok = await warned.Service.CreateRoomBlock(Cmd(room, "REQ-WARN"));

        ok.Status.Should().BeTrue(ok.Message + warned.Errors);
        ok.Data!.Warnings.Select(w => (w.ReservationCode, w.FromDate, w.ToDate, w.Message)).Should().Equal(
            [("BK-0001", (DateTime?)new DateTime(2026, 11, 24), (DateTime?)new DateTime(2026, 11, 26), "Khách trả ngày 24"), ("BK-0002", (DateTime?)Plus2, (DateTime?)Plus2, "Khách trả ngày 24")],
            "Cảnh báo ⇒ VẪN ghi khoá, trả từng đơn (hộp M5)");
        ok.Data.Warnings.Select(w => w.IsDeparting).Should().Equal([false, true], "hộp M5 cần phân biệt đơn trùng với khách sắp trả phòng");
        _rig.BlockCount(room).Should().Be(1);
        warned.Events.Events.Should().ContainSingle();
    }

    [Fact]
    public async Task Khoa_PhongKhachSanKhac_403_PhongKhongTonTai_LoiDuoiOPhong()
    {
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var foreign = _rig.Base.SeedRoom(2, zone, floor, type, "201");
        var mine = _rig.SeedRoom(1, "A", "101");

        var cross = _rig.Request(RoomBlockRig.Dept1);
        (await cross.Service.CreateRoomBlock(Cmd(foreign, "REQ-X"))).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("gọi thẳng phòng khách sạn khác ⇒ 403 (R-02-06-1)");
        _rig.BlockCount(foreign).Should().Be(0);
        _rig.RequestCount().Should().Be(0);

        var missing = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(mine + 9999, "REQ-Y"));
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "RoomId", "Dữ liệu không tồn tại"));

        var noRequestId = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(mine, " "));
        (noRequestId.Status, noRequestId.Field).Should().Be((false, "RequestId"));
    }


    [Fact]
    public async Task Khoa_ResultJsonKhongLuuDuLieuCaNhan_PhatLaiErrDupDungLaiNguoiTao()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var users = new NamedUserMappingService();

        var first = await _rig.Request(RoomBlockRig.Dept1, userMapping: users).Service.CreateRoomBlock(Cmd(room, "REQ-1"));
        first.Status.Should().BeTrue(first.Message);
        first.Data!.Block!.CreatedUserObject!.DisplayName.Should().Be(NamedUserMappingService.DisplayName, "người dùng thấy tên người tạo ở lần đầu");

        var json = _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\"").Single();
        json.Should().NotContain(NamedUserMappingService.DisplayName).And.NotContain(NamedUserMappingService.Avatar, "bảng nền tảng không giữ tên / ảnh đại diện");
        json.Should().Contain($"\"Id\":{first.Data.Block.Id}").And.Contain("\"CreatedUserObject\":null");

        var again = await _rig.Request(RoomBlockRig.Dept1, userMapping: users).Service.CreateRoomBlock(Cmd(room, "REQ-1", reason: "Bam dup"));
        (again.Status, again.Data!.IsDuplicate, again.Data.ResultCode, again.Data.Block!.Id, again.Data.Block.Reason).Should().Be((true, true, "ERR-DUP", first.Data.Block.Id, "Hong dieu hoa"));
        (again.Data.Block.CreatedUserObject!.DisplayName, again.Data.Block.CreatedUserObject.Avatar).Should().Be((NamedUserMappingService.DisplayName, NamedUserMappingService.Avatar), "phát lại ERR-DUP DỰNG LẠI người tạo");
    }

    [Fact]
    public async Task Khoa_CommandRequestTachTheoKhachSan_CungRequestIdOKhachSanKhacKhongPhatLaiKetQuaKhachSanKia()
    {
        var mine = _rig.SeedRoom(1, "A", "101");
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var other = _rig.Base.SeedRoom(2, zone, floor, type, "201");
        _rig.SeedSystemDate(2, Today);

        var first = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(mine, "SAME-ID"));
        first.Status.Should().BeTrue(first.Message);
        var second = await _rig.Request(RoomBlockRig.Dept2).Service.CreateRoomBlock(Cmd(other, "SAME-ID"));

        second.Status.Should().BeTrue(second.Message);
        (second.Data!.IsDuplicate, second.Data.Block!.RoomId).Should().Be((false, other), "cùng RequestId ở khách sạn KHÁC ⇒ KHÔNG phát lại kết quả của khách sạn kia");
        (_rig.BlockCount(mine), _rig.BlockCount(other)).Should().Be((1L, 1L));
        _rig.Base.Rows("SELECT HotelId, RequestId, ResultCode FROM \"CommandRequest\" ORDER BY HotelId").Should().Equal("1|SAME-ID|OK", "2|SAME-ID|OK");

        var again1 = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Cmd(mine, "SAME-ID"));
        var again2 = await _rig.Request(RoomBlockRig.Dept2).Service.CreateRoomBlock(Cmd(other, "SAME-ID"));
        (again1.Data!.IsDuplicate, again1.Data.Block!.Id).Should().Be((true, first.Data!.Block!.Id));
        (again2.Data!.IsDuplicate, again2.Data.Block!.Id).Should().Be((true, second.Data.Block.Id), "mỗi khách sạn phát lại kết quả CỦA CHÍNH NÓ");
    }


    [Fact]
    public async Task Khoa_DungDtoHoacLuuCommandRequestLoiSauKhiLuu_Rollback_KhongConSuKienDaPhat()
    {
        var room = _rig.SeedRoom(1, "A", "101");

        var toDto = _rig.Request(RoomBlockRig.Dept1, userMapping: new ThrowingUserMappingService());
        (await toDto.Service.CreateRoomBlock(Cmd(room, "REQ-A"))).Status.Should().BeFalse();
        toDto.Events.Events.Should().BeEmpty("ToDto lỗi ⇒ rollback; EV-21 phát CUỐI giao dịch (R-02-06-24)");
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L));

        // Lưu CommandRequest lỗi: lần gửi song song chèn cùng RequestId giữa bước tra và bước ghi ⇒ vỡ khoá chính ở bước Store (SAU khi khoá đã lưu trong giao dịch).
        var gate = new ScriptedBlockGate((_, _, _) =>
        {
            _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "REQ-B"), ("ResultCode", "OK"), ("ResultJson", "{}"), ("CreatedDate", "2026-11-23 00:00:00"));
            return RoomBlockGateResult.AllValid();
        });
        var store = _rig.Request(RoomBlockRig.Dept1, gate);
        await store.Service.CreateRoomBlock(Cmd(room, "REQ-B"));
        store.Events.Events.Should().BeEmpty("Store lỗi ⇒ rollback; không còn sự kiện «đã phát»");
        _rig.BlockCount(room).Should().Be(0, "khoá bị huỷ cùng giao dịch");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%'").Should().Be(0);
    }
}
