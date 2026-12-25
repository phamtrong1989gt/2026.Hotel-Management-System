using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Modules.Identity.Persistence;
using ApplicationUser = PTCore.Modules.Identity.Domain.ApplicationUser;

namespace App.Tests.PMS.Modules.NotificationLog;

/// <summary>
/// Cảnh báo vận hành «đóng ngày có cảnh báo» (EV-10) và «ca đóng có chênh lệch» (EV-14) ghi TÊN HIỂN THỊ của người bấm, không ghi mã số (F-14-06 R-14-06-9, 11; dev chốt mặc định 2026-12-23): khoá biến
/// <c>CloseUserId</c> / <c>ShiftUserId</c> giữ nguyên (mẫu đã lưu và seed không gãy), chỉ GIÁ TRỊ thành tên; thiếu tên hiển thị ⇒ tên đăng nhập; mã ≤ 0, không có người dùng hoặc tra lỗi ⇒ «không rõ» — cảnh báo VẪN được ghi.
/// Đột biến chạy trên bản sao ngoài cây git (lessons #3): trả lại <c>e.UserId.ToString()</c> ⇒ các ca «tên hiển thị» đỏ.
/// </summary>
public sealed class NotificationOperationalAlertUserNameTests
{
    private const int HotelId = 1;
    private static readonly DateTime Day = new(2026, 11, 20);

    private sealed class AlertSpy : INotificationAlertWriter
    {
        public List<NotificationAlertRequest> Requests { get; } = [];

        public Task<NotificationSendOutcome> WriteAsync(NotificationAlertRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult(default(NotificationSendOutcome)!);
        }
    }

    /// <summary>Ghi lại các dòng nhật ký hệ thống (mức + nội dung đã dựng) để kiểm «lỗi tra tên không bị nuốt không dấu vết».</summary>
    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Lines { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Recorder(Lines);

        public void Dispose()
        {
        }

        private sealed class Recorder(List<(LogLevel, string, Exception?)> lines) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => lines.Add((logLevel, formatter(state, exception), exception));
        }
    }

    private static (NotificationEventScope Scope, AlertSpy Spy) Build(IReadOnlyList<ApplicationUser> users, bool usersThrow = false, ILoggerFactory? loggerFactory = null)
    {
        var spy = new AlertSpy();
        var hotel = new Mock<IHotelContext>();
        hotel.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(HotelId));
        var repo = new Mock<IUserRepository>();
        if (usersThrow)
            repo.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>())).ThrowsAsync(new InvalidOperationException("tra lỗi"));
        else
            repo.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
                .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _, bool _) => users.Where(p.Compile()).ToList());
        var timeSystem = new Mock<ITimeSystemView>();
        timeSystem.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new TimeSystemViewDTO { HotelId = HotelId, Date = Day });

        var services = new ServiceCollection();
        services.AddSingleton(hotel.Object);
        services.AddSingleton(repo.Object);
        services.AddSingleton(timeSystem.Object);
        services.AddSingleton<INotificationAlertWriter>(spy);
        if (loggerFactory is not null)
            services.AddSingleton(loggerFactory);
        var provider = services.BuildServiceProvider();
        return (new NotificationEventScope(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<NotificationEventScope>.Instance), spy);
    }

    private static NightAuditClosedEvent NightAudit(int userId) => new(HotelId, 77, Day, 3, 1, Day.AddHours(23), userId);

    private static ShiftClosedEvent Shift(int closedBy) => new(HotelId, 12, 5, closedBy, null, 1, 1_000_000m, 950_000m, -50_000m, "Thiếu tiền", null, 0);

    private static ApplicationUser User(int id, string userName, string? displayName) => new() { Id = id, UserName = userName, DisplayName = displayName ?? string.Empty };

    [Fact]
    public async Task DongNgay_GhiTenHienThiCuaNguoiBam_KhoaBienGiuNguyen_KhongGhiMaSo()
    {
        var (scope, spy) = Build([User(9, "quanly", "Lê Thu Hà")]);

        await new NotificationNightAuditClosedHandler(scope).HandleAsync(NightAudit(9));

        var alert = spy.Requests.Single();
        alert.Values[NotificationVariables.CloseUserId].Should().Be("Lê Thu Hà", "dev 2026-12-23: tên hiển thị, không «người dùng 9»");
        alert.TriggerCode.Should().Be(NotificationTriggerCodes.NightAuditWarningAlert);
        alert.IsHighAlert.Should().BeTrue();
        alert.Values.Keys.Should().Contain(NotificationVariables.CloseUserId, "khoá biến cũ giữ nguyên để mẫu đã lưu / seed ({{CloseUserId}}) không gãy");
    }

    [Fact]
    public async Task DongCa_GhiTenHienThiCuaNguoiBamLenhDong()
    {
        var (scope, spy) = Build([User(9, "quanly", "Lê Thu Hà"), User(5, "chuca", "Trần Văn Ca")]);

        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: 9));

        var alert = spy.Requests.Single();
        alert.Values[NotificationVariables.ShiftUserId].Should().Be("Lê Thu Hà", "người BẤM đóng (ClosedByUserId 9), không phải chủ ca (UserId 5)");
        alert.TriggerCode.Should().Be(NotificationTriggerCodes.ShiftDifferenceAlert);
    }

    [Fact]
    public async Task ThieuTenHienThi_DungTenDangNhap()
    {
        var (scope, spy) = Build([User(9, "quanly", null)]);

        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: 9));

        spy.Requests.Single().Values[NotificationVariables.ShiftUserId].Should().Be("quanly");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(404)]
    public async Task KhongTraDuocNguoiDung_GhiKhongRo_CanhBaoVanDuocGhi(int userId)
    {
        var (scope, spy) = Build([User(9, "quanly", "Lê Thu Hà")]);

        await new NotificationNightAuditClosedHandler(scope).HandleAsync(NightAudit(userId));
        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: userId));

        spy.Requests.Should().HaveCount(2);
        spy.Requests[0].Values[NotificationVariables.CloseUserId].Should().Be("không rõ");
        spy.Requests[1].Values[NotificationVariables.ShiftUserId].Should().Be("không rõ");
    }

    [Fact]
    public async Task TraTenLoi_NuotLoi_GhiKhongRo_KhongMatCanhBao()
    {
        var (scope, spy) = Build([], usersThrow: true);

        await new NotificationNightAuditClosedHandler(scope).HandleAsync(NightAudit(9));
        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: 9));

        spy.Requests.Should().HaveCount(2, "tra tên lỗi không được làm mất cảnh báo vận hành");
        spy.Requests.Select(x => x.Values.Values.Contains("không rõ")).Should().AllBeEquivalentTo(true);
    }

    [Fact]
    public async Task TraTenLoi_GhiMotDongCanhBaoHeThongMoiLan_KhongNuotKhongDauVet()
    {
        var provider = new RecordingLoggerProvider();
        using var factory = LoggerFactory.Create(b => b.AddProvider(provider));
        var (scope, spy) = Build([], usersThrow: true, loggerFactory: factory);

        await new NotificationNightAuditClosedHandler(scope).HandleAsync(NightAudit(9));
        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: 9));

        spy.Requests.Should().HaveCount(2, "cảnh báo vẫn được ghi, chữ vẫn là «không rõ»");
        var warnings = provider.Lines.Where(x => x.Message.Contains("không tra được tên người dùng")).ToList();
        warnings.Should().HaveCount(2, "mỗi lần tra lỗi một dòng LogWarning, không nuốt không dấu vết (review F9)");
        warnings.Should().OnlyContain(x => x.Level == LogLevel.Warning && x.Exception != null && x.Message.Contains("9"));
    }

    [Fact]
    public async Task CanhBaoKhongCanh_KhongTraTenKhongGhi()
    {
        var (scope, spy) = Build([User(9, "quanly", "Lê Thu Hà")]);

        await new NotificationNightAuditClosedHandler(scope).HandleAsync(new NightAuditClosedEvent(HotelId, 78, Day, 0, 0, Day, 9));
        await new NotificationShiftClosedHandler(scope).HandleAsync(Shift(closedBy: 9) with { Difference = 0 });

        spy.Requests.Should().BeEmpty("R-14-06-9, 10: không cảnh báo thì không ghi gì (giữ nguyên)");
    }
}
