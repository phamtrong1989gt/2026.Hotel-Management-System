using System.Globalization;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// CÔNG TẮC KẾT NỐI KÊNH BÁN (R-02-01-40…44; PRD 5.6; review vòng hai F2) — chạy <c>HotelService.ChannelSync</c> THẬT: lý do trống / 501 ký tự ⇒ từ chối kể cả gọi thẳng; giá trị BẰNG hiện có ⇒ thành công NHƯNG không ghi, không nhật ký, không đổi
/// <c>ChannelSyncChangedAt</c> (NO_CHANGE); giá trị KHÁC ⇒ ghi cả <c>ChannelSyncEnabled</c> + <c>ChannelSyncChangedAt</c> (giờ Việt Nam) + người sửa và đúng HAI dòng nhật ký, lý do đi kèm dòng đầu.
/// </summary>
public sealed class ChannelSyncTests : IDisposable
{
    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static HotelChannelSyncCommand Command(int id, bool enabled, string reason = "lý do") => new() { Id = id, ChannelSyncEnabled = enabled, ChannelSyncReason = reason };

    private string Cell(string column) => _rig.Rows($"SELECT {column} FROM Hotel").Single();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task LyDoTrong_TuChoi_KhongGhi(string? reason)
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;
        var command = Command(id, true);
        command.ChannelSyncReason = reason!;

        var response = await _rig.ChannelSyncAsync(command);

        response.Status.Should().BeFalse();
        response.Field.Should().Be("ChannelSyncReason");
        Cell("ChannelSyncEnabled").Should().BeEmpty("không ghi");
        _rig.LogActions().Count.Should().Be(logsBefore);
    }

    [Fact]
    public async Task LyDo501KyTu_TuChoi_500KyTu_ChapNhan_KhoangTrangDauCuoiKhongTinh()
    {
        var id = await _rig.CreateAsync();

        var tooLong = await _rig.ChannelSyncAsync(Command(id, true, new string('x', 501)));
        tooLong.Status.Should().BeFalse();
        tooLong.Field.Should().Be("ChannelSyncReason");
        Cell("ChannelSyncEnabled").Should().BeEmpty();

        var padded = await _rig.ChannelSyncAsync(Command(id, true, "  " + new string('x', 500) + "  "));
        padded.Status.Should().BeTrue(padded.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().Be("1", "500 ký tự sau khi bỏ khoảng trắng đầu / cuối là hợp lệ");
    }

    [Fact]
    public async Task GiaTriBangHienCo_ThanhCong_KhongGhi_KhongNhatKy_KhongDoiThoiDiem()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;

        var offWhenBlank = await _rig.ChannelSyncAsync(Command(id, false));   // cột trống đọc là Tắt ⇒ «Tắt» = bằng hiện có

        offWhenBlank.Status.Should().BeTrue(offWhenBlank.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().BeEmpty("không ghi");
        Cell("ChannelSyncChangedAt").Should().BeEmpty();
        Cell("UpdatedDate").Should().BeEmpty();
        _rig.LogActions().Count.Should().Be(logsBefore);

        (await _rig.ChannelSyncAsync(Command(id, true))).Status.Should().BeTrue();
        var changedAt = Cell("ChannelSyncChangedAt");
        var logsAfterOn = _rig.LogActions().Count;
        changedAt.Should().NotBeEmpty();

        var onAgain = await _rig.ChannelSyncAsync(Command(id, true, "bật lần nữa"));

        onAgain.Status.Should().BeTrue();
        Cell("ChannelSyncChangedAt").Should().Be(changedAt, "NO_CHANGE không đổi ChannelSyncChangedAt");
        _rig.LogActions().Count.Should().Be(logsAfterOn, "NO_CHANGE không nhật ký");
    }

    [Fact]
    public async Task GiaTriKhac_GhiCaHaiCotGioVietNamVaNguoiSua_DungHaiDongNhatKy_LyDoOdongDau()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;
        var before = AppClock.UtcNow.AddHours(7).AddMinutes(-1);

        var response = await _rig.ChannelSyncAsync(Command(id, true, "  Khách bán qua Hotel Link  "));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        response.Data!.ChannelSyncEnabled.Should().BeTrue();
        Cell("ChannelSyncEnabled").Should().Be("1");
        var changedAt = DateTime.Parse(Cell("ChannelSyncChangedAt"), CultureInfo.InvariantCulture);
        changedAt.Should().BeAfter(before).And.BeBefore(AppClock.UtcNow.AddHours(7).AddMinutes(1), "ChannelSyncChangedAt = giờ Việt Nam UTC+7 (R-02-01-42)");
        Cell("UpdatedUser").Should().Be("7");
        Cell("UpdatedDate").Should().NotBeEmpty();

        var lines = _rig.LogActions().Skip(logsBefore).ToList();
        lines.Should().HaveCount(2, "MỘT dòng cho MỖI trường đổi: ChannelSyncEnabled + ChannelSyncChangedAt (A-67)");
        lines[0].Should().Be("Kết nối kênh bán: Tắt → Bật. Lý do: Khách bán qua Hotel Link");
        lines[1].Should().StartWith("Thời điểm đổi kết nối kênh bán: (trống) → ");

        var off = await _rig.ChannelSyncAsync(Command(id, false, "dừng"));
        off.Status.Should().BeTrue();
        Cell("ChannelSyncEnabled").Should().Be("0", "tắt cũng đổi cột + thời điểm (cả bật lẫn tắt)");
        _rig.LogActions().Skip(logsBefore).Should().HaveCount(4);
    }

    [Fact]
    public async Task KhachSanKhongConLai_DuLieuKhongTonTai_KhachSanNgungVanTatDuoc()
    {
        (await _rig.ChannelSyncAsync(Command(999, true))).Message.Should().Be("Dữ liệu không tồn tại");

        var id = await _rig.CreateAsync();
        (await _rig.ChannelSyncAsync(Command(id, true))).Status.Should().BeTrue();
        // khách sạn Ngừng sử dụng: kênh bán phải tắt trước khi ngừng (R-02-01-38) nên đường «ngừng rồi tắt» chỉ có với dữ liệu có trước — thử bằng SQL thô: ngừng sử dụng khi công tắc vẫn bật.
        _rig.Execute($"UPDATE Hotel SET Status = 0 WHERE Id = {id}");

        var off = await _rig.ChannelSyncAsync(Command(id, false, "tắt khi đã ngừng"));

        off.Status.Should().BeTrue("dùng được cả khi khách sạn Ngừng sử dụng — để tắt (OQ-M02-040): " + off.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().Be("0");
    }

    /// <summary>
    /// A-145 (dev chốt theo PRD 5.6 «để tắt»): khách sạn Ngừng sử dụng ⇒ BẬT kết nối kênh bán bị từ chối dưới ô <c>ChannelSyncEnabled</c>, KHÔNG ghi, KHÔNG nhật ký, mốc không đổi;
    /// cùng khách sạn đó TẮT vẫn được (ca trên). Bỏ guard <c>enabled &amp;&amp; !existing.Status</c> ⇒ ca này ĐỎ.
    /// </summary>
    [Fact]
    public async Task KhachSanNgung_BatBiTuChoiDuoiOCongTac_KhongGhi_KhongNhatKy()
    {
        var id = await _rig.CreateAsync();
        _rig.Execute($"UPDATE Hotel SET Status = 0 WHERE Id = {id}");
        _rig.Db.ChangeTracker.Clear();   // mỗi request thật có DbContext riêng — bỏ bản K77 đang theo dõi (Status cũ)
        var stamp = _rig.Stamp(id);
        var logsBefore = _rig.LogActions().Count;

        var on = await _rig.ChannelSyncAsync(Command(id, true, "bật khi đã ngừng"));

        (on.Status, on.Message, on.Field).Should().Be((false, App.Modules.PMS.Application.HotelRules.ChannelSyncInactiveMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled)), _rig.Errors);
        Cell("IFNULL(ChannelSyncEnabled, 0)").Should().Be("0", "không ghi");
        Cell("IFNULL(ChannelSyncChangedAt, '')").Should().BeEmpty("không đổi thời điểm");
        _rig.Stamp(id).Should().Be(stamp, "không đẩy mốc");
        _rig.LogActions().Count.Should().Be(logsBefore, "không nhật ký");
    }

    /// <summary>
    /// A-251: phần mềm chưa nối được với kênh bán ⇒ BẬT bị từ chối dưới ô công tắc, KHÔNG ghi, KHÔNG nhật ký, mốc không đổi — kể cả gọi thẳng API. Bỏ guard <c>enabled &amp;&amp; !_channelAvailable</c> ⇒ ca này ĐỎ.
    /// </summary>
    [Fact]
    public async Task ChuaNoiDuocKenh_BatBiTuChoiDuoiOCongTac_KhongGhi_KhongNhatKy()
    {
        using var rig = new HotelServiceRig(channelAvailable: false);
        var id = await rig.CreateAsync();
        var stamp = rig.Stamp(id);
        var logsBefore = rig.LogActions().Count;

        var on = await rig.ChannelSyncAsync(Command(id, true, "bật thử"));

        (on.Status, on.Message, on.Field).Should().Be((false, HotelRules.ChannelSyncUnavailableMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled)), rig.Errors);
        rig.Rows("SELECT IFNULL(ChannelSyncEnabled, 0) FROM Hotel").Should().Equal("0");
        rig.Stamp(id).Should().Be(stamp, "không đẩy mốc");
        rig.LogActions().Count.Should().Be(logsBefore, "không nhật ký");
    }

    /// <summary>A-251: khách sạn đã bật từ trước vẫn TẮT được khi phần mềm chưa nối được với kênh; tắt xong thì không bật lại được.</summary>
    [Fact]
    public async Task ChuaNoiDuocKenh_KhachSanDangBat_VanTatDuoc_TatXongKhongBatLaiDuoc()
    {
        using var rig = new HotelServiceRig(channelAvailable: false);
        var id = await rig.CreateAsync();
        rig.Execute($"UPDATE Hotel SET ChannelSyncEnabled = 1 WHERE Id = {id}");
        rig.Db.ChangeTracker.Clear();

        var off = await rig.ChannelSyncAsync(Command(id, false, "chưa có kết nối thật"));

        off.Status.Should().BeTrue(off.Message + rig.Errors);
        rig.Rows("SELECT ChannelSyncEnabled FROM Hotel").Should().Equal("0");
        (await rig.ChannelSyncAsync(Command(id, true, "bật lại"))).Message.Should().Be(HotelRules.ChannelSyncUnavailableMessage);
    }

    /// <summary>A-251: giao diện biết có bật được hay không từ <c>ChannelSyncAvailable</c> của GetById và của phản hồi ghi, không tự đoán.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BanGhiTraVe_NoiRoBatDuocHayKhong(bool available)
    {
        using var rig = new HotelServiceRig(channelAvailable: available);
        var id = await rig.CreateAsync();

        (await rig.Service.GetById(id)).Data!.ChannelSyncAvailable.Should().Be(available);
        (await rig.ChannelSyncAsync(Command(id, false))).Data!.ChannelSyncAvailable.Should().Be(available);
    }

    /// <summary>R-16-01-3: bản đăng ký THẬT của module suy «đã nối được với kênh» từ tài khoản Hotel Link của máy chủ — thiếu một trong ba giá trị là chưa.</summary>
    [Theory]
    [InlineData(null, null, false)]
    [InlineData("tai-khoan-thu", null, false)]
    [InlineData(null, "mat-khau-thu", false)]
    [InlineData("tai-khoan-thu", "mat-khau-thu", true)]
    public void DangKyThatCuaModule_NoiDuocKenhKhiCoTaiKhoan(string? userName, string? password, bool available)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Pms:HotelLink:UserName"] = userName, ["Pms:HotelLink:Password"] = password })
            .Build();
        using var provider = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddPmsModule().BuildServiceProvider();

        provider.GetRequiredService<IOptions<ChannelConnectionOptions>>().Value.Available.Should().Be(available);
    }

    /// <summary>A-143 (dev chốt 2026-12-03): lệnh ChannelSync mang mốc khoá lạc quan BẮT BUỘC — bỏ trường / null ⇒ lỗi kiểm lệnh dưới khoá ExpectedUpdatedDate, không bỏ qua kiểm mốc.</summary>
    [Theory]
    [InlineData("{\"id\":1,\"channelSyncEnabled\":true,\"channelSyncReason\":\"bật\"}")]
    [InlineData("{\"id\":1,\"channelSyncEnabled\":true,\"channelSyncReason\":\"bật\",\"expectedUpdatedDate\":null}")]
    public void LenhThieuMoc_BiTuChoiOKiemLenh(string json)
    {
        var command = Newtonsoft.Json.JsonConvert.DeserializeObject<HotelChannelSyncCommand>(json)!;
        var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new System.ComponentModel.DataAnnotations.ValidationContext(command), errors, validateAllProperties: true);

        command.ExpectedUpdatedDate.Should().BeNull();
        var error = errors.Should().ContainSingle().Which;
        error.MemberNames.Should().ContainSingle().Which.Should().Be(nameof(HotelChannelSyncCommand.ExpectedUpdatedDate));
        error.ErrorMessage.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage);
    }
}
