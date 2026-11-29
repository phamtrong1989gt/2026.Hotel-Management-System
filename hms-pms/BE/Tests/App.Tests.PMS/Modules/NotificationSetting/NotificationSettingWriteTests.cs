using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>Hành vi xem + Lưu tham số gửi thông báo (R-14-03-1, 21, 24…26, 31, 32, 35): một hàng mỗi khách sạn, xác nhận cảnh báo, nhật ký, hoàn tác, khách sạn chéo.</summary>
public sealed class NotificationSettingWriteTests : IDisposable
{
    private readonly NotificationSettingRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ChuaCoHang_XemRaMacDinh_KhongGhiGi()
    {
        var result = await _rig.Request().Service.GetSettingAsync();

        result.Status.Should().BeTrue();
        result.Data.IsDefault.Should().BeTrue();
        result.Data.HotelName.Should().Be("Khách sạn Một");
        result.Data.HotelId.Should().Be(1);
        result.Data.Should().BeEquivalentTo(new
        {
            GroupThreshold = 5, RetryCount = 3, RetryIntervalMinutes = 15, RetryWindowHours = 24,
            BatchWaitRetryCount = 5, BatchWaitMinutes = 2, ScanIntervalMinutes = 15, AddressRetentionDays = 3650, SendChannelOrderNotices = false,
        });
        result.Data.Defaults.AddressRetentionDays.Should().Be(3650);
        _rig.SettingCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
    }

    [Fact]
    public async Task LuuDau_TaoHang_CotThoiGianChoNhanMacDinhCuaCsdl_NhatKySoVoiMacDinh()
    {
        var command = NotificationSettingRig.Command();
        command.GroupThreshold = "10";
        command.RetryCount = "0";

        var result = await _rig.Request().Service.Edit(command);

        result.Status.Should().BeTrue();
        result.Data.ResultCode.Should().Be("OK");
        result.Data.Item!.IsDefault.Should().BeFalse();
        _rig.Row(1).Should().Be("10|0|15|24|5|2|15|3650|0");
        _rig.Base.Rows("SELECT ProviderTimeoutSeconds, CreatedUser, COALESCE(UpdatedUser, -1) FROM \"NotificationHotelSetting\"")
            .Should().Equal($"30|{NotificationSettingRig.ActorId}|-1");
        _rig.LogLines().Should().Equal("Ngưỡng gộp đơn đoàn: 5 → 10", "Số lần thử lại: 3 → 0");
        _rig.LogTargets().Should().Equal($"{_rig.Base.Count("SELECT Id FROM \"NotificationHotelSetting\"")}|{NotificationSettingRig.Dept1}");
    }

    [Fact]
    public async Task LuuDau_GiuMacDinh_VanTaoHang_MotDong()
    {
        var result = await _rig.Request().Service.Edit(NotificationSettingRig.Command());

        result.Status.Should().BeTrue();
        _rig.SettingCount().Should().Be(1);
        _rig.LogLines().Should().Equal("Tạo tham số gửi thông báo (giữ mặc định)");
    }

    [Fact]
    public async Task Sua_CapNhatHangCu_KhongBaoGioGhiThoiGianCho()
    {
        await _rig.Request().Service.Edit(NotificationSettingRig.Command());
        _rig.Base.Execute("UPDATE \"NotificationHotelSetting\" SET ProviderTimeoutSeconds = 77");
        var command = NotificationSettingRig.Command();
        command.BatchWaitMinutes = "9";
        command.SendChannelOrderNotices = true;
        var request = _rig.Request();

        var result = await request.Service.Edit(command);

        result.Status.Should().BeTrue();
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("5|3|15|24|5|9|15|3650|1");
        _rig.Base.Count("SELECT ProviderTimeoutSeconds FROM \"NotificationHotelSetting\"").Should().Be(77);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"NotificationHotelSetting\" WHERE UpdatedUser = {NotificationSettingRig.ActorId} AND UpdatedDate IS NOT NULL").Should().Be(1);
        _rig.LogLines().Skip(1).Should().Equal("Giãn cách chờ gộp lô (phút): 2 → 9", "Gửi cả thông báo giao dịch cho đơn kênh bán: Tắt → Bật");
        // Chốt ở model: kể cả khi mọi cột bị đánh dấu đã đổi (Update một thực thể rời), cột này không vào lệnh UPDATE.
        request.Db.Model.FindEntityType(typeof(NotificationHotelSetting))!.FindProperty(nameof(NotificationHotelSetting.ProviderTimeoutSeconds))!
            .GetAfterSaveBehavior().Should().Be(PropertySaveBehavior.Ignore);
    }

    [Fact]
    public async Task LuuLaiKhongDoi_KhongGhiHang_KhongThemNhatKy()
    {
        await _rig.Request().Service.Edit(NotificationSettingRig.Command());

        var result = await _rig.Request().Service.Edit(NotificationSettingRig.Command());

        result.Status.Should().BeTrue();
        result.Data.Item!.IsDefault.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"NotificationHotelSetting\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task GiaTriSai_KhongGhi_LoiDuoiDungO()
    {
        var command = NotificationSettingRig.Command();
        command.ScanIntervalMinutes = "61";

        var result = await _rig.Request().Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Field.Should().Be("ScanIntervalMinutes");
        result.Message.Should().Be("Giá trị Chu kỳ quét (phút) phải từ 5 đến 60");
        _rig.SettingCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
    }

    [Fact]
    public async Task KiemCheoThuLai_ChanDuCoCoXacNhan_KhongGhi()
    {
        var command = NotificationSettingRig.Command();
        command.RetryCount = "10";
        command.RetryWindowHours = "1";
        command.ConfirmScanInterval = true;
        command.ConfirmAddressRetention = true;

        var result = await _rig.Request().Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại");
        result.Data.ResultCode.Should().Be("RETRY_WINDOW_EXCEEDED");
        _rig.SettingCount().Should().Be(0);
    }

    [Fact]
    public async Task HaHanLuu_ChuaXacNhan_NeuSoDongCuaKhachSan_KhongGhi_XacNhanThiGhi_KhongCheDongNao()
    {
        _rig.SeedSendLog(1, ageDays: 400);
        _rig.SeedSendLog(1, ageDays: 91);
        _rig.SeedSendLog(1, ageDays: 89);                         // còn trong hạn mới
        _rig.SeedSendLog(1, ageDays: 400, masked: true);          // đã che
        _rig.SeedSendLog(1, ageDays: 400, address: null);         // không địa chỉ
        _rig.SeedSendLog(1, ageDays: 400, address: "");
        _rig.SeedSendLog(2, ageDays: 400);                        // khách sạn khác
        var command = NotificationSettingRig.Command();
        command.AddressRetentionDays = "90";
        command.ConfirmScanInterval = true;                       // cờ của cảnh báo KHÁC không thay được

        var refused = await _rig.Request().Service.Edit(command);

        refused.Status.Should().BeFalse();
        refused.Data.ResultCode.Should().Be("CONFIRM_REQUIRED");
        refused.Data.Item.Should().BeNull();
        refused.Data.Warnings.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Code = "ADDRESS_RETENTION",
            Message = "2 dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy",
        });
        _rig.SettingCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();

        command.ConfirmAddressRetention = true;
        var saved = await _rig.Request().Service.Edit(command);

        saved.Status.Should().BeTrue();
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|90|0");
        _rig.Base.Count("SELECT COUNT(*) FROM \"NotificationLog\" WHERE IsAddressMasked = 1").Should().Be(1, "việc che thuộc F-14-04");
    }

    [Fact]
    public async Task HaHanLuu_SoVoiGiaTriDaLuu_TangThiKhongHoi_GiamThiHoiKeCaKhongDong()
    {
        var command = NotificationSettingRig.Command();
        command.AddressRetentionDays = "365";
        command.ConfirmAddressRetention = true;
        await _rig.Request().Service.Edit(command);

        var raise = NotificationSettingRig.Command();
        raise.AddressRetentionDays = "400";
        (await _rig.Request().Service.Edit(raise)).Status.Should().BeTrue("tăng so với 365 đang lưu, dù thấp hơn mặc định");

        var lower = NotificationSettingRig.Command();
        lower.AddressRetentionDays = "399";
        var refused = await _rig.Request().Service.Edit(lower);

        refused.Status.Should().BeFalse();
        refused.Message.Should().Be("0 dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy");
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|400|0");
    }

    [Fact]
    public async Task ChuKyQuet_LayQuyTacNhoNhatDangBatCuaKhachSan_PhaiXacNhan()
    {
        _rig.SeedRule(1, NotificationTriggerCodes.CheckOutReminder, 40);
        _rig.SeedRule(1, NotificationTriggerCodes.HoldUntilAlert, 25);
        _rig.SeedRule(1, NotificationTriggerCodes.CheckOutReminder, 6, active: false, channel: 1);   // đang tắt
        _rig.SeedRule(1, NotificationTriggerCodes.CheckInReminder, 1);                               // loại ngày, không phải loại phút
        _rig.SeedRule(2, NotificationTriggerCodes.HoldUntilAlert, 7);                                // khách sạn khác

        var refused = await _rig.Request().Service.Edit(NotificationSettingRig.Command());

        refused.Status.Should().BeFalse();
        refused.Data.ResultCode.Should().Be("CONFIRM_REQUIRED");
        refused.Data.Warnings.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Code = "SCAN_INTERVAL",
            Message = "Chu kỳ quét 15 phút lớn hơn một nửa số phút nhắc 25 của quy tắc Nhắc hạn giữ phòng, nhắc có thể trễ hoặc bị bỏ lỡ",
        });
        _rig.SettingCount().Should().Be(0);

        var fine = NotificationSettingRig.Command();
        fine.ScanIntervalMinutes = "12";   // 24 ≤ 25
        (await _rig.Request().Service.Edit(fine)).Status.Should().BeTrue();

        var confirmed = NotificationSettingRig.Command();
        confirmed.ConfirmScanInterval = true;
        (await _rig.Request().Service.Edit(confirmed)).Status.Should().BeTrue();
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|3650|0");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task HaiCanhBao_ThieuMotCo_TraCaHai_KhongGhi(bool confirmScan, bool confirmRetention)
    {
        _rig.SeedRule(1, NotificationTriggerCodes.CheckOutReminder, 20);
        var command = NotificationSettingRig.Command();
        command.AddressRetentionDays = "180";
        command.ConfirmScanInterval = confirmScan;
        command.ConfirmAddressRetention = confirmRetention;

        var refused = await _rig.Request().Service.Edit(command);

        refused.Status.Should().BeFalse();
        refused.Data.Warnings.Select(x => x.Code).Should().Equal("SCAN_INTERVAL", "ADDRESS_RETENTION");
        _rig.SettingCount().Should().Be(0);

        command.ConfirmScanInterval = true;
        command.ConfirmAddressRetention = true;
        (await _rig.Request().Service.Edit(command)).Status.Should().BeTrue();
        _rig.SettingCount().Should().Be(1);
    }

    [Fact]
    public async Task NguoiKhacNangHanXenGiua_LenhThanhHaHanChuaXacNhan_KhongGhi()
    {
        var first = NotificationSettingRig.Command();
        first.AddressRetentionDays = "200";
        first.ConfirmAddressRetention = true;
        await _rig.Request().Service.Edit(first);

        var command = NotificationSettingRig.Command();
        command.AddressRetentionDays = "200";   // lúc kiểm cảnh báo: bằng giá trị đang lưu
        command.GroupThreshold = "9";
        var request = _rig.Request(beforeTransaction: () => _rig.Base.Execute("UPDATE \"NotificationHotelSetting\" SET AddressRetentionDays = 3000"));

        var result = await request.Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("CONFIRM_REQUIRED");
        result.Data.Warnings.Select(x => x.Code).Should().Equal("ADDRESS_RETENTION");
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|3000|0");
    }

    [Fact]
    public async Task NguoiKhacDoiHanHaiLanXenGiua_TinhLaiKhongConGiDeXacNhan_BaoTaiLai_KhongTraYeuCauRong()
    {
        var first = NotificationSettingRig.Command();
        first.AddressRetentionDays = "200";
        first.ConfirmAddressRetention = true;
        await _rig.Request().Service.Edit(first);

        var command = NotificationSettingRig.Command();
        command.AddressRetentionDays = "200";
        command.GroupThreshold = "9";
        // Nâng hạn trước giao dịch (kiểm trong giao dịch thành «hạ hạn chưa xác nhận») rồi hạ lại ngay sau giao dịch (tính lại không còn cảnh báo nào).
        var request = _rig.Request(
            beforeTransaction: () => _rig.Base.Execute("UPDATE \"NotificationHotelSetting\" SET AddressRetentionDays = 3000"),
            afterTransaction: () => _rig.Base.Execute("UPDATE \"NotificationHotelSetting\" SET AddressRetentionDays = 200"));

        var result = await request.Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Tham số vừa được người khác lưu, vui lòng tải lại rồi lưu lại.");
        result.Data.Should().BeNull("không có gì để xác nhận thì không trả CONFIRM_REQUIRED rỗng");
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|200|0");
    }

    [Fact]
    public async Task HangBiDoiGiuaLucNapVaLucLuu_LoiDongThoiCuaEf_BaoTaiLai_KhongGhi()
    {
        await _rig.Request().Service.Edit(NotificationSettingRig.Command());
        var command = NotificationSettingRig.Command();
        command.GroupThreshold = "9";

        var result = await _rig.Request(logOverride: BrokenLog(new DbUpdateConcurrencyException("hàng đã đổi")).Object).Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Tham số vừa được người khác lưu, vui lòng tải lại rồi lưu lại.");
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|3650|0");
    }

    [Fact]
    public async Task NhatKy_GhiGopMotLan_CungIdHang_TenDoiTuongTrong()
    {
        var batches = new List<IReadOnlyCollection<LogLine>>();
        var spy = new Mock<ILogService>();
        spy.Setup(x => x.AddLogsAsync(It.IsAny<IReadOnlyCollection<LogLine>>()))
            .Callback<IReadOnlyCollection<LogLine>>(batches.Add)
            .Returns(Task.CompletedTask);
        var command = NotificationSettingRig.Command();
        command.GroupThreshold = "9";
        command.BatchWaitMinutes = "7";

        await _rig.Request(logOverride: spy.Object).Service.Edit(command);

        var id = _rig.Base.Count("SELECT Id FROM \"NotificationHotelSetting\"").ToString();
        batches.Should().ContainSingle().Which.Should().Equal(
            new LogLine(string.Empty, id, "Ngưỡng gộp đơn đoàn: 5 → 9"),
            new LogLine(string.Empty, id, "Giãn cách chờ gộp lô (phút): 2 → 7"));
        spy.Invocations.Should().ContainSingle("không ghi thêm từng dòng");
    }

    private static Mock<ILogService> BrokenLog(Exception failure)
    {
        var broken = new Mock<ILogService>();
        broken.Setup(x => x.AddLogsAsync(It.IsAny<IReadOnlyCollection<LogLine>>())).ThrowsAsync(failure);
        return broken;
    }

    [Fact]
    public async Task GhiNhatKyLoi_HoanTacCaGiaoDich_TaoMoiVaCapNhat()
    {
        var broken = BrokenLog(new InvalidOperationException("log hỏng"));

        var first = await _rig.Request(logOverride: broken.Object).Service.Edit(NotificationSettingRig.Command());

        first.Status.Should().BeFalse();
        _rig.SettingCount().Should().Be(0);

        await _rig.Request().Service.Edit(NotificationSettingRig.Command());
        var change = NotificationSettingRig.Command();
        change.BatchWaitMinutes = "8";

        var second = await _rig.Request(logOverride: broken.Object).Service.Edit(change);

        second.Status.Should().BeFalse();
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|3650|0");
        _rig.Base.Count("SELECT COUNT(*) FROM \"NotificationHotelSetting\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);
    }

    [Fact]
    public async Task NguoiKhacChenHangGiuaDocVaLuu_BaoXungDot_DungMotHang()
    {
        await _rig.Request().Service.Edit(NotificationSettingRig.Command());
        var command = NotificationSettingRig.Command();
        command.GroupThreshold = "99";

        var result = await _rig.Request(staleReadForWrite: true).Service.Edit(command);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Tham số vừa được người khác lưu, vui lòng tải lại rồi lưu lại.");
        _rig.SettingCount().Should().Be(1);
        _rig.Row(1).Should().Be("5|3|15|24|5|2|15|3650|0", "hàng của người khác giữ nguyên");
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task KhachSanCheo_MoiKhachSanMotHang_KhongDungHangCuaNhau()
    {
        var one = NotificationSettingRig.Command();
        one.GroupThreshold = "20";
        await _rig.Request(NotificationSettingRig.Dept1).Service.Edit(one);

        var viewTwo = await _rig.Request(NotificationSettingRig.Dept2).Service.GetSettingAsync();
        viewTwo.Data.IsDefault.Should().BeTrue("hàng của khách sạn 1 không được lộ sang khách sạn 2");
        viewTwo.Data.GroupThreshold.Should().Be(5);
        viewTwo.Data.HotelId.Should().Be(2);

        var two = NotificationSettingRig.Command();
        two.GroupThreshold = "30";
        (await _rig.Request(NotificationSettingRig.Dept2).Service.Edit(two)).Status.Should().BeTrue();

        _rig.SettingCount().Should().Be(2);
        _rig.Row(1).Should().Be("20|3|15|24|5|2|15|3650|0");
        _rig.Row(2).Should().Be("30|3|15|24|5|2|15|3650|0");
    }

    [Fact]
    public async Task KhachSanKhongCon_DuLieuKhongTonTai()
    {
        _rig.Base.Execute("DELETE FROM \"Hotel\" WHERE Id = 1");

        var view = await _rig.Request().Service.GetSettingAsync();
        var save = await _rig.Request().Service.Edit(NotificationSettingRig.Command());

        view.Status.Should().BeFalse();
        view.Message.Should().Be("Dữ liệu không tồn tại");
        save.Status.Should().BeFalse();
        save.Message.Should().Be("Dữ liệu không tồn tại");
        _rig.SettingCount().Should().Be(0);
    }
}
