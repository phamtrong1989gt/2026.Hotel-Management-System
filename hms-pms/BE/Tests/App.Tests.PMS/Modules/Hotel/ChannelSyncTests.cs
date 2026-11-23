using System.Globalization;
using App.Modules.PMS.Application.Command;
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

        var response = await _rig.Service.ChannelSync(command);

        response.Status.Should().BeFalse();
        response.Field.Should().Be("ChannelSyncReason");
        Cell("ChannelSyncEnabled").Should().BeEmpty("không ghi");
        _rig.LogActions().Count.Should().Be(logsBefore);
    }

    [Fact]
    public async Task LyDo501KyTu_TuChoi_500KyTu_ChapNhan_KhoangTrangDauCuoiKhongTinh()
    {
        var id = await _rig.CreateAsync();

        var tooLong = await _rig.Service.ChannelSync(Command(id, true, new string('x', 501)));
        tooLong.Status.Should().BeFalse();
        tooLong.Field.Should().Be("ChannelSyncReason");
        Cell("ChannelSyncEnabled").Should().BeEmpty();

        var padded = await _rig.Service.ChannelSync(Command(id, true, "  " + new string('x', 500) + "  "));
        padded.Status.Should().BeTrue(padded.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().Be("1", "500 ký tự sau khi bỏ khoảng trắng đầu / cuối là hợp lệ");
    }

    [Fact]
    public async Task GiaTriBangHienCo_ThanhCong_KhongGhi_KhongNhatKy_KhongDoiThoiDiem()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;

        var offWhenBlank = await _rig.Service.ChannelSync(Command(id, false));   // cột trống đọc là Tắt ⇒ «Tắt» = bằng hiện có

        offWhenBlank.Status.Should().BeTrue(offWhenBlank.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().BeEmpty("không ghi");
        Cell("ChannelSyncChangedAt").Should().BeEmpty();
        Cell("UpdatedDate").Should().BeEmpty();
        _rig.LogActions().Count.Should().Be(logsBefore);

        (await _rig.Service.ChannelSync(Command(id, true))).Status.Should().BeTrue();
        var changedAt = Cell("ChannelSyncChangedAt");
        var logsAfterOn = _rig.LogActions().Count;
        changedAt.Should().NotBeEmpty();

        var onAgain = await _rig.Service.ChannelSync(Command(id, true, "bật lần nữa"));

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

        var response = await _rig.Service.ChannelSync(Command(id, true, "  Khách bán qua Hotel Link  "));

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

        var off = await _rig.Service.ChannelSync(Command(id, false, "dừng"));
        off.Status.Should().BeTrue();
        Cell("ChannelSyncEnabled").Should().Be("0", "tắt cũng đổi cột + thời điểm (cả bật lẫn tắt)");
        _rig.LogActions().Skip(logsBefore).Should().HaveCount(4);
    }

    [Fact]
    public async Task KhachSanKhongConLai_DuLieuKhongTonTai_KhachSanNgungVanTatDuoc()
    {
        (await _rig.Service.ChannelSync(Command(999, true))).Message.Should().Be("Dữ liệu không tồn tại");

        var id = await _rig.CreateAsync();
        (await _rig.Service.ChannelSync(Command(id, true))).Status.Should().BeTrue();
        // khách sạn Ngừng sử dụng: kênh bán phải tắt trước khi ngừng (R-02-01-38) nên đường «ngừng rồi tắt» chỉ có với dữ liệu có trước — thử bằng SQL thô: ngừng sử dụng khi công tắc vẫn bật.
        _rig.Execute($"UPDATE Hotel SET Status = 0 WHERE Id = {id}");

        var off = await _rig.Service.ChannelSync(Command(id, false, "tắt khi đã ngừng"));

        off.Status.Should().BeTrue("dùng được cả khi khách sạn Ngừng sử dụng — để tắt (OQ-M02-040): " + off.Message + _rig.Errors);
        Cell("ChannelSyncEnabled").Should().Be("0");
    }
}
