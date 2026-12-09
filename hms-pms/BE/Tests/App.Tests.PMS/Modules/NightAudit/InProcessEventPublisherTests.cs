using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// H3 (hạ tầng dùng chung — BẮT BUỘC test hành vi; dev chốt 2026-11-26): <see cref="InProcessEventPublisher"/> gọi đồng bộ MỌI bên nhận đã đăng ký, lỗi bên nhận nổi ra nơi phát; sự kiện chưa có bên nhận (EV-21, EV-31) giữ nguyên hành vi «không làm gì»;
/// và đăng ký THẬT của <c>AddPmsModule</c> (đúng một bên nhận EV-18).
/// </summary>
public sealed class InProcessEventPublisherTests
{
    private readonly ListLogger<InProcessEventPublisher> _logger = new();
    private readonly List<string> _calls = [];

    private InProcessEventPublisher Publisher(params IEventHandler<HotelCreatedEvent>[] handlers)
    {
        var services = new ServiceCollection();
        foreach (var handler in handlers) services.AddSingleton(handler);
        return new InProcessEventPublisher(services.BuildServiceProvider(), _logger);
    }

    private static readonly HotelCreatedEvent Event = new(7, new DateTime(2026, 11, 26));

    [Fact]
    public async Task GoiMoiBenNhan_TheoThuTuDangKy_KemToken()
    {
        var first = new RecordingHotelCreatedHandler("a", _calls);
        var second = new RecordingHotelCreatedHandler("b", _calls);
        using var cancellation = new CancellationTokenSource();

        await Publisher(first, second).PublishAsync(Event, cancellation.Token);

        _calls.Should().Equal("a:7", "b:7");
        first.Token.Should().Be(cancellation.Token);
        second.Token.Should().Be(cancellation.Token);
    }

    [Fact]
    public async Task BenNhanNem_LoiNoiRaNoiPhat_BenSauKhongDuocGoi()
    {
        var rejection = new EventRejectedException("X", "từ chối");
        var first = new RecordingHotelCreatedHandler("a", _calls) { Throw = rejection };
        var second = new RecordingHotelCreatedHandler("b", _calls);

        var thrown = await Record.ExceptionAsync(() => Publisher(first, second).PublishAsync(Event));

        thrown.Should().BeSameAs(rejection, "publisher KHÔNG bắt / bọc lỗi — giao dịch của nơi phát phải rollback");
        _calls.Should().Equal("a:7");
    }

    [Fact]
    public async Task TokenDaHuy_KhongGoiBenNhan()
    {
        var handler = new RecordingHotelCreatedHandler("a", _calls);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var thrown = await Record.ExceptionAsync(() => Publisher(handler).PublishAsync(Event, cancellation.Token));

        thrown.Should().BeAssignableTo<OperationCanceledException>();
        _calls.Should().BeEmpty();
    }

    [Fact]
    public async Task SuKienChuaCoBenNhan_KhongNem_KhongDungBenNhanCuaSuKienKhac()
    {
        var handler = new RecordingHotelCreatedHandler("a", _calls);
        var publisher = Publisher(handler);

        await publisher.PublishAsync(new RoomChangedEvent(1, 2, 3, null, RoomChangedEvent.Added, null, null));
        await publisher.PublishAsync(new RoomBlockChangedEvent(1, 2, 3, default(ERoomBlockType), new DateTime(2026, 11, 26), null, null, "sửa chữa", RoomBlockChangedEvent.Added));

        _calls.Should().BeEmpty("EV-31 / EV-21 chưa có bên nhận — hành vi như trước khi sửa H3: chỉ ghi log");
        _logger.Entries.Should().HaveCount(2);
    }

    [Fact]
    public void DangKyThat_PublisherScoped_DungHaiBenNhanEV18_ThuTuNightAuditTruoc_KhongBenNhanNaoChoSuKienKhac()
    {
        var module = new ServiceCollection().AddPmsModule();

        var publisher = module.Should().ContainSingle(d => d.ServiceType == typeof(IEventPublisher)).Subject;
        publisher.ImplementationType.Should().Be(typeof(InProcessEventPublisher));
        publisher.Lifetime.Should().Be(ServiceLifetime.Scoped, "bên nhận phải dùng chung DbContext / giao dịch của request");

        var handlers = module.Where(d => d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(IEventHandler<>)).ToList();
        // MOD-11 (ngày hệ thống) rồi bộ chuẩn của khách sạn mới (A-107); thêm bên nhận EV-18 nữa = sửa test này có chủ đích.
        handlers.Where(d => d.ServiceType == typeof(IEventHandler<HotelCreatedEvent>)).Select(d => d.ImplementationType)
            .Should().Equal(typeof(NightAuditHotelCreatedHandler), typeof(HotelDefaultsHotelCreatedHandler));
        handlers.Should().OnlyContain(d => d.Lifetime == ServiceLifetime.Scoped);
        // Bên nhận sự kiện KHÁC do module nhận tự canh ở test riêng của mình (vd ba bên nhận K66 của module Buồng phòng #30 — HousekeepingWiringTests; đăng ký AddRoleService nên descriptor dùng factory).
        handlers.Select(d => d.ServiceType).Should().Contain(
            [typeof(IEventHandler<ReservationRoomCheckedOutEvent>), typeof(IEventHandler<ReservationRoomMovedEvent>), typeof(IEventHandler<NightAuditClosedEvent>)]);
    }
}
