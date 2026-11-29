using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Luật thuần (R-14-02-4, -7, -8, -9, -16, -18): kênh cho phép, khoảng số nhắc ở biên, giờ gửi, dòng đăng ký, cảnh báo.</summary>
public sealed class NotificationRuleRulesTests
{
    /// <summary>Bảng kênh cho phép: EV-12, EV-20 chỉ Email; sáu loại vận hành chỉ Internal; còn lại Email hoặc SMS (R-14-02-4).</summary>
    [Theory]
    [InlineData("EV-01", true, true, false)]
    [InlineData("CHECKIN_REMINDER", true, true, false)]
    [InlineData("EV-03", true, true, false)]
    [InlineData("CHECKOUT_REMINDER", true, true, false)]
    [InlineData("EV-12", true, false, false)]
    [InlineData("EV-09", true, true, false)]
    [InlineData("BIRTHDAY_GREETING", true, true, false)]
    [InlineData("EV-13", false, false, true)]
    [InlineData("EV-23", false, false, true)]
    [InlineData("EV-20", true, false, false)]
    [InlineData("EV-14", false, false, true)]
    [InlineData("HOLD_UNTIL", false, false, true)]
    [InlineData("EV-10", false, false, true)]
    [InlineData("EV-32", false, false, true)]
    public void KenhChoPhep(string code, bool email, bool sms, bool inside)
    {
        var trigger = NotificationRuleRules.TriggerOf(code)!.Value;

        (NotificationRuleRules.CheckChannel(trigger, ENotificationChannel.Email) is null).Should().Be(email);
        (NotificationRuleRules.CheckChannel(trigger, ENotificationChannel.Sms) is null).Should().Be(sms);
        (NotificationRuleRules.CheckChannel(trigger, ENotificationChannel.Internal) is null).Should().Be(inside);
    }

    /// <summary>Biên khoảng số nhắc của bốn loại mốc: dưới / trên khoảng và trống bị chặn đúng câu (R-14-02-7).</summary>
    [Theory]
    [InlineData(ENotificationTriggerCode.CheckInReminder, 0, 30, "Số ngày nhắc phải từ 0 đến 30", 1)]
    [InlineData(ENotificationTriggerCode.BirthdayGreeting, 0, 30, "Số ngày nhắc phải từ 0 đến 30", 0)]
    [InlineData(ENotificationTriggerCode.CheckOutReminder, 15, 720, "Số phút nhắc trả phòng phải từ 15 đến 720", 60)]
    [InlineData(ENotificationTriggerCode.HoldUntilAlert, 15, 1440, "Số phút nhắc hạn giữ phòng phải từ 15 đến 1440", 60)]
    public void SoNhac_Bien(ENotificationTriggerCode trigger, int min, int max, string message, int prefill)
    {
        NotificationRuleRules.CheckLeadOffset(trigger, min).Should().BeNull();
        NotificationRuleRules.CheckLeadOffset(trigger, max).Should().BeNull();
        foreach (var bad in new int?[] { null, min - 1, max + 1 })
        {
            var error = NotificationRuleRules.CheckLeadOffset(trigger, bad);
            error.Should().NotBeNull($"{bad} ngoài khoảng");
            error!.Should().Be(new NotificationRuleError("LeadOffset", "LEAD_OFFSET_INVALID", message));
        }
        NotificationRuleRules.LeadRule(trigger).Default.Should().Be(prefill);
    }

    /// <summary>Mười loại còn lại: số nhắc phải trống, có giá trị (kể cả 0) ⇒ "Loại thông báo này không dùng số nhắc".</summary>
    [Fact]
    public void SoNhac_LoaiKhongDung_PhaiTrong()
    {
        var others = NotificationTriggerCatalog.All.Select(x => x.Trigger).Where(t => NotificationRuleRules.LeadRule(t).Unit == ENotificationLeadUnit.None).ToList();

        others.Should().HaveCount(10);
        foreach (var trigger in others)
        {
            NotificationRuleRules.CheckLeadOffset(trigger, null).Should().BeNull();
            NotificationRuleRules.CheckLeadOffset(trigger, 0)!.Message.Should().Be("Loại thông báo này không dùng số nhắc");
        }
    }

    /// <summary>Giờ gửi: hai loại bắt buộc HH:mm (giây không nhận), mười hai loại còn lại phải trống (R-14-02-8).</summary>
    [Fact]
    public void GioGui()
    {
        var required = NotificationTriggerCatalog.All.Select(x => x.Trigger).Where(NotificationRuleRules.RequiresSendAt).ToList();
        required.Should().Equal(ENotificationTriggerCode.CheckInReminder, ENotificationTriggerCode.BirthdayGreeting);

        NotificationRuleRules.CheckSendAt(ENotificationTriggerCode.CheckInReminder, "23:59", out var last).Should().BeNull();
        last.Should().Be(new TimeOnly(23, 59));
        foreach (var bad in new[] { null, "", "  ", "24:00", "09:60", "9h", "09:00:00" })
            NotificationRuleRules.CheckSendAt(ENotificationTriggerCode.BirthdayGreeting, bad, out _)!.Message.Should().Be("Giờ gửi phải có dạng HH:mm", $"«{bad}»");

        NotificationRuleRules.CheckSendAt(ENotificationTriggerCode.CheckOutReminder, "", out var none).Should().BeNull();
        none.Should().BeNull();
        NotificationRuleRules.CheckSendAt(ENotificationTriggerCode.CheckOutReminder, "09:00", out _)!.Message.Should().Be("Loại thông báo này không dùng giờ gửi");
    }

    /// <summary>Dòng đăng ký của module khác: chuỗi loại ngoài 14 mã hoặc kênh trống (R-14-02-16).</summary>
    [Fact]
    public void DongDangKy()
    {
        NotificationRuleRules.IsRegistered("EV-01", ENotificationChannel.Email).Should().BeFalse();
        NotificationRuleRules.IsRegistered("MOC_MODULE_KHAC", null).Should().BeTrue();
        NotificationRuleRules.IsRegistered("MOC_MODULE_KHAC", ENotificationChannel.Email).Should().BeTrue();
        NotificationRuleRules.IsRegistered("EV-01", null).Should().BeTrue();
        NotificationRuleRules.TriggerOf("ev-01").Should().BeNull("mã so đúng chữ hoa thường");
    }

    /// <summary>Cảnh báo chu kỳ quét: chỉ loại phút và NHỎ HƠN hai lần chu kỳ (bằng thì không); câu đúng số (R-14-02-9).</summary>
    [Theory]
    [InlineData(ENotificationTriggerCode.CheckOutReminder, 29, true)]
    [InlineData(ENotificationTriggerCode.CheckOutReminder, 30, false)]
    [InlineData(ENotificationTriggerCode.HoldUntilAlert, 29, true)]
    [InlineData(ENotificationTriggerCode.CheckInReminder, 1, false)]
    public void CanhBaoChuKyQuet(ENotificationTriggerCode trigger, int lead, bool warned)
    {
        var warnings = NotificationRuleRules.Warnings([new NotificationRuleWarningInput(trigger, lead, false)], hotelHasContact: true, scanMinutes: 15);

        if (warned)
            warnings.Should().Equal("Chu kỳ quét của khách sạn là 15 phút, số phút nhắc nên không nhỏ hơn 30 phút, nhắc có thể trễ hoặc bị bỏ lỡ");
        else
            warnings.Should().BeEmpty();
    }

    /// <summary>Cảnh báo chu kỳ quét chỉ khi lượt ghi để quy tắc HOẠT ĐỘNG hoặc đặt số nhắc MỚI: tắt quy tắc / sửa trường khác của quy tắc tắt mà giữ số nhắc thì không hỏi (thống nhất với Tắt hàng loạt).</summary>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void CanhBaoChuKyQuet_ChiKhiHoatDongHoacDoiSoNhac(bool active, bool leadChanged, bool warned)
    {
        var warnings = NotificationRuleRules.Warnings([new NotificationRuleWarningInput(ENotificationTriggerCode.CheckOutReminder, 20, active, leadChanged)], hotelHasContact: true, scanMinutes: 15);

        warnings.Any().Should().Be(warned);
    }

    /// <summary>Cảnh báo thiếu điện thoại và email: chỉ bốn loại nhắc và tiếp thị ĐANG hoạt động (R-14-02-18).</summary>
    [Fact]
    public void CanhBaoThieuLienHe_ChiBonLoaiDangHoatDong()
    {
        var warned = NotificationTriggerCatalog.All.Select(x => x.Trigger)
            .Where(t => NotificationRuleRules.Warnings([new NotificationRuleWarningInput(t, 1000, true)], false, 15).Contains(NotificationRuleRules.MissingContactWarning))
            .ToList();

        warned.Should().BeEquivalentTo([ENotificationTriggerCode.WelcomeCheckIn, ENotificationTriggerCode.CheckInReminder, ENotificationTriggerCode.CheckOutReminder, ENotificationTriggerCode.BirthdayGreeting]);
        NotificationRuleRules.Warnings([new NotificationRuleWarningInput(ENotificationTriggerCode.WelcomeCheckIn, null, false)], false, 15).Should().BeEmpty("quy tắc tắt");
        NotificationRuleRules.Warnings([new NotificationRuleWarningInput(ENotificationTriggerCode.WelcomeCheckIn, null, true)], true, 15).Should().BeEmpty("có liên hệ");
    }

    /// <summary>Nhiều dòng: mỗi câu một lần, thứ tự chu kỳ quét trước, thiếu liên hệ sau.</summary>
    [Fact]
    public void CanhBao_GopMotLan()
    {
        var warnings = NotificationRuleRules.Warnings(
        [
            new NotificationRuleWarningInput(ENotificationTriggerCode.WelcomeCheckIn, null, true),
            new NotificationRuleWarningInput(ENotificationTriggerCode.CheckOutReminder, 15, true),
            new NotificationRuleWarningInput(ENotificationTriggerCode.HoldUntilAlert, 15, true),
        ], hotelHasContact: false, scanMinutes: 10);

        warnings.Should().Equal(NotificationRuleRules.ScanWarning(10), NotificationRuleRules.MissingContactWarning);
    }

    /// <summary>Mẫu mới chọn sai loại / kênh / ngừng ⇒ TEMPLATE_MISMATCH; mẫu giữ mà ngừng ⇒ TEMPLATE_INACTIVE (R-14-02-5, -72).</summary>
    [Fact]
    public void KiemMau()
    {
        NotificationRuleTemplateInfo Info(ENotificationTriggerCode t, ENotificationChannel c, bool active) => new(1, "A", "A", t, c, active);
        const ENotificationTriggerCode trigger = ENotificationTriggerCode.BookingConfirmed;
        const ENotificationChannel channel = ENotificationChannel.Email;

        NotificationRuleRules.CheckChosenTemplate(trigger, channel, Info(trigger, channel, true)).Should().BeNull();
        foreach (var bad in new[] { null, Info(ENotificationTriggerCode.WelcomeCheckIn, channel, true), Info(trigger, ENotificationChannel.Sms, true), Info(trigger, channel, false) })
            NotificationRuleRules.CheckChosenTemplate(trigger, channel, bad)!.Code.Should().Be("TEMPLATE_MISMATCH");

        NotificationRuleRules.CheckActivationTemplate(trigger, channel, Info(trigger, channel, true)).Should().BeNull();
        NotificationRuleRules.CheckActivationTemplate(trigger, channel, Info(trigger, channel, false))!.Message.Should().Be("Mẫu của quy tắc đã ngừng hoạt động");
        NotificationRuleRules.CheckActivationTemplate(trigger, channel, Info(trigger, ENotificationChannel.Sms, true))!.Code.Should().Be("TEMPLATE_MISMATCH");
        NotificationRuleRules.CheckActivationTemplate(trigger, channel, null)!.Code.Should().Be("TEMPLATE_MISMATCH");
    }
}
