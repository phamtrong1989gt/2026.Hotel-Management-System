using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Hai lần gửi CÙNG <c>RequestId</c> chạy SONG SONG (R-02-06-11; dev 2026-12-31): lần sau đã tra <c>RequestId</c> khi lần đầu CHƯA ghi xong nên không thấy kết quả cũ, rồi gặp khoá do chính lần đầu ghi.
/// Lần sau phải nhận kết quả của lần đầu (<c>ERR-DUP</c>, coi là Thành công) — không báo <c>ERR-STATE</c>, không ghi lần hai, không phát EV-21 lần hai. Người KHÁC khoá trước (mã khác) thì vẫn <c>ERR-STATE</c>.
/// </summary>
public sealed class RoomBlockParallelRequestTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;
    private static readonly DateTime Plus2 = new(2026, 11, 25);
    private static readonly DateTime NewEnd = new(2026, 11, 30);

    private readonly RoomBlockRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    /// <summary>Thời điểm lần gửi đầu ghi xong, so với các bước của lần gửi sau.</summary>
    public enum FirstCommits
    {
        /// <summary>Ngay sau khi lần sau tra <c>RequestId</c> — trước bước kiểm khoá cùng loại / nạp khoá cũ.</summary>
        AfterLookup,

        /// <summary>Ngay trước giao dịch ghi của lần sau — sau bước kiểm.</summary>
        BeforeTransaction,
    }

    private void When(FirstCommits moment, Action first)
    {
        if (moment == FirstCommits.AfterLookup)
            _rig.AfterNextLookup = first;
        else
            _rig.BeforeNextTransaction = first;
    }

    private static CreateRoomBlockCommand Create(int room, string requestId, string reason = "Hong dieu hoa")
        => new() { RoomId = room, Type = ERoomBlockType.OutOfOrder, Reason = reason, StartDate = Today, PlannedEndDate = Plus2, RequestId = requestId };

    private static ExtendRoomBlockCommand Extend(int id, string requestId, string reason = "Cho linh kien")
        => new() { Id = id, Reason = reason, NewPlannedEndDate = NewEnd, RequestId = requestId };

    [Theory]
    [InlineData(FirstCommits.AfterLookup)]
    [InlineData(FirstCommits.BeforeTransaction)]
    public async Task Khoa_HaiLanGuiCungMaSongSong_LanSauNhanKetQuaLanDau_KhongBaoLoi(FirstCommits moment)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var firstId = 0;
        When(moment, () =>
        {
            var first = Task.Run(() => _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Create(room, "REQ-SAME"))).GetAwaiter().GetResult();
            first.Status.Should().BeTrue(first.Message);
            firstId = first.Data!.Block!.Id;
        });

        var users = new NamedUserMappingService();
        var second = _rig.Request(RoomBlockRig.Dept1, userMapping: users);
        var response = await second.Service.CreateRoomBlock(Create(room, "REQ-SAME"));

        response.Status.Should().BeTrue("lần đầu ĐÃ khoá phòng nên lần sau không được báo lỗi: " + response.Message + second.Errors);
        (response.Data!.ResultCode, response.Data.IsDuplicate, response.Data.Block!.Id).Should().Be(("ERR-DUP", true, firstId));
        response.Data.Block.CreatedUserObject!.DisplayName.Should().Be(NamedUserMappingService.DisplayName, "phát lại phải dựng lại người tạo");
        _rig.BlockCount(room).Should().Be(1, "không ghi lần hai");
        second.Events.Events.Should().BeEmpty("không phát EV-21 lần hai");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-SAME|OK"], "không đè ERR-STATE lên kết quả Thành công");
    }

    [Theory]
    [InlineData(FirstCommits.AfterLookup)]
    [InlineData(FirstCommits.BeforeTransaction)]
    public async Task GiaHan_HaiLanGuiCungMaSongSong_LanSauNhanKetQuaLanDau_KhongBaoLoi(FirstCommits moment)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), Plus2);
        var newId = 0;
        When(moment, () =>
        {
            var first = Task.Run(() => _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(oldId, "REQ-SAME"))).GetAwaiter().GetResult();
            first.Status.Should().BeTrue(first.Message);
            newId = first.Data!.Block!.Id;
        });

        var users = new NamedUserMappingService();
        var second = _rig.Request(RoomBlockRig.Dept1, userMapping: users);
        var response = await second.Service.ExtendRoomBlock(Extend(oldId, "REQ-SAME"));

        response.Status.Should().BeTrue("lần đầu ĐÃ gia hạn nên lần sau không được báo lỗi: " + response.Message + second.Errors);
        (response.Data!.ResultCode, response.Data.IsDuplicate, response.Data.Block!.Id, response.Data.Block.PlannedEndDate).Should().Be(("ERR-DUP", true, newId, (DateTime?)NewEnd));
        response.Data.Block.CreatedUserObject!.DisplayName.Should().Be(NamedUserMappingService.DisplayName, "phát lại phải dựng lại người tạo");
        _rig.BlockCount(room).Should().Be(2, "khoá cũ đã đóng + MỘT khoá mới");
        second.Events.Events.Should().BeEmpty("không phát EV-21 lần hai");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-SAME|OK"], "không đè ERR-STATE lên kết quả Thành công");
    }

    [Theory]
    [InlineData(FirstCommits.AfterLookup)]
    [InlineData(FirstCommits.BeforeTransaction)]
    public async Task NguoiKhacGhiTruoc_MaKhac_VanErrState_LuuTheoMaCuaLanSau(FirstCommits moment)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        When(moment, () => Task.Run(() => _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Create(room, "REQ-A", "Nguoi khac khoa"))).GetAwaiter().GetResult().Status.Should().BeTrue());
        var create = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(Create(room, "REQ-B"));
        (create.Status, create.Message, create.Data!.ResultCode).Should().Be((false, "Phòng đã có khoá loại này đang hiệu lực", "ERR-STATE"));

        var openId = int.Parse(_rig.Base.Rows($"SELECT Id FROM \"RoomBlock\" WHERE RoomId = {room}").Single());
        When(moment, () => Task.Run(() => _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(openId, "REQ-C", "Nguoi khac gia han"))).GetAwaiter().GetResult().Status.Should().BeTrue());
        var extend = await _rig.Request(RoomBlockRig.Dept1).Service.ExtendRoomBlock(Extend(openId, "REQ-D"));
        (extend.Status, extend.Message, extend.Data!.ResultCode).Should().Be((false, "Khoá này đã được đóng", "ERR-STATE"));

        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\" ORDER BY RequestId")
            .Should().Equal("REQ-A|OK|", "REQ-B|ERR-STATE|OPEN_EXISTS", "REQ-C|OK|", "REQ-D|ERR-STATE|ALREADY_CLOSED");
        _rig.BlockCount(room).Should().Be(2, "khoá của người khác và khoá gia hạn của người khác");
    }
}
