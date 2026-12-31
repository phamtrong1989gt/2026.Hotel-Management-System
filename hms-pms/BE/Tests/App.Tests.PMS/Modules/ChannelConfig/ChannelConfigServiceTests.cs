using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using FluentAssertions;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Luật của trang Cấu hình Hotel Link (F-16-01, F-16-02).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelConfigServiceTests : IDisposable
{
    private readonly ChannelConfigRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Đủ mọi điều kiện Chạy thật, trả Id loại phòng đã ghép.</summary>
    private async Task<int> ReadyAsync(bool switchOn = true)
    {
        var type = _rig.RoomType("DLX", 3);
        await _rig.Service().SetActive(new SetChannelActiveCommand { Active = switchOn });
        (await _rig.Service().SaveConnection(_rig.Connection())).Status.Should().BeTrue();
        await _rig.FetchAsync();
        (await _rig.Service().TestConnection()).Status.Should().BeTrue();
        (await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 1)))).Status.Should().BeTrue();
        (await _rig.Service().SaveDefaults(_rig.Defaults())).Status.Should().BeTrue();
        return type;
    }

    private Task<PTCore.Domain.Core.APIResponse<bool>> GoLiveAsync()
        => _rig.Service().SaveConnection(_rig.Connection(EChannelMode.Live, key: null));

    [Fact]
    public async Task ChuaLuu_TraMacDinh_KhongGhiGi()
    {
        var dto = await _rig.GetAsync();

        dto.Band.Should().Be("off");
        (dto.PushIntervalMinutes, dto.PushDays, dto.PullIntervalMinutes, dto.PullLookbackDays).Should().Be((5, 365, 1, 3));
        _rig.Count("ChannelConnection").Should().Be(0);
        _rig.Count("ChannelConnectionState").Should().Be(0);
    }

    [Fact]
    public async Task BatCongTac_DiQuaCongKhachSan_TaoMotHangMoiLoai()
    {
        (await _rig.Service().SetActive(new SetChannelActiveCommand { Active = true })).Status.Should().BeTrue();
        (await _rig.Service().SetActive(new SetChannelActiveCommand { Active = true })).Status.Should().BeTrue();

        _rig.Switch.Calls.Should().HaveCount(2).And.OnlyContain(x => x.HotelId == 1 && x.Enabled && x.Reason == "Bật ở màn Cấu hình Hotel Link");
        _rig.Count("ChannelConnection").Should().Be(1);
        _rig.Count("ChannelConnectionState").Should().Be(1);
    }

    [Fact]
    public async Task CongTacBiTuChoi_KhongGhiGi()
    {
        _rig.Switch.Refusal = HotelRules.ChannelSyncUnavailableMessage;

        var result = await _rig.Service().SetActive(new SetChannelActiveCommand { Active = true });

        result.Status.Should().BeFalse();
        result.Message.Should().Be(HotelRules.ChannelSyncUnavailableMessage);
        _rig.Count("ChannelConnection").Should().Be(0);
    }

    [Fact]
    public async Task Khoa_DuocMaHoa_KhongTraRa_KhongVaoNhatKy()
    {
        (await _rig.Service().SaveConnection(_rig.Connection())).Status.Should().BeTrue();

        var dto = await _rig.GetAsync();

        dto.HasAuthKey.Should().BeTrue();
        dto.AuthKeyUnreadable.Should().BeFalse();
        System.Text.Json.JsonSerializer.Serialize(dto).Should().NotContain(HotelLinkHarness.AuthKey);
        _rig.LogLines().Should().Contain("Khoá xác thực: đã đổi").And.NotContain(x => x.Contains(HotelLinkHarness.AuthKey));
        _rig.Base.Rows("SELECT hex(AuthKeyEnc) FROM \"ChannelConnection\"").Single()
            .Should().NotContain(Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(HotelLinkHarness.AuthKey)));
        dto.WebhookUrl.Should().StartWith($"{ChannelConfigRig.BaseUrl}/api/main/ChannelWebhook/");
        dto.WebhookUrl!.Split('/').Last().Length.Should().BeGreaterThanOrEqualTo(43);
    }

    [Fact]
    public async Task KhoaKhongDocDuoc_BaoNhapLai_KhongGoiHotelLink()
    {
        await _rig.Service().SaveConnection(_rig.Connection());
        EInvoiceRig.UseOtherKey();
        try
        {
            (await _rig.GetAsync()).AuthKeyUnreadable.Should().BeTrue();
            (await _rig.Service().TestConnection()).Message.Should().Be(ChannelConfigRules.MsgSecretUnreadable);
            _rig.Link.Sent.Should().BeEmpty();
        }
        finally
        {
            EInvoiceRig.RestoreKey();
        }
    }

    [Fact]
    public async Task ChiCoQuyenXem_AnDiaChiWebhook()
    {
        await _rig.Service().SaveConnection(_rig.Connection());
        _rig.Base.Users.Actions.Clear();

        var dto = await _rig.GetAsync();

        dto.WebhookUrl.Should().BeNull();
        dto.WebhookHidden.Should().BeTrue();
    }

    [Fact]
    public async Task KhachSanKhac_KhongThayCauHinh()
    {
        await _rig.Service().SaveConnection(_rig.Connection());

        var other = await _rig.GetAsync(ChannelConfigRig.Dept2);

        other.PropertyCode.Should().BeNull();
        other.HasAuthKey.Should().BeFalse();
    }

    [Fact]
    public async Task ThieuKhoaLanDau_BaoDuoiOKhoa()
    {
        var result = await _rig.Service().SaveConnection(_rig.Connection(key: null));

        result.Field.Should().Be("AuthKey");
        _rig.Count("ChannelConnection").Should().Be(0);
    }

    [Fact]
    public async Task ChuaDu_KhongChuyenChayThat_MotCauLietKe()
    {
        await _rig.Service().SaveConnection(_rig.Connection());

        var result = await GoLiveAsync();

        result.Status.Should().BeFalse();
        result.Field.Should().Be("Mode");
        result.Message.Should().Contain("kiểm tra kết nối đạt").And.Contain("ghép ít nhất một loại phòng").And.Contain("mặc định");
        (await _rig.GetAsync()).Mode.Should().Be(EChannelMode.Test);
        _rig.Count("ChannelChange").Should().Be(0);
    }

    [Fact]
    public async Task DuDieuKien_ChuyenChayThat_XepHangCaCuaSo()
    {
        var type = await ReadyAsync();

        (await GoLiveAsync()).Status.Should().BeTrue();

        (await _rig.GetAsync()).Band.Should().Be("ok");
        _rig.Count("ChannelChange", $"RoomTypeId = {type} AND SourceEventCode = 'FULL'").Should().Be(1);
        _rig.Base.Rows("SELECT date(DateFrom), date(DateTo) FROM \"ChannelChange\"").Single().Should().Be("2026-03-10|2027-03-09");

        (await _rig.Service().SaveConnection(_rig.Connection(EChannelMode.Test, key: null))).Status.Should().BeTrue();
        _rig.Count("ChannelChange").Should().Be(1, "về Chạy thử chỉ dừng, không xếp hàng");
    }

    [Fact]
    public async Task CongTacTat_ChuyenChayThat_KhongXepHang()
    {
        await ReadyAsync(switchOn: false);

        (await GoLiveAsync()).Status.Should().BeTrue();

        _rig.Count("ChannelChange").Should().Be(0);
    }

    [Fact]
    public async Task DoiKhoaCungLucChuyenChayThat_PhaiKiemTraLai()
    {
        await ReadyAsync();

        var result = await _rig.Service().SaveConnection(_rig.Connection(EChannelMode.Live, key: "khoa-moi"));

        result.Field.Should().Be("Mode");
        result.Message.Should().Contain("kiểm tra kết nối đạt");
    }

    [Fact]
    public async Task DoiKhoa_XoaKetQuaKiemTra()
    {
        await ReadyAsync();

        await _rig.Service().SaveConnection(_rig.Connection(key: "khoa-moi"));

        var dto = await _rig.GetAsync();
        dto.LastAuthOk.Should().BeNull();
        dto.ChannelRooms.Should().HaveCount(2, "chỉ đổi khoá thì danh sách loại phòng còn dùng được");
    }

    [Fact]
    public async Task DoiMaKhiConGhep_BiTuChoi()
    {
        var type = await ReadyAsync();

        var refused = await _rig.Service().SaveConnection(_rig.Connection(code: "KS-002", key: null));
        refused.Field.Should().Be("PropertyCode");
        refused.Message.Should().Be(ChannelConfigRules.MsgHasRoomMap);

        (await _rig.Service().SaveRoomMap(_rig.Map((type, null, 0)))).Status.Should().BeTrue();
        (await _rig.Service().SaveConnection(_rig.Connection(code: "KS-002", key: null))).Status.Should().BeTrue();
        var dto = await _rig.GetAsync();
        dto.PropertyCode.Should().Be("KS-002");
        dto.ChannelRooms.Should().BeEmpty();
    }

    [Fact]
    public async Task GhepLoaiPhong_ChuaLuuKetNoi_BiTuChoi()
    {
        var type = _rig.RoomType("DLX", 2);

        (await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 0)))).Message.Should().Be(ChannelConfigRules.MsgSaveConnectionFirst);
    }

    [Fact]
    public async Task LuuGhep_DuaDongDayBiTuChoiVeChoDayLai()
    {
        var type = _rig.RoomType("DLX", 2);
        await _rig.Service().SaveConnection(_rig.Connection());
        await _rig.FetchAsync();
        (await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 0)))).Status.Should().BeTrue();
        _rig.Base.SeedRaw("ChannelChange", ("HotelId", 1), ("RoomTypeId", type), ("DateFrom", "2026-11-21"), ("DateTo", "2026-11-21"), ("SourceEventCode", "EV-01"), ("Status", 3), ("Attempts", 0),
            ("NextAttemptAt", "2026-01-01 00:00:00"), ("CreatedDate", "2026-01-01 00:00:00"));

        (await _rig.Service().SaveRoomMap(_rig.Map((type, null, 0)))).Status.Should().BeTrue();

        _rig.Count("ChannelChange", "Status = 0 AND Attempts = 1").Should().Be(1);
    }

    [Fact]
    public async Task Ghep_TrungMa_MaLa_GiuLaiNgoaiKhoang_DeuTuChoi_KhongGhi()
    {
        var first = _rig.RoomType("DLX", 2);
        var second = _rig.RoomType("STD", 2);
        await _rig.Service().SaveConnection(_rig.Connection());
        await _rig.FetchAsync();

        var duplicate = await _rig.Service().SaveRoomMap(_rig.Map((first, "101", 0), (second, "101", 0)));
        duplicate.Message.Should().Be(ChannelConfigRules.MsgDuplicateRoom);
        duplicate.Field.Should().Be($"code_{second}");
        (await _rig.Service().SaveRoomMap(_rig.Map((first, "999", 0)))).Message.Should().Be(ChannelConfigRules.MsgUnknownRoom);
        (await _rig.Service().SaveRoomMap(_rig.Map((first, "101", 3)))).Field.Should().Be($"keep_{first}");
        (await _rig.Service().SaveRoomMap(_rig.Map((first, "101", -1)))).Field.Should().Be($"keep_{first}");
        _rig.Count("ChannelRoomMap").Should().Be(0);

        (await _rig.Service().SaveRoomMap(_rig.Map((first, "101", 2), (second, "102", 0)))).Status.Should().BeTrue();
        _rig.LogLines().Should().Contain("DLX: Không đồng bộ → Deluxe, giữ lại 0 → 2");
    }

    [Fact]
    public async Task HaiLoaiDoiMaChoNhau_LuuDuoc_BoGhepXoaDong()
    {
        var first = _rig.RoomType("DLX", 2);
        var second = _rig.RoomType("STD", 2);
        await _rig.Service().SaveConnection(_rig.Connection());
        await _rig.FetchAsync();
        await _rig.Service().SaveRoomMap(_rig.Map((first, "101", 0), (second, "102", 0)));

        (await _rig.Service().SaveRoomMap(_rig.Map((first, "102", 0), (second, "101", 0)))).Status.Should().BeTrue();
        _rig.Count("ChannelRoomMap", $"RoomTypeId = {first} AND ChannelRoomCode = '102'").Should().Be(1);

        (await _rig.Service().SaveRoomMap(_rig.Map((second, null, 0)))).Status.Should().BeTrue();
        _rig.Count("ChannelRoomMap").Should().Be(1);
        _rig.Requeue.RoomMapCalls.Should().Be(3);
    }

    [Fact]
    public async Task DangChayThat_DoiGhepXepHang_KhongDoiThiKhong()
    {
        var type = await ReadyAsync();
        await GoLiveAsync();

        await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 1)));
        _rig.Count("ChannelChange", "SourceEventCode = 'MAP'").Should().Be(0);

        await _rig.Service().SaveRoomMap(_rig.Map((type, "101", 2)));
        _rig.Count("ChannelChange", $"RoomTypeId = {type} AND SourceEventCode = 'MAP'").Should().Be(1);
    }

    [Fact]
    public async Task ChayThu_DoiGhep_KhongXepHang()
    {
        var type = await ReadyAsync();

        await _rig.Service().SaveRoomMap(_rig.Map((type, "102", 0)));

        _rig.Count("ChannelChange").Should().Be(0);
    }

    [Fact]
    public async Task BangGhep_ChiLoaiCoPhongChoThue_KemLoaiDaGhep()
    {
        var mapped = _rig.RoomType("DLX", 2);
        _rig.RoomType("TRONG", 0);
        _rig.RoomType("NGUNG", 1, active: false);
        _rig.RoomType("KHACH-SAN-KHAC", 1, hotelId: 2);
        await _rig.Service().SaveConnection(_rig.Connection());
        await _rig.FetchAsync();
        await _rig.Service().SaveRoomMap(_rig.Map((mapped, "101", 0)));
        _rig.Base.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {mapped}");

        var rows = (await _rig.GetAsync()).RoomTypes;

        rows.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.ChannelRoomMapRowDTO>(x => x.RoomTypeId == mapped && x.RoomCount == 2);
    }

    [Fact]
    public async Task MacDinh_ChiNhanBanGhiDangDungCuaKhachSan()
    {
        var other = _rig.Defaults(hotelId: 2);
        var stopped = _rig.Defaults(active: false);
        var mine = new SaveChannelDefaultsCommand { BookingStatusId = 999999, PartnerId = 999999, PaymentId = 999999 };

        var foreign = await _rig.Service().SaveDefaults(new SaveChannelDefaultsCommand { BookingStatusId = other.BookingStatusId, PartnerId = other.PartnerId, PaymentId = other.PaymentId });
        foreign.Field.Should().Be("BookingStatusId");
        foreign.Message.Should().Be(ChannelConfigRules.MsgDefaultUnavailable);
        (await _rig.Service().SaveDefaults(stopped)).Field.Should().Be("BookingStatusId");
        (await _rig.Service().SaveDefaults(mine)).Field.Should().Be("BookingStatusId");
        _rig.Count("ChannelConnection").Should().Be(0);
        _rig.Requeue.DefaultsCalls.Should().Be(0);
    }

    [Theory]
    [InlineData(0, 365, 1, 3, "PushIntervalMinutes")]
    [InlineData(1441, 365, 1, 3, "PushIntervalMinutes")]
    [InlineData(5, 721, 1, 3, "PushDays")]
    [InlineData(5, 365, 0, 3, "PullIntervalMinutes")]
    [InlineData(5, 365, 1, 31, "PullLookbackDays")]
    public async Task Lich_NgoaiKhoang_BaoDuoiO(int push, int days, int pull, int lookback, string field)
    {
        var result = await _rig.Service().SaveSchedule(Schedule(push, days, pull, lookback));

        result.Field.Should().Be(field);
        _rig.Count("ChannelConnection").Should().Be(0);
    }

    [Fact]
    public async Task Lich_Luu_MoiTruongDoiMotDongNhatKy_TatTuDayHienDai()
    {
        await ReadyAsync();
        await GoLiveAsync();
        var before = _rig.LogLines().Count;

        (await _rig.Service().SaveSchedule(Schedule(10, 365, 1, 3, push: false))).Status.Should().BeTrue();

        _rig.LogLines().Skip(before).Should().BeEquivalentTo("Tự đẩy theo lịch: Bật → Tắt", "Chu kỳ đẩy (phút): 5 → 10");
        (await _rig.GetAsync()).Band.Should().Be("noPush");
    }

    [Fact]
    public async Task KiemTraKetNoi_KhoaSai_DanhDauHong_LoiMangGiuNguyen()
    {
        await ReadyAsync();
        _rig.Link.Replies.Clear();
        _rig.Link.Reply("", System.Net.HttpStatusCode.BadGateway);
        _rig.ThrottleClock.Now = _rig.ThrottleClock.Now.AddSeconds(10);

        (await _rig.Service().TestConnection()).Message.Should().Be("Hotel Link chưa trả lời, thử lại sau ít phút");
        (await _rig.GetAsync()).LastAuthOk.Should().BeTrue();

        _rig.Link.Replies.Clear();
        _rig.Link.Reply("{}", System.Net.HttpStatusCode.Forbidden);
        _rig.ThrottleClock.Now = _rig.ThrottleClock.Now.AddSeconds(10);

        (await _rig.Service().TestConnection()).Message.Should().Be("Hotel Link từ chối khoá");
        var dto = await _rig.GetAsync();
        dto.LastAuthOk.Should().BeFalse();
        dto.Band.Should().Be("failed");
        _rig.Count("ChannelSyncLog", "ErrorCode = 'XAC_THUC'").Should().Be(1);
        _rig.Base.Rows("SELECT COALESCE(RequestPayload, '') || COALESCE(ResponsePayload, '') || COALESCE(Message, '') FROM \"ChannelSyncLog\"")
            .Should().NotBeEmpty().And.NotContain(x => x.Contains(HotelLinkHarness.AuthKey));
    }

    [Fact]
    public async Task KiemTraKetNoi_NamGiayMotLan()
    {
        await ReadyAsync();
        var calls = _rig.Link.Calls.Count;

        (await _rig.Service().TestConnection()).Message.Should().Be(ChannelConfigRules.MsgThrottled);

        _rig.Link.Calls.Should().HaveCount(calls);
    }

    [Fact]
    public async Task LayLoaiPhong_Loi_GiuDanhSachCu()
    {
        await ReadyAsync();
        _rig.Link.Replies.Clear();
        _rig.Link.Reply("hỏng");
        _rig.ThrottleClock.Now = _rig.ThrottleClock.Now.AddSeconds(10);

        (await _rig.Service().FetchRoomTypes()).Status.Should().BeFalse();

        (await _rig.GetAsync()).ChannelRooms.Select(x => x.Code).Should().Equal("101", "102");
    }

    [Fact]
    public async Task MayChuChuaCoTaiKhoan_KhongGoiHotelLink()
    {
        _rig.Available = false;
        await _rig.Service().SaveConnection(_rig.Connection());

        (await _rig.Service().TestConnection()).Message.Should().Be(HotelRules.ChannelSyncUnavailableMessage);
        _rig.Link.Sent.Should().BeEmpty();
    }

    private SaveChannelScheduleCommand Schedule(int interval, int days, int pullInterval, int lookback, bool push = true)
        => new() { PushEnabled = push, PushIntervalMinutes = interval, PushDays = days, PullEnabled = true, PullIntervalMinutes = pullInterval, PullLookbackDays = lookback, ExpectedUpdatedDate = _rig.Stamp() };
}
