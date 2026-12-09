using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PTCore.Application;

namespace App.Tests.PMS.Modules.NotificationLog;

/// <summary>
/// Nối dây module NotificationLog (#45) — gate kiến trúc, KHÔNG test hành vi (D-32): dịch vụ / repository / khung gửi, bảy bên nhận sự kiện (EV-10, 13, 14, 17, 23, 24, 30 — DEV CHỐT 1),
/// job quét lịch trong API (DEV CHỐT 5), ba entity mới có phạm vi khách sạn (A-84), dịch vụ không tiêm DbContext, quy đổi kết quả của lõi (DEV CHỐT 2) có đột biến bắt được.
/// </summary>
public sealed class NotificationLogRegistrationTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData(typeof(INotificationLogService))]
    [InlineData(typeof(INotificationBatchItemRepository))]
    [InlineData(typeof(INotificationScheduleStateRepository))]
    [InlineData(typeof(INotificationAlertSeenRepository))]
    [InlineData(typeof(INotificationSender))]
    [InlineData(typeof(INotificationComposer))]
    [InlineData(typeof(INotificationDispatchGateway))]
    [InlineData(typeof(INotificationTargetReader))]
    [InlineData(typeof(INotificationAlertWriter))]
    [InlineData(typeof(INotificationAddressMasker))]
    [InlineData(typeof(INotificationScheduleRunner))]
    [InlineData(typeof(NotificationEventScope))]
    public void DichVuVaDiemNoi_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);

    [Theory]
    [InlineData(typeof(IEventHandler<NotificationMilestoneEvent>), typeof(NotificationMilestoneHandler))]
    [InlineData(typeof(IEventHandler<NightAuditClosedEvent>), typeof(NotificationNightAuditClosedHandler))]
    [InlineData(typeof(IEventHandler<StockNegativeEvent>), typeof(NotificationStockNegativeHandler))]
    [InlineData(typeof(IEventHandler<ShiftClosedEvent>), typeof(NotificationShiftClosedHandler))]
    [InlineData(typeof(IEventHandler<NightAuditCloseFailedEvent>), typeof(NotificationNightAuditCloseFailedHandler))]
    [InlineData(typeof(IEventHandler<CustomerAnonymizedEvent>), typeof(NotificationCustomerAnonymizedHandler))]
    [InlineData(typeof(IEventHandler<CustomerMergedEvent>), typeof(NotificationCustomerMergedHandler))]
    public void BenNhanSuKien_DaDangKy(Type service, Type implementation)
        => Services.Should().Contain(x => x.ServiceType == service && x.ImplementationType == implementation && x.Lifetime == ServiceLifetime.Scoped);

    [Fact]
    public void JobQuetLich_DaDangKyHostedService()
        => Services.Should().Contain(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(NotificationScheduler));

    [Fact]
    public void JobQuetLich_BatMacDinh_GuiGiaMacDinh()
    {
        new NotificationSchedulerOptions().Enabled.Should().BeTrue("DEV CHỐT 5: job BẬT mặc định");
        new NotificationDispatchOptions().DispatchMode.Should().Be(MessageDispatchMode.Fake, "DEV CHỐT 2: Mode mặc định Fake");
        NotificationLogRules.Purpose.Should().Be("pms.notification");
    }

    [Theory]
    [InlineData(typeof(App.Modules.PMS.Domain.NotificationBatchItem), typeof(NotificationBatchItemRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.NotificationScheduleState), typeof(NotificationScheduleStateRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.NotificationAlertSeen), typeof(NotificationAlertSeenRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.NotificationLog), typeof(NotificationLogRepository))]
    public void EntityMoi_CoPhamViKhachSan_RepositoryKeThuaHotelScoped(Type entity, Type repository)
    {
        typeof(IHotelScoped).IsAssignableFrom(entity).Should().BeTrue("A-84: entity có HotelId cài IHotelScoped");
        repository.BaseType!.GetGenericTypeDefinition().Should().Be(typeof(HotelScopedRepository<,>));
    }

    [Theory]
    [InlineData(typeof(NotificationLogService))]
    [InlineData(typeof(NotificationSender))]
    [InlineData(typeof(NotificationScheduleRunner))]
    [InlineData(typeof(NotificationAddressMasker))]
    public void DichVu_KhongTiemDbContext(Type service)
        => service.GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).Should()
            .NotContain(["IPmsDbContext", "DbContext", "OperationalContext"], "A-84 mục 5: dịch vụ không tiêm DbContext");

    /// <summary>DEV CHỐT 2 — mỗi nhánh quy đổi có ca riêng (đổi một nhánh ⇒ đỏ — lessons #3).</summary>
    [Theory]
    [InlineData(MessageDeliveryStatus.Accepted, "", 1, null)]
    [InlineData(MessageDeliveryStatus.Delivered, "", 1, null)]
    [InlineData(MessageDeliveryStatus.Simulated, "", 1, null)]
    [InlineData(MessageDeliveryStatus.Failed, "provider_failed", 2, "NHA_CUNG_CAP_LOI")]
    [InlineData(MessageDeliveryStatus.Undelivered, "", 2, "NHA_CUNG_CAP_LOI")]
    [InlineData(MessageDeliveryStatus.Bounced, "", 4, "THU_TRA_LAI")]
    [InlineData(MessageDeliveryStatus.SubmissionUnknown, "", 2, "KHONG_RO_KET_QUA")]
    [InlineData(MessageDeliveryStatus.Failed, "route_not_configured", 3, "CHUA_CAU_HINH_TUYEN")]
    public void QuyDoiKetQuaLoi_TheoDevChot2(MessageDeliveryStatus status, string errorCode, int expectedStatus, string? expectedReason)
    {
        var outcome = NotificationDispatchMapper.Map(new MessageDispatchResult(Guid.NewGuid(), status, "smtp-main", "msg-1", errorCode, "lỗi"));
        ((int)outcome.Status).Should().Be(expectedStatus);
        outcome.ReasonCode.Should().Be(expectedReason);
        outcome.IsRouteMissing.Should().Be(errorCode == "route_not_configured");
    }

    [Fact]
    public void CatCotNhaCungCap_TheoDoDaiCotPms()
    {
        var outcome = NotificationDispatchMapper.Map(new MessageDispatchResult(null, MessageDeliveryStatus.Accepted, new string('p', 64), new string('m', 160), "", ""));
        outcome.ProviderCode!.Length.Should().Be(50);
        outcome.ProviderMessageId!.Length.Should().Be(100);
    }
}
