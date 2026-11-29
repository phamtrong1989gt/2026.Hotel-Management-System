using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>Luật thuần của tham số gửi thông báo (R-14-03-21…26, 32, 35): mặc định, khoảng từng ô, trống / không phải số nguyên, kiểm chéo, cảnh báo, nhật ký.</summary>
public sealed class NotificationSettingRulesTests
{
    [Fact]
    public void MacDinh_HopLe_DungChinGiaTri()
    {
        var error = NotificationSettingRules.Validate(NotificationSettingRig.Command(), out var values);

        error.Should().BeNull();
        values.Should().Be(NotificationSettingDefaults.Values);
        values.Should().Be(new NotificationSettingValues(5, 3, 15, 24, 5, 2, 15, 3650, false));
        NotificationSettingRules.ExceedsRetryWindow(values).Should().BeFalse();
    }

    [Theory]
    [InlineData(nameof(EditNotificationSettingCommand.GroupThreshold), "Ngưỡng gộp đơn đoàn", 2, 500)]
    [InlineData(nameof(EditNotificationSettingCommand.RetryCount), "Số lần thử lại", 0, 10)]
    [InlineData(nameof(EditNotificationSettingCommand.RetryIntervalMinutes), "Giãn cách thử lại (phút)", 1, 1440)]
    [InlineData(nameof(EditNotificationSettingCommand.RetryWindowHours), "Tuổi tối đa của chuỗi thử lại (giờ)", 1, 168)]
    [InlineData(nameof(EditNotificationSettingCommand.BatchWaitRetryCount), "Số lần giao lại khi chờ gộp lô", 1, 20)]
    [InlineData(nameof(EditNotificationSettingCommand.BatchWaitMinutes), "Giãn cách chờ gộp lô (phút)", 1, 60)]
    [InlineData(nameof(EditNotificationSettingCommand.ScanIntervalMinutes), "Chu kỳ quét (phút)", 5, 60)]
    [InlineData(nameof(EditNotificationSettingCommand.AddressRetentionDays), "Hạn lưu địa chỉ nhận (ngày)", 90, 3650)]
    public void KhoangTungO_HaiDauDuocNhan_NgoaiKhoangBaoDungOVaCau(string field, string label, int min, int max)
    {
        var property = typeof(EditNotificationSettingCommand).GetProperty(field)!;
        foreach (var ok in new[] { min, max })
        {
            var command = NotificationSettingRig.Command();
            property.SetValue(command, ok.ToString());
            NotificationSettingRules.Validate(command, out _).Should().BeNull($"{field} = {ok} hợp lệ");
        }

        foreach (var bad in new[] { min - 1, max + 1 })
        {
            var command = NotificationSettingRig.Command();
            property.SetValue(command, bad.ToString());
            NotificationSettingRules.Validate(command, out _).Should()
                .Be(new NotificationSettingInputError(field, $"Giá trị {label} phải từ {min} đến {max}"));
        }
    }

    [Theory]
    [InlineData(null, "Giá trị Số lần thử lại không được để trống")]
    [InlineData("", "Giá trị Số lần thử lại không được để trống")]
    [InlineData("   ", "Giá trị Số lần thử lại không được để trống")]
    [InlineData("1.5", "Giá trị Số lần thử lại phải là số nguyên")]
    [InlineData("2,5", "Giá trị Số lần thử lại phải là số nguyên")]
    [InlineData("abc", "Giá trị Số lần thử lại phải là số nguyên")]
    [InlineData("1e1", "Giá trị Số lần thử lại phải là số nguyên")]
    public void TrongHoacKhongPhaiSoNguyen_BaoDungCau(string? raw, string message)
    {
        var command = NotificationSettingRig.Command();
        command.RetryCount = raw;

        NotificationSettingRules.Validate(command, out _).Should()
            .Be(new NotificationSettingInputError(nameof(EditNotificationSettingCommand.RetryCount), message));
    }

    [Fact]
    public void ThieuCongTac_TuChoi_VaLoiDauTienTheoThuTuO()
    {
        var command = NotificationSettingRig.Command();
        command.SendChannelOrderNotices = null;
        NotificationSettingRules.Validate(command, out _)!.Field.Should().Be("SendChannelOrderNotices");

        command.BatchWaitMinutes = "0";
        command.GroupThreshold = "1";
        NotificationSettingRules.Validate(command, out _)!.Field.Should().Be("GroupThreshold", "báo ô đứng trước trên màn");
    }

    [Fact]
    public void JsonSoVaChu_DenDuocMayChu_KhongVoGiaiMa()
    {
        // Gọi thẳng API (R-14-03-23): JSON số nguyên, số thập phân và chữ đều vào được lệnh để máy chủ trả đúng câu.
        var command = JsonConvert.DeserializeObject<EditNotificationSettingCommand>(
            """{"groupThreshold":7,"retryCount":1.5,"retryIntervalMinutes":"abc","sendChannelOrderNotices":true}""")!;

        command.GroupThreshold.Should().Be("7");
        command.RetryCount.Should().Be("1.5");
        command.RetryIntervalMinutes.Should().Be("abc");
        command.SendChannelOrderNotices.Should().BeTrue();
        command.ConfirmScanInterval.Should().BeNull("không gửi cờ = chưa xác nhận");
        command.ConfirmAddressRetention.Should().BeNull();
        NotificationSettingRules.Validate(command, out _)!.Message.Should().Be("Giá trị Số lần thử lại phải là số nguyên");
    }

    [Theory]
    [InlineData(4, 345, 15, 24, false)]   // 4 × 360 = 1440 phút = đúng 24 giờ ⇒ được
    [InlineData(4, 346, 15, 24, true)]    // 4 × 361 = 1444 > 1440
    [InlineData(4, 345, 16, 24, true)]    // chu kỳ quét cũng tính (D91)
    [InlineData(0, 1440, 60, 1, false)]   // không tự thử lại ⇒ không bao giờ vượt
    [InlineData(10, 1440, 60, 168, true)]
    public void KiemCheoThuLai_TinhCaChuKyQuet(int count, int interval, int scan, int windowHours, bool exceeded)
    {
        var values = NotificationSettingDefaults.Values with { RetryCount = count, RetryIntervalMinutes = interval, ScanIntervalMinutes = scan, RetryWindowHours = windowHours };

        NotificationSettingRules.ExceedsRetryWindow(values).Should().Be(exceeded);
    }

    [Theory]
    [InlineData(15, 30, false)]   // đúng một nửa ⇒ không cảnh báo
    [InlineData(15, 29, true)]
    [InlineData(16, 30, true)]
    [InlineData(5, 60, false)]
    public void CanhBaoQuet_KhiLonHonMotNuaSoPhutNhac(int scan, int leadOffset, bool warns)
        => NotificationSettingRules.IsScanTooSlow(scan, leadOffset).Should().Be(warns);

    [Fact]
    public void NhatKy_MotDongMoiThamSoDoi_DungThuTuVaChu()
    {
        var after = NotificationSettingDefaults.Values with { RetryCount = 0, AddressRetentionDays = 90, SendChannelOrderNotices = true };

        NotificationSettingChangeLog.Changed(NotificationSettingDefaults.Values, after).Should().Equal(
            "Số lần thử lại: 3 → 0",
            "Hạn lưu địa chỉ nhận (ngày): 3650 → 90",
            "Gửi cả thông báo giao dịch cho đơn kênh bán: Tắt → Bật");
        NotificationSettingChangeLog.Created(NotificationSettingDefaults.Values).Should().Equal("Tạo tham số gửi thông báo (giữ mặc định)");
    }

    [Fact]
    public void Lenh_KhongNhanHotelId_VaLenhVaDtoKhongCoId_ThoiGianChoNhaCungCap()
    {
        var command = typeof(EditNotificationSettingCommand).GetProperties().Select(x => x.Name).ToList();
        var dto = typeof(App.Modules.PMS.Application.DTO.NotificationSettingDTO).GetProperties().Select(x => x.Name).ToList();

        command.Should().NotContain(["HotelId", "Id", "ProviderTimeoutSeconds"]);
        dto.Should().NotContain(["Id", "ProviderTimeoutSeconds"]);
        dto.Should().Contain("HotelId", "DTO trả khách sạn của bản đọc để giao diện nhận ra khách sạn đổi giữa chừng");
    }
}
