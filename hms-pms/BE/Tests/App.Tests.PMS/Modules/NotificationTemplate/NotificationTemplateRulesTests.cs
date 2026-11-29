using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>Bộ kiểm và bộ dựng THUẦN (R-14-01-6 … -12, -18) — #45 dùng lại.</summary>
public sealed class NotificationTemplateRulesTests
{
    /// <summary>Đoạn biến sai bị nêu đúng chữ; chữ hợp lệ không bị nêu.</summary>
    /// <param name="body">Nội dung.</param>
    /// <param name="expected">Đoạn sai mong đợi (rỗng = hợp lệ).</param>
    [Theory]
    [InlineData("Chào {{GuestName}} { một ngoặc } {{HotelName}}", "")]
    [InlineData("{{IdentificationCard}}", "{{IdentificationCard}}")]
    [InlineData("{{guestName}}", "{{guestName}}")]
    [InlineData("{{ GuestName }}", "{{ GuestName }}")]
    [InlineData("{{GuestName", "{{GuestName")]
    [InlineData("GuestName}}", "}}")]
    [InlineData("{{Guest {{HotelName}}", "{{Guest")]
    [InlineData("{{{GuestName}}}", "{{{GuestName}}")]
    [InlineData("{{OptOutText}}", "{{OptOutText}}")]
    public void BienSai_BiNeu(string body, string expected)
        => string.Join(",", NotificationTemplateRules.FindInvalidVariables(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, body, true))
            .Should().Be(expected);

    /// <summary><c>BookingTerms</c> chỉ ở nội dung Email của EV-01 (R-14-01-11).</summary>
    [Fact]
    public void BookingTerms_ChiONoiDungEmail()
    {
        const string text = "{{BookingTerms}}";
        NotificationTemplateRules.CheckVariables(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, "Tiêu đề", text).Should().BeNull();
        NotificationTemplateRules.CheckVariables(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, text, "x")!.Field.Should().Be("Subject");
        NotificationTemplateRules.CheckVariables(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Sms, null, text)!.Message
            .Should().Be("Mẫu có biến không hợp lệ: {{BookingTerms}}");
        NotificationTemplateRules.CheckVariables(ENotificationTriggerCode.ReservationChanged, ENotificationChannel.Email, "x", text).Should().NotBeNull();
    }

    /// <summary>Kênh theo loại, Tiêu đề theo kênh, độ dài nội dung đếm theo ký tự Unicode.</summary>
    [Fact]
    public void Kenh_TieuDe_DoDai()
    {
        NotificationTemplateRules.CheckChannel(ENotificationTriggerCode.InvoiceIssued, ENotificationChannel.Sms)!.Code.Should().Be("CHANNEL_NOT_ALLOWED");
        NotificationTemplateRules.CheckChannel(ENotificationTriggerCode.StockNegativeAlert, ENotificationChannel.Email).Should().NotBeNull();
        NotificationTemplateRules.CheckChannel(ENotificationTriggerCode.StockNegativeAlert, ENotificationChannel.Internal).Should().BeNull();

        NotificationTemplateRules.CheckSubject(ENotificationChannel.Sms, "có").Should().NotBeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Sms, "").Should().BeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Email, "   ").Should().NotBeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Internal, "dòng 1\ndòng 2").Should().NotBeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Email, "a\u2028b").Should().NotBeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Email, new string('a', 200)).Should().BeNull();
        NotificationTemplateRules.CheckSubject(ENotificationChannel.Email, new string('a', 201)).Should().NotBeNull();

        var emoji = string.Concat(Enumerable.Repeat("😀", 500));
        NotificationTemplateRules.CheckBody(ENotificationChannel.Sms, emoji).Should().BeNull("500 ký tự Unicode dù là 1000 đơn vị UTF-16");
        NotificationTemplateRules.CheckBody(ENotificationChannel.Sms, emoji + "a")!.Message.Should().Be("Nội dung không được trống và tối đa 500 ký tự");
        NotificationTemplateRules.CheckBody(ENotificationChannel.Internal, new string('a', 2001)).Should().NotBeNull();
        NotificationTemplateRules.CheckBody(ENotificationChannel.Email, new string('a', 20000)).Should().BeNull();
        NotificationTemplateRules.CheckBody(ENotificationChannel.Email, " \n ").Should().NotBeNull();
    }

    /// <summary>Danh mục đủ 14 loại, mã lưu đổi hai chiều, biến nào cũng có giá trị xem trước; xem trước thay đúng và không quét lại giá trị.</summary>
    [Fact]
    public void DanhMuc_VaXemTruoc()
    {
        NotificationTriggerCatalog.All.Select(x => x.Trigger).Should().BeEquivalentTo(Enum.GetValues<ENotificationTriggerCode>());
        NotificationTriggerCatalog.All.SelectMany(x => x.Variables).Distinct().Should().BeEquivalentTo(NotificationVariables.All.Keys);
        foreach (var trigger in Enum.GetValues<ENotificationTriggerCode>())
            NotificationTriggerCodes.FromCode(NotificationTriggerCodes.ToCode(trigger)).Should().Be(trigger);

        NotificationTemplateRenderer.Render("{{GuestName}} - {{BookingReference}}.", NotificationTemplateRenderer.PreviewValues)
            .Should().Be("Nguyễn Văn A - BK-2026-00001.");
        NotificationTemplateRenderer.Render("{{GuestName}}{{HotelName}}", new Dictionary<string, string> { ["GuestName"] = "{{HotelName}}", ["HotelName"] = "H" })
            .Should().Be("{{HotelName}}H");
    }
}
