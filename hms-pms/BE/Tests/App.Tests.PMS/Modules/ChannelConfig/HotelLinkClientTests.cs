using System.Net;
using App.Modules.PMS.Application.HotelLink;
using FluentAssertions;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Bộ gọi Hotel Link (R-16-01-15…19).</summary>
public sealed class HotelLinkClientTests
{
    private const string Rooms = "{\"result\":true,\"data\":{\"Rooms\":[{\"RoomId\":101,\"RoomCode\":\"DLX\",\"Name\":\"Deluxe\"}]}}";

    [Fact]
    public async Task LayLoaiPhong_GuiDungDangVaDocDungThu()
    {
        using var link = new HotelLinkHarness();
        link.Reply(Rooms);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Ok.Should().BeTrue();
        result.Data!.Rooms!.Single().RoomId.Should().Be("101", "mã tới dạng số vẫn đọc được");
        link.Sent[0].Authorization.Should().StartWith("Basic ");
        link.Sent[0].Body.Should().Be("{}");
        var call = link.Calls.Single();
        call.Path.Should().Be("https://hotellink.test/v2/external/pms/getRatePlans");
        call.Authorization.Should().Be("Bearer TOKEN-1");
        call.Body.Should().Contain("\"Credential\":{\"HotelId\":\"KS-001\",\"HotelAuthenticationChannelKey\":\"" + HotelLinkHarness.AuthKey + "\"}").And.Contain("\"Lang\":\"vi\"");
    }

    [Fact]
    public async Task GhiTon_GomTheoLoaiPhong_DungTenTruong()
    {
        using var link = new HotelLinkHarness();
        link.Reply("{\"result\":true}");

        var result = await link.Client.SaveInventoryAsync(HotelLinkHarness.Credential(),
            [new HotelLinkInventoryLine("101", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3), 4), new HotelLinkInventoryLine("101", new DateOnly(2026, 1, 4), new DateOnly(2026, 1, 4), 0)]);

        result.Ok.Should().BeTrue();
        link.Calls.Single().Body.Should().Contain("\"Inventories\":[{\"RoomId\":\"101\",\"Availabilities\":[{\"DateRange\":{\"From\":\"2026-01-01\",\"To\":\"2026-01-03\"},\"Quantity\":4,\"ReleasePeriod\":\"0\",\"Action\":\"Set\"}");
    }

    [Fact]
    public async Task MaThongBao_DungChung_XinLaiTruocHanMotPhut()
    {
        using var link = new HotelLinkHarness();
        link.Reply(Rooms);

        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(1));
        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(2));
        link.TokenRequests.Should().Be(1);

        link.Clock.Now = link.Clock.Now.AddSeconds(3540);
        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(1));
        link.TokenRequests.Should().Be(2);
    }

    [Fact]
    public async Task Bi401_XinMaMoiMotLanRoiGuiLai()
    {
        using var link = new HotelLinkHarness();
        link.Reply("{}", HttpStatusCode.Unauthorized);
        link.Reply(Rooms);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Ok.Should().BeTrue();
        link.TokenRequests.Should().Be(2);
        link.Calls.Select(x => x.Authorization).Should().Equal("Bearer TOKEN-1", "Bearer TOKEN-2");
    }

    [Fact]
    public async Task Van401SauKhiXinLai_LaLoiXacThuc_KhongLap()
    {
        using var link = new HotelLinkHarness();
        link.Reply("{}", HttpStatusCode.Unauthorized);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Error.Should().Be(HotelLinkErrorKind.XacThuc);
        result.AccountRejected.Should().BeFalse();
        link.Calls.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 15)]
    [InlineData(HttpStatusCode.BadGateway, 3)]
    [InlineData((HttpStatusCode)0, 3)]
    public async Task LoiTam_ThuLaiHaiLanRoiBaoTamThoi(HttpStatusCode status, int seconds)
    {
        using var link = new HotelLinkHarness();
        link.Reply("", status);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Error.Should().Be(HotelLinkErrorKind.TamThoi);
        link.Calls.Should().HaveCount(3);
        link.Clock.Waits.Should().Equal(TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(seconds));
    }

    [Theory]
    [InlineData("{\"result\":false,\"message\":\"Sai mã phòng\"}", HotelLinkErrorKind.VinhVien)]
    [InlineData("{\"result\":false,\"message\":\"\"}", HotelLinkErrorKind.KhongRo)]
    [InlineData("<html>lỗi</html>", HotelLinkErrorKind.KhongRo)]
    [InlineData("{\"result\":true,\"data\":{}}", HotelLinkErrorKind.KhongRo)]
    [InlineData("{}", HotelLinkErrorKind.KhongRo)]
    public async Task ThanKhongDat_RaMaLoi_KhongNemRaNgoai(string body, HotelLinkErrorKind expected)
    {
        using var link = new HotelLinkHarness();
        link.Reply(body);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Error.Should().Be(expected);
        link.Calls.Should().ContainSingle("lỗi không phải lỗi tạm thì không gửi lại");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{}")]
    [InlineData(HttpStatusCode.OK, "{\"result\":false}")]
    public async Task TaiKhoanMayChuBiTuChoi_DanhDauRieng(HttpStatusCode status, string body)
    {
        using var link = new HotelLinkHarness();
        link.TokenReply = (status, body);
        link.Reply(Rooms);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Error.Should().Be(HotelLinkErrorKind.XacThuc);
        result.AccountRejected.Should().BeTrue("khoá của khách sạn không sai");
        link.Calls.Should().BeEmpty();
    }

    [Theory]
    [InlineData("http://hotellink.test/api/", true)]
    [InlineData("http://127.0.0.1:5999/", false)]
    [InlineData("khong-phai-dia-chi", true)]
    public async Task HttpThuong_BiChanNgoaiMayPhatTrienNoiBo(string baseUrl, bool development)
    {
        using var link = new HotelLinkHarness(baseUrl, development);
        link.Reply(Rooms);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        result.Error.Should().Be(HotelLinkErrorKind.VinhVien);
        link.Sent.Should().BeEmpty("không được gửi mật khẩu và khoá đi");
    }

    [Fact]
    public async Task HttpLoopback_O_MayPhatTrien_ThiDuoc()
    {
        using var link = new HotelLinkHarness("http://127.0.0.1:5999/", development: true);
        link.Reply(Rooms);

        (await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential())).Ok.Should().BeTrue();
    }

    [Fact]
    public async Task GianCach_TheoTungKhachSan()
    {
        using var link = new HotelLinkHarness(gapSeconds: 3);
        link.Reply(Rooms);

        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(1));
        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(2));
        link.Clock.Waits.Should().BeEmpty("khách sạn khác không phải chờ");

        await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential(1));
        link.Clock.Waits.Should().Equal(TimeSpan.FromSeconds(3));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{\"result\":false,\"message\":\"Khoá KHOA-BI-MAT-abc123 sai, gọi 0912345678 hoặc khach@example.test\"}")]
    [InlineData(HttpStatusCode.OK, "{\"result\":true,\"data\":{\"Rooms\":[],\"Guests\":{\"FirstName\":\"Nguyễn Văn Khách\"},\"echo\":\"MAT-KHAU-API-xyz789 TOKEN-1\"}}")]
    [InlineData(HttpStatusCode.Forbidden, "Từ chối khoá KHOA-BI-MAT-abc123")]
    public async Task KetQua_KhongMangBiMatVaDuLieuKhach(HttpStatusCode status, string body)
    {
        using var link = new HotelLinkHarness();
        link.Reply(body, status);

        var result = await link.Client.GetRoomTypesAsync(HotelLinkHarness.Credential());

        var exposed = string.Join('\n', new[] { result.Message, result.RequestPayload, result.ResponsePayload }.Concat(link.Logger.Entries.Select(x => x.Message)));
        exposed.Should().NotContainAny(HotelLinkHarness.AuthKey, HotelLinkHarness.Password, "TOKEN-1", "0912345678", "khach@example.test", "Nguyễn Văn Khách");
        result.RequestPayload.Should().Contain(HotelLinkRedactor.Mask);
    }

    [Theory]
    [InlineData("{\"Guests\":{\"Email\":\"a@b.vn\"}", "a@b.vn")]
    [InlineData("<html>a@b.vn</html>", "a@b.vn")]
    [InlineData("{\"Bookings\":[{\"BookingId\":\"B1\",\"Phone\":\"0912 345 678\"}]}", "0912")]
    public void CheChu_ThanHongHoacCoDuLieuKhach(string text, string forbidden)
        => HotelLinkRedactor.Redact(text).Should().NotContain(forbidden);

    [Fact]
    public void CheChu_GiuNgayVaMaDon()
        => HotelLinkRedactor.Redact("{\"BookingId\":\"B-2026-01\",\"CheckIn\":\"2026-01-05\"}").Should().Contain("B-2026-01").And.Contain("2026-01-05");

    [Fact]
    public void ThongTinKhoa_KhongRaKhiInDoiTuong()
        => HotelLinkHarness.Credential().ToString().Should().NotContain(HotelLinkHarness.AuthKey);
}
