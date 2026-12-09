using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace App.Tests.PMS.Modules.NotificationLog;

/// <summary>
/// Hàm thuần + chốt an toàn của module NotificationLog (#45, vòng sửa 2) — trong phạm vi D-32 (KHÔNG test hành vi CSDL). Mỗi nhóm có ca «đột biến»: ca sẽ ĐỎ nếu luật bị gỡ / đảo (lessons #3).
/// </summary>
public sealed class NotificationLogRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0);

    private static App.Modules.PMS.Domain.NotificationLog Failed(string reason, int attempt = 1, bool manual = false, int minutesAgo = 30) => new()
    {
        Status = (byte)ENotificationLogStatus.Failed, Channel = (byte)ENotificationChannel.Email, ReasonCode = reason, AttemptNo = attempt, IsManualResend = manual,
        CreatedDate = Now.AddMinutes(-minutesAgo), DedupKey = "EV-01:R1:0:C1", TemplateId = 1,
    };

    [Theory]
    [InlineData("khách báo gõ sai địa chỉ", false)]
    [InlineData("gọi lại 12345678", false)]           // 8 chữ số — chưa phải số điện thoại
    [InlineData("liên hệ a@b.vn", true)]
    [InlineData("0912345678", true)]
    [InlineData("0912 345 678", true)]                // ĐỘT BIẾN: bỏ bước bỏ dấu cách ⇒ ca này đỏ
    [InlineData("0912.345.678", true)]
    [InlineData("(091) 234-5678", true)]
    public void LyDo_CoDuLieuCaNhan_R1404_42(string reason, bool expected)
        => NotificationLogRules.ReasonHasPersonalData(reason).Should().Be(expected);

    [Fact]
    public void KhongRoKetQua_KhongTuThuLai_NhungGuiLaiTayDuoc()
    {
        var unknown = Failed(NotificationReasonCodes.UnknownResult);
        NotificationLogRules.IsRetryDue(unknown, 3, 15, 24, unknown.CreatedDate, Now).Should().BeFalse("DEV CHỐT 2: SubmissionUnknown KHÔNG tự thử lại");
        NotificationLogRules.CanResend(unknown, false, 3, 24, unknown.CreatedDate, Now).Should().BeTrue("gửi lại tay được ngay");
    }

    [Fact]
    public void LoiNhaCungCap_ConLuot_TuThuLai_ChuaChoGuiLaiTay()
    {
        var failed = Failed(NotificationReasonCodes.ProviderError);
        NotificationLogRules.IsRetryDue(failed, 3, 15, 24, failed.CreatedDate, Now).Should().BeTrue("ĐỘT BIẾN: chặn mọi Failed ⇒ ca này đỏ");
        NotificationLogRules.CanResend(failed, false, 3, 24, failed.CreatedDate, Now).Should().BeFalse("R-14-04-35: còn lượt tự thử lại");
        NotificationLogRules.IsRetryDue(failed, 0, 15, 24, failed.CreatedDate, Now).Should().BeFalse("R-14-04-31: RetryCount 0 = không thử lại");
        NotificationLogRules.CanResend(failed, true, 3, 24, failed.CreatedDate, Now.AddDays(2)).Should().BeFalse("đã có dòng nối tiếp");
    }

    [Fact]
    public void KhoaThuLai_KhongVuotCot_GiuHauTo()
    {
        var key = NotificationLogRules.AttemptKey(new string('k', 299) + "#A1", 12);
        key.Length.Should().BeLessThanOrEqualTo(NotificationLogRules.DedupKeyMax);
        key.Should().EndWith("#A12");
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-03", true)]
    [InlineData("2026/12/01", "2026-12-03", false)]   // R-14-04-52: chỉ yyyy-MM-dd
    [InlineData("01/12/2026", "2026-12-03", false)]
    [InlineData("2026-12-03", "2026-12-01", false)]
    [InlineData("2026-01-01", "2026-12-01", false)]   // > 92 ngày
    public void KhoangNgay_ChiNhanYyyyMmDd(string from, string to, bool ok)
        => (NotificationLogRules.ValidateRange(from, to, out _, out _) is null).Should().Be(ok);

    [Fact]
    public async Task JobChuaCauHinhRunAs_KhongQuet_KhongMoScope()
    {
        var options = new NotificationSchedulerOptions();
        options.IsRunnable.Should().BeFalse("mặc định trống ⇒ fail-closed");
        var scopes = new ThrowingScopeFactory();
        var job = new NotificationScheduler(scopes, new ServiceCollection().BuildServiceProvider(), Options.Create(options), NullLogger<NotificationScheduler>.Instance);
        (await job.TickOnceAsync(Now, CancellationToken.None)).Should().Be(0);
        scopes.Calls.Should().Be(0, "ĐỘT BIẾN: bỏ chốt RunAs ⇒ job mở scope / đọc khách sạn ⇒ ca này đỏ");
    }

    [Fact]
    public async Task BenNhanCanhBao_NuotLoi_KhongNemRaNoiPhat()
    {
        var scopes = new ThrowingScopeFactory();
        var runner = new NotificationEventScope(scopes, NullLogger<NotificationEventScope>.Instance);
        var act = () => runner.RunAsync("EV-13", 5, (_, _) => Task.CompletedTask, CancellationToken.None);
        await act.Should().NotThrowAsync("DEV CHỐT 1: bên nhận cảnh báo không bao giờ ném ra nơi phát");
        scopes.Calls.Should().Be(1, "ĐỘT BIẾN: không tạo scope riêng ⇒ ca này đỏ");
        await runner.RunAsync("EV-13", 0, (_, _) => throw new InvalidOperationException(), CancellationToken.None);   // thiếu HotelId ⇒ bỏ qua
        scopes.Calls.Should().Be(1);
    }

    /// <summary>Nhà máy scope ném lỗi và đếm số lần bị gọi.</summary>
    private sealed class ThrowingScopeFactory : IServiceScopeFactory
    {
        public int Calls { get; private set; }

        public IServiceScope CreateScope()
        {
            Calls++;
            throw new InvalidOperationException("không được mở scope");
        }
    }
}
