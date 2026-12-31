using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Đọc lại sau khi gọi Hotel Link · khoá lạc quan bốn thẻ · Hotel Link trả lời «không» là kết nối hỏng · ngày hệ thống.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelConfigReviewFixTests : IDisposable
{
    private const string Rooms = "{\"result\":true,\"data\":{\"Rooms\":[{\"RoomId\":101,\"Name\":\"Deluxe\"}]}}";

    private readonly ChannelConfigRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task SaveConnectionAsync(string code = "KS-001", string? key = HotelLinkHarness.AuthKey)
    {
        var result = await _rig.Service().SaveConnection(_rig.Connection(code: code, key: key));
        result.Status.Should().BeTrue(result.Message);
    }

    private void NextReply(string body, System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK)
    {
        _rig.Link.Replies.Clear();
        _rig.Link.Reply(body, status);
        _rig.ThrottleClock.Now = _rig.ThrottleClock.Now.AddSeconds(10);
    }

    [Theory]
    [InlineData("KS-001", "khoa-moi")]
    [InlineData("KS-002", null)]
    public async Task KiemTraKetNoi_CauHinhDoiTrongLucGoi_KhongGhiKetQua(string code, string? key)
    {
        await SaveConnectionAsync();
        NextReply(Rooms);
        _rig.Link.DuringNextCall = () => SaveConnectionAsync(code, key);

        var result = await _rig.Service().TestConnection();

        result.Status.Should().BeFalse();
        result.Message.Should().Be(ChannelConfigRules.MsgChangedDuringCall);
        (await _rig.GetAsync()).LastAuthOk.Should().BeNull();
    }

    [Fact]
    public async Task LayLoaiPhong_CauHinhDoiTrongLucGoi_KhongGhiDanhSach()
    {
        await SaveConnectionAsync();
        NextReply(Rooms);
        _rig.Link.DuringNextCall = () => SaveConnectionAsync("KS-002", null);

        var result = await _rig.Service().FetchRoomTypes();

        result.Message.Should().Be(ChannelConfigRules.MsgChangedDuringCall);
        var dto = await _rig.GetAsync();
        dto.ChannelRooms.Should().BeEmpty();
        dto.LastAuthOk.Should().BeNull();
    }

    [Theory]
    [InlineData("{\"result\":false,\"message\":\"Sai khoá\"}", HttpStatus.Ok, false)]
    [InlineData("{\"result\":false}", HttpStatus.Ok, false)]
    [InlineData("{}", HttpStatus.Forbidden, false)]
    [InlineData("", HttpStatus.BadGateway, true)]
    [InlineData("", HttpStatus.TooManyRequests, true)]
    [InlineData("", HttpStatus.Network, true)]
    [InlineData("<html></html>", HttpStatus.Ok, true)]
    public async Task HaiLenhChiMangKhoa_DanhGiaKetNoi(string body, int status, bool keepsGood)
    {
        await SaveConnectionAsync();
        NextReply(Rooms);
        (await _rig.Service().FetchRoomTypes()).Status.Should().BeTrue();
        (await _rig.GetAsync()).LastAuthOk.Should().BeTrue("lấy loại phòng được nghĩa là khoá đúng");

        NextReply(body, (System.Net.HttpStatusCode)status);
        (await _rig.Service().TestConnection()).Status.Should().BeFalse();
        (await _rig.GetAsync()).LastAuthOk.Should().Be(keepsGood);

        NextReply(Rooms);
        await _rig.Service().TestConnection();
        NextReply(body, (System.Net.HttpStatusCode)status);
        (await _rig.Service().FetchRoomTypes()).Status.Should().BeFalse();
        (await _rig.GetAsync()).LastAuthOk.Should().Be(keepsGood);
    }

    [Fact]
    public async Task TaiKhoanApiChungBiTuChoi_KhongKetLuanGiVeKhoa()
    {
        await SaveConnectionAsync();
        _rig.Link.TokenReply = (System.Net.HttpStatusCode.OK, "{\"result\":false}");
        _rig.Link.Reply(Rooms);

        (await _rig.Service().TestConnection()).Status.Should().BeFalse();

        (await _rig.GetAsync()).LastAuthOk.Should().BeNull();
    }

    [Fact]
    public async Task MocCu_CaBonThe_BiTuChoi_KhongGhiGi()
    {
        var type = _rig.RoomType("DLX", 3);
        await SaveConnectionAsync();
        NextReply(Rooms);
        await _rig.Service().FetchRoomTypes();
        var stale = _rig.Stamp();
        var defaults = _rig.Defaults();
        var map = _rig.Map((type, "101", 1));
        (await _rig.Service().SaveSchedule(Schedule(10))).Status.Should().BeTrue();
        _rig.Stamp().Should().BeAfter(stale!.Value);
        var logs = _rig.LogLines().Count;

        var connection = _rig.Connection(key: "khoa-khac");
        connection.ExpectedUpdatedDate = stale;
        defaults.ExpectedUpdatedDate = stale;
        var schedule = Schedule(20);
        schedule.ExpectedUpdatedDate = stale;
        var results = new[]
        {
            await _rig.Service().SaveConnection(connection),
            await _rig.Service().SaveRoomMap(map),
            await _rig.Service().SaveDefaults(defaults),
            await _rig.Service().SaveSchedule(schedule),
        };

        results.Should().OnlyContain(x => !x.Status && x.Field == CatalogEditStamp.Field && x.Message == CatalogEditStamp.StateChangedMessage);
        _rig.LogLines().Should().HaveCount(logs);
        _rig.Count("ChannelRoomMap").Should().Be(0);
        _rig.Count("ChannelConnection", "PushIntervalMinutes = 10 AND BookingStatusId IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task MocChung_GhepLoaiPhongCungDongMoc_ThieuMocBiTuChoi_ChuaCoDongThiLaNull()
    {
        (await _rig.GetAsync()).UpdatedDate.Should().BeNull();
        var early = Schedule(10);
        early.ExpectedUpdatedDate = new DateTime(2026, 1, 1);
        (await _rig.Service().SaveSchedule(early)).Field.Should().Be(CatalogEditStamp.Field, "trang nghĩ đã có dòng mà chưa có");

        var type = _rig.RoomType("DLX", 3);
        await SaveConnectionAsync();
        NextReply(Rooms);
        await _rig.Service().FetchRoomTypes();
        var before = (await _rig.GetAsync()).UpdatedDate;
        before.Should().NotBeNull();

        (await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 1)))).Status.Should().BeTrue();
        (await _rig.GetAsync()).UpdatedDate.Should().BeAfter(before!.Value);

        var missing = Schedule(20);
        missing.ExpectedUpdatedDate = null;
        (await _rig.Service().SaveSchedule(missing)).Field.Should().Be(CatalogEditStamp.Field);
        _rig.Db().Model.FindEntityType(typeof(ChannelConnection))!.FindProperty(nameof(ChannelConnection.UpdatedDate))!.IsConcurrencyToken.Should().BeTrue();
    }

    [Fact]
    public async Task ChayThat_ChuaCoNgayHeThong_GhepBiTuChoiTruocKhiGhi()
    {
        var type = _rig.RoomType("DLX", 3);
        await SaveConnectionAsync();
        NextReply(Rooms);
        await _rig.Service().FetchRoomTypes();
        await _rig.Service().SaveDefaults(_rig.Defaults());
        await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 0)));
        (await _rig.Service().SaveConnection(_rig.Connection(EChannelMode.Live, key: null))).Status.Should().BeTrue();
        var stamp = _rig.Stamp();
        _rig.SystemDate = null;

        var result = await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 2)));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(ChannelConfigRules.MsgNoSystemDate);
        _rig.Count("ChannelRoomMap", "ReserveRooms = 0").Should().Be(1);
        _rig.Stamp().Should().Be(stamp);
    }

    [Fact]
    public async Task DiaChiCongKhai_DungDeDungWebhook()
    {
        await SaveConnectionAsync();
        _rig.PublicBaseUrl = "https://pms.example.test/goc/";

        (await _rig.GetAsync()).WebhookUrl.Should().StartWith("https://pms.example.test/goc/api/main/ChannelWebhook/");
    }

    private SaveChannelScheduleCommand Schedule(int interval) => new()
    {
        PushEnabled = true, PushIntervalMinutes = interval, PushDays = 365, PullEnabled = true, PullIntervalMinutes = 1, PullLookbackDays = 3,
        ExpectedUpdatedDate = _rig.Stamp(),
    };

    /// <summary>Mã HTTP dạng hằng số cho thuộc tính <c>InlineData</c>; 0 = đứt kết nối.</summary>
    private static class HttpStatus
    {
        public const int Network = 0;
        public const int Ok = 200;
        public const int Forbidden = 403;
        public const int TooManyRequests = 429;
        public const int BadGateway = 502;
    }
}
