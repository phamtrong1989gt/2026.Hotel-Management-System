using App.Modules.PMS.Application;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>Hành vi xem + Lưu cấu hình khai báo (R-07-05-1, 2, 3, 10, 18…21): một hàng mỗi khách sạn, nhật ký, <c>RequestId</c>, hoàn tác, khách sạn chéo.</summary>
public sealed class DeclarationSettingWriteTests : IDisposable
{
    private readonly DeclarationSettingRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ChuaCoHang_XemRaMacDinh_KhongGhiGi()
    {
        var result = await _rig.Request().Service.GetSettingAsync();

        result.Status.Should().BeTrue();
        result.Data.IsDefault.Should().BeTrue();
        result.Data.HotelName.Should().Be("Khách sạn Một");
        result.Data.Should().BeEquivalentTo(new
        {
            DomesticCutoffTime = "23:00", DomesticNextDayDeadlineTime = "08:00", ForeignDeadlineHours = 12,
            ExportFileRetentionHours = 4, RecordRetentionYears = 10, NoIdAgeThreshold = 12, FormatCode = (string?)null,
        });
        result.Data.Defaults.DomesticCutoffTime.Should().Be("23:00");
        result.Data.FormatOptions.Should().ContainSingle();
        _rig.SettingCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
    }

    [Fact]
    public async Task LuuDau_KhongDoiO_TaoHang_MotDongGiuMacDinh()
    {
        var result = await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));

        result.Status.Should().BeTrue();
        result.Data.ResultCode.Should().Be("OK");
        result.Data.Item!.IsDefault.Should().BeFalse();
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("23:00:00|08:00:00|12|4|10|12|-");
        _rig.Base.Rows("SELECT CreatedUser, COALESCE(UpdatedUser, -1) FROM \"StayDeclarationSetting\"").Should().Equal($"{DeclarationSettingRig.ActorId}|-1");
        _rig.LogLines().Should().Equal("Tạo cấu hình khai báo lưu trú (giữ mặc định)");
        _rig.LogTargets().Should().Equal($"{_rig.Base.Count("SELECT Id FROM \"StayDeclarationSetting\"")}|{DeclarationSettingRig.Dept1}");
        _rig.RequestCount().Should().Be(1);

        var view = await _rig.Request().Service.GetSettingAsync();
        view.Data.IsDefault.Should().BeFalse();
    }

    [Fact]
    public async Task LuuDau_CoDoi_NhatKySoVoiMacDinh_VaNguongTuoi0LuuDung()
    {
        var command = DeclarationSettingRig.Command("r1");
        command.ForeignDeadlineHours = 24;
        command.NoIdAgeThreshold = 0;

        await _rig.Request().Service.Edit(command);

        _rig.Row(1).Should().Be("23:00:00|08:00:00|24|4|10|0|-");
        _rig.LogLines().Should().Equal("Số giờ hạn khách nước ngoài: 12 → 24", "Ngưỡng tuổi không cần số giấy tờ: 12 → 0");
    }

    [Fact]
    public async Task LuuLanHai_CapNhat_KhongTaoHangThuHai_NhatKyChiThamSoDoi()
    {
        await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));
        var created = _rig.Base.Rows("SELECT Id, CreatedDate, CreatedUser FROM \"StayDeclarationSetting\"").Single();
        var command = DeclarationSettingRig.Command("r2");
        command.DomesticCutoffTime = "22:00";
        command.RecordRetentionYears = 20;

        var result = await _rig.Request().Service.Edit(command);

        result.Status.Should().BeTrue();
        result.Data.Item!.DomesticCutoffTime.Should().Be("22:00");
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("22:00:00|08:00:00|12|4|20|12|-");
        _rig.Base.Rows("SELECT Id, CreatedDate, CreatedUser FROM \"StayDeclarationSetting\"").Single().Should().Be(created);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"StayDeclarationSetting\" WHERE UpdatedUser = {DeclarationSettingRig.ActorId} AND UpdatedDate IS NOT NULL").Should().Be(1);
        _rig.LogLines().Skip(1).Should().Equal("Giờ hạn khách Việt Nam trong ngày: 23:00 → 22:00", "Số năm lưu hồ sơ: 10 → 20");
    }

    [Fact]
    public async Task LuuLai_KhongDoi_DongDauCapNhat_KhongThemNhatKy()
    {
        await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));

        var result = await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r2"));

        result.Status.Should().BeTrue();
        _rig.SettingCount().Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"StayDeclarationSetting\" WHERE UpdatedDate IS NOT NULL").Should().Be(1);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));
        var again = DeclarationSettingRig.Command("r1");
        again.ForeignDeadlineHours = 48;

        var result = await _rig.Request().Service.Edit(again);

        result.Status.Should().BeTrue();
        result.Data.IsDuplicate.Should().BeTrue();
        result.Data.ResultCode.Should().Be("ERR-DUP");
        result.Data.Item!.ForeignDeadlineHours.Should().Be(12);
        _rig.Row(1).Should().Be("23:00:00|08:00:00|12|4|10|12|-");
        _rig.LogLines().Should().HaveCount(1);
        _rig.RequestCount().Should().Be(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ThieuRequestId_TuChoi(string requestId)
    {
        var result = await _rig.Request().Service.Edit(DeclarationSettingRig.Command(requestId));

        result.Status.Should().BeFalse();
        result.Field.Should().Be("RequestId");
        _rig.SettingCount().Should().Be(0);
    }

    [Fact]
    public async Task GiaTriSai_KhongGhi_KhongGiuRequestId_SuaRoiGuiLaiDuoc()
    {
        var bad = DeclarationSettingRig.Command("r1");
        bad.DomesticNextDayDeadlineTime = "23:00";

        var refused = await _rig.Request().Service.Edit(bad);

        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("DomesticNextDayDeadlineTime");
        refused.Message.Should().Be("Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày");
        _rig.SettingCount().Should().Be(0);
        _rig.RequestCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();

        var fixedResult = await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));
        fixedResult.Status.Should().BeTrue();
        fixedResult.Data.IsDuplicate.Should().BeFalse();
    }

    [Fact]
    public async Task MaBoChuyenDoiLa_MayChuTuChoi()
    {
        var command = DeclarationSettingRig.Command("r1");
        command.FormatCode = "  CONG-AN  ";

        var result = await _rig.Request().Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Field.Should().Be("FormatCode");
        _rig.SettingCount().Should().Be(0);
    }

    [Fact]
    public async Task GhiNhatKyLoi_HoanTacCaGiaoDich_TaoMoiVaCapNhat()
    {
        var broken = new Mock<ILogService>();
        broken.Setup(x => x.AddLogAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<LogType>(), It.IsAny<bool>())).ThrowsAsync(new InvalidOperationException("log hỏng"));

        var first = await _rig.Request(logOverride: broken.Object).Service.Edit(DeclarationSettingRig.Command("r1"));

        first.Status.Should().BeFalse();
        _rig.SettingCount().Should().Be(0);
        _rig.RequestCount().Should().Be(0);

        await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r2"));
        var change = DeclarationSettingRig.Command("r3");
        change.ExportFileRetentionHours = 8;

        var second = await _rig.Request(logOverride: broken.Object).Service.Edit(change);

        second.Status.Should().BeFalse();
        _rig.Row(1).Should().Be("23:00:00|08:00:00|12|4|10|12|-");
        _rig.Base.Count("SELECT COUNT(*) FROM \"StayDeclarationSetting\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task HaiLenhCungRequestIdSongSong_BenThuaPhatLai_KhongGhi()
    {
        // Lần gửi song song commit dấu «OK» cùng RequestId ngay trước giao dịch của lần này ⇒ vỡ khoá chính khi ghi dấu ⇒ hoàn tác và phát lại.
        var request = _rig.Request(beforeTransaction: () => _rig.Base.SeedRaw("CommandRequest",
            ("HotelId", 1), ("RequestId", "r1"), ("ResultCode", "OK"), ("ResultJson", "{\"ResultCode\":\"OK\"}"), ("CreatedDate", "2026-01-01 00:00:00")));

        var result = await request.Service.Edit(DeclarationSettingRig.Command("r1"));

        result.Status.Should().BeTrue();
        result.Data.IsDuplicate.Should().BeTrue();
        _rig.SettingCount().Should().Be(0, "dòng cấu hình của bên thua bị hoàn tác cùng giao dịch");
        _rig.RequestCount().Should().Be(1);
    }

    [Fact]
    public async Task NguoiKhacChenHangGiuaDocVaLuu_BaoXungDot_DungMotHang_KhongGiuRequestId()
    {
        // Người khác commit hàng của khách sạn 1; yêu cầu này đã đọc «chưa có hàng» ⇒ chèn lần hai vỡ chỉ mục duy nhất UX_StayDeclarationSetting_HotelId lúc SaveChanges.
        _rig.Base.SeedRaw("StayDeclarationSetting",
            ("HotelId", 1), ("DomesticCutoffTime", "21:00:00"), ("DomesticNextDayDeadlineTime", "07:00:00"), ("ForeignDeadlineHours", 24),
            ("ExportFileRetentionHours", 2), ("RecordRetentionYears", 5), ("NoIdAgeThreshold", 6), ("FormatCode", null), ("CreatedDate", "2026-01-01 00:00:00"));
        var command = DeclarationSettingRig.Command("r1");
        command.ForeignDeadlineHours = 48;

        var result = await _rig.Request(staleFirstRead: true).Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Cấu hình vừa được người khác lưu, vui lòng tải lại rồi lưu lại.");
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("21:00:00|07:00:00|24|2|5|6|-", "hàng của người khác giữ nguyên");
        _rig.RequestCount().Should().Be(0, "xung đột KHÔNG lưu theo RequestId");
        _rig.LogLines().Should().BeEmpty();

        var again = await _rig.Request().Service.Edit(command);   // gửi lại cùng mã sau khi đọc đúng ⇒ cập nhật hàng hiện có
        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeFalse();
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("23:00:00|08:00:00|48|4|10|12|-");
    }

    [Fact]
    public async Task KhachSanCheo_MoiKhachSanMotHang_KhongDungHangCuaNhau()
    {
        var one = DeclarationSettingRig.Command("same");
        one.ForeignDeadlineHours = 24;
        await _rig.Request(DeclarationSettingRig.Dept1).Service.Edit(one);

        var viewTwo = await _rig.Request(DeclarationSettingRig.Dept2).Service.GetSettingAsync();
        viewTwo.Data.IsDefault.Should().BeTrue("hàng của khách sạn 1 không được lộ sang khách sạn 2");
        viewTwo.Data.ForeignDeadlineHours.Should().Be(12);

        var two = DeclarationSettingRig.Command("same");   // cùng RequestId ở khách sạn khác là ý định khác (khoá theo HotelId)
        two.ForeignDeadlineHours = 48;
        var saved = await _rig.Request(DeclarationSettingRig.Dept2).Service.Edit(two);

        saved.Data.IsDuplicate.Should().BeFalse();
        _rig.SettingCount().Should().Be(2);
        _rig.Row(1).Should().Be("23:00:00|08:00:00|24|4|10|12|-");
        _rig.Row(2).Should().Be("23:00:00|08:00:00|48|4|10|12|-");
    }

    [Fact]
    public async Task KhachSanKhongCon_DuLieuKhongTonTai()
    {
        _rig.Base.Execute("DELETE FROM \"Hotel\" WHERE Id = 1");

        var view = await _rig.Request().Service.GetSettingAsync();
        var save = await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r1"));

        view.Status.Should().BeFalse();
        view.Message.Should().Be("Dữ liệu không tồn tại");
        save.Status.Should().BeFalse();
        save.Message.Should().Be("Dữ liệu không tồn tại");
        _rig.SettingCount().Should().Be(0);
    }

    [Fact]
    public async Task Luu_KhongDoiHoSoKhaiBao()
    {
        _rig.SeedDeclaration(1, 1, customerId: 5, nationalityId: 2);
        const string snapshot = "SELECT Status, ContentVersion, COALESCE(DeadlineBasisAt, '-'), COALESCE(UpdatedDate, '-') FROM \"StayDeclaration\"";
        var before = _rig.Base.Rows(snapshot).Single();
        var command = DeclarationSettingRig.Command("r1");
        command.ForeignDeadlineHours = 1;

        await _rig.Request().Service.Edit(command);

        _rig.Base.Rows(snapshot).Single().Should().Be(before);
    }
}
