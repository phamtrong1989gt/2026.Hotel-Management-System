using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// CHỐNG GỬI TRÙNG <c>RequestId</c> + <c>CommandRequest</c> qua lớp dùng chung <c>CommandRequestGuard</c> (R-10-09-15, DC-08): đã Thành công ⇒ <c>ERR-DUP</c> trả kết quả cũ (Status true, <c>IsDuplicate</c>), KHÔNG ghi lần hai;
/// tra <c>RequestId</c> TRƯỚC khi so <c>ExpectedUpdatedDate</c>; CHỈ lưu <c>OK</c> / <c>ERR-STATE</c>; <c>ResultJson</c> KHÔNG chứa dữ liệu cá nhân (phát lại thì dựng lại); phạm vi theo <c>HotelId</c>; hai lệnh đồng thời cùng <c>RequestId</c> ⇒ bên thua phát lại kết quả bên thắng.
/// </summary>
public sealed class ShiftDefinitionIdempotencyTests : IDisposable
{
    private static readonly DateTime Seeded = new(2026, 1, 1);

    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static CreateShiftDefinitionCommand Create(string requestId, string name = "Ca sang") => new() { Name = name, StartTime = "06:00", EndTime = "14:00", RequestId = requestId };

    [Fact]
    public async Task Them_RequestIdDaThanhCong_ErrDup_TraKetQuaCu_KhongGhiLanHai()
    {
        var first = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-1"));
        first.Status.Should().BeTrue(first.Message);

        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var again = await request.Service.CreateShiftDefinition(Create("REQ-1", "Ca khac han"));

        again.Status.Should().BeTrue(again.Message + request.Errors);
        (again.Data!.IsDuplicate, again.Data.ResultCode).Should().Be((true, "ERR-DUP"));
        again.Data.Item!.Id.Should().Be(first.Data!.Item!.Id, "trả đúng kết quả lần đầu");
        again.Data.Item.Name.Should().Be("Ca sang", "không phải nội dung lần gửi lại");
        _rig.DefinitionCount().Should().Be(1, "không ghi lần hai");
        _rig.RequestCount().Should().Be(1);
        _rig.LogLines(first.Data.Item.Id).Should().HaveCount(1, "không thêm nhật ký khi phát lại");
    }

    [Fact]
    public async Task Sua_RequestIdDaThanhCong_TraKetQuaCu_DuMocExpectedDaCu_TraRequestIdTruocKhiSoMoc()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        var command = new EditShiftDefinitionCommand { Id = id, Name = "Ca Moi", StartTime = "06:00", EndTime = "14:00", Order = 1, ExpectedUpdatedDate = Seeded, RequestId = "REQ-E" };
        var first = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(command);
        first.Status.Should().BeTrue(first.Message);

        // Gửi lại ĐÚNG lệnh cũ: mốc Expected nay đã CŨ (UpdatedDate đã đổi) — nếu so mốc trước sẽ ra ERR-STATE; tra RequestId trước ⇒ ERR-DUP (R-10-09-15).
        var again = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(command);

        (again.Status, again.Data!.IsDuplicate, again.Data.ResultCode).Should().Be((true, true, "ERR-DUP"));
        again.Data.Item!.Name.Should().Be("Ca Moi");
        _rig.LogLines(id).Should().HaveCount(1, "một dòng cho một trường đổi; không ghi lần hai");
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task NgungDungVaDungLai_RequestIdDaThanhCong_ErrDup_KhongDoiLai()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        var off = new SetShiftDefinitionActiveCommand { Id = id, ExpectedUpdatedDate = Seeded, RequestId = "REQ-OFF" };
        var first = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(off);
        first.Status.Should().BeTrue(first.Message);

        var again = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(off);

        (again.Status, again.Data!.IsDuplicate, again.Data.ResultCode).Should().Be((true, true, "ERR-DUP"), "bấm đúp Ngừng dùng không báo «đã ngừng»");
        _rig.LogLines(id).Should().HaveCount(1);
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task TuChoiKhacKhongLuuRequestId_BamLaiCungRequestIdSauKhiSuaVanChay()
    {
        var bad = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-1", "   "));
        bad.Status.Should().BeFalse();
        _rig.RequestCount().Should().Be(0);

        var fixedUp = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-1", "Ca sang"));

        fixedUp.Status.Should().BeTrue(fixedUp.Message);
        fixedUp.Data!.IsDuplicate.Should().BeFalse("lần trước KHÔNG được lưu ⇒ lần này chạy thật");
        _rig.DefinitionCount().Should().Be(1);
    }

    [Fact]
    public async Task ResultJson_KhongChuaDuLieuCaNhan_PhatLaiThiDungLaiNguoiTao()
    {
        var first = await _rig.Request(ShiftDefinitionRig.Dept1, userMapping: new NamedShiftUserMappingService()).Service.CreateShiftDefinition(Create("REQ-P"));
        first.Data!.Item!.CreatedUserObject!.DisplayName.Should().Be(NamedShiftUserMappingService.DisplayName, "người dùng thấy tên người tạo ở kết quả lần đầu");

        var stored = _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\" WHERE RequestId = 'REQ-P'").Single();
        stored.Should().NotContain(NamedShiftUserMappingService.DisplayName).And.NotContain(NamedShiftUserMappingService.Avatar,
            "ResultJson CHỈ Id + trường nghiệp vụ — không tên / ảnh đại diện (R-10-09-15)");
        stored.Should().Contain("Ca sang", "vẫn có trường nghiệp vụ");

        var replay = await _rig.Request(ShiftDefinitionRig.Dept1, userMapping: new NamedShiftUserMappingService()).Service.CreateShiftDefinition(Create("REQ-P"));
        replay.Data!.IsDuplicate.Should().BeTrue();
        replay.Data.Item!.CreatedUserObject!.DisplayName.Should().Be(NamedShiftUserMappingService.DisplayName, "phát lại ERR-DUP DỰNG LẠI người tạo từ Id");
    }

    [Fact]
    public async Task RequestId_PhamViTheoKhachSan_CungMaOHaiKhachSanKhongDungNhau()
    {
        var one = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-SAME", "Ca A"));
        var two = await _rig.Request(ShiftDefinitionRig.Dept2).Service.CreateShiftDefinition(Create("REQ-SAME", "Ca B"));

        (one.Status, two.Status, two.Data!.IsDuplicate).Should().Be((true, true, false), "RequestId theo (HotelId, RequestId) — khách sạn 2 không bị coi là gửi trùng");
        _rig.Base.Rows("SELECT HotelId, RequestId FROM \"CommandRequest\" ORDER BY HotelId").Should().Equal(["1|REQ-SAME", "2|REQ-SAME"]);
    }

    [Fact]
    public async Task RequestIdThieuHoacQuaDai_TuChoi_KhongGhi_KhongLuu()
    {
        var empty = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("   "));
        var tooLong = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create(new string('r', 65)));
        var max = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create(new string('r', 64)));

        (empty.Status, empty.Message, empty.Field).Should().Be((false, "Mã yêu cầu không được để trống", "RequestId"));
        (tooLong.Status, tooLong.Message, tooLong.Field).Should().Be((false, "Mã yêu cầu tối đa 64 ký tự", "RequestId"));
        max.Status.Should().BeTrue(max.Message + " — đúng 64 ký tự vẫn hợp lệ");
        _rig.DefinitionCount().Should().Be(1);
    }

    [Fact]
    public async Task HaiLenhDongThoiCungRequestId_BenThuaBatChiMucDuyNhat_PhatLaiKetQuaBenThang_KhongGhiHaiCa()
    {
        // Bên thua đã qua bước tra RequestId (chưa có) thì «bên thắng» commit CommandRequest(OK) cùng RequestId giữa lúc bên thua đang ghi ⇒
        // INSERT CommandRequest của bên thua vỡ khoá chính (HotelId, RequestId) ⇒ IsUniqueViolation ⇒ giao dịch huỷ ⇒ tra lại ⇒ phát lại kết quả bên thắng.
        var winnerJson = """{"item":{"id":777,"name":"Ca cua ben thang","startTime":"06:00","endTime":"14:00","isActive":true,"order":1,"isOvernight":false,"usedCount":0,"createdUser":7,"updatedDate":"2026-01-01T00:00:00"},"isDuplicate":false,"resultCode":"OK"}""";
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () =>
            _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "REQ-RACE"), ("ResultCode", "OK"), ("ResultJson", winnerJson), ("CreatedDate", "2026-01-01 00:00:00")));

        var loser = await request.Service.CreateShiftDefinition(Create("REQ-RACE", "Ca cua ben thua"));

        loser.Status.Should().BeTrue(loser.Message + request.Errors);
        (loser.Data!.IsDuplicate, loser.Data.ResultCode, loser.Data.Item!.Id, loser.Data.Item.Name).Should().Be((true, "ERR-DUP", 777, "Ca cua ben thang"));
        _rig.DefinitionCount().Should().Be(0, "bên thua huỷ giao dịch — không ghi ca");
        _rig.RequestCount().Should().Be(1, "chỉ còn dòng của bên thắng");
    }
}
