using System.Data;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Zone;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Gán dịch vụ cấu hình — review đợt 2 (2026-12-03, A-142, HotelServiceBinding decisions #5 · #6): Gán / Đổi / Bỏ gán so dịch vụ ĐANG THẤY (<c>ExpectedServiceId</c>, null = «Chưa gán») với dịch vụ đang gán
/// TRONG giao dịch SERIALIZABLE (lệch ⇒ ERR-STATE, KHÔNG ghi, KHÔNG nhật ký); nạn nhân deadlock 1205 ⇒ <c>ConcurrentWrite</c> (không ghi Error); <c>hotelId</c> ngoài tập được phép ⇒ 403 KHÔNG ghi Error.
/// Dịch vụ dựng riêng ở đây (cùng DbContext / repository THẬT như <see cref="ServiceServiceRig.Request"/>) để bọc <see cref="IsolationRecorder"/> — không sửa giàn thử dùng chung của module Service.
/// </summary>
public sealed class HotelServiceBindingStateTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<ProbeOperationalContext> _owned = [];
    private readonly int _unit;
    private readonly int _roomType;

    /// <summary>Dựng dữ liệu nền: một đơn vị tính + một loại dịch vụ Revenue gắn phòng của khách sạn 1.</summary>
    public HotelServiceBindingStateTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _roomType = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    /// <summary>Mức cô lập của mọi giao dịch ghi đã mở (theo thứ tự).</summary>
    private List<IsolationLevel> Isolations { get; } = [];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var db in _owned) db.Dispose();
        _cache.Dispose();
        _rig.Dispose();
    }

    /// <summary>Hàm làm gì: dựng MỘT request (người dùng đơn vị 1 ⇒ khách sạn 1) với dịch vụ Gán cấu hình bọc bộ ghi mức cô lập. Tham số: <paramref name="insideTransaction"/> — chạy ở đầu giao dịch ghi (null = không). Trả về: dịch vụ + ngữ cảnh khách sạn + nhật ký kỹ thuật.</summary>
    private (HotelServiceBindingService Binding, HotelContext Hotel, ListLogger<HotelServiceBindingService> Log) Build(Action? insideTransaction = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_rig.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(ServiceServiceRig.Dept1), _rig.Users, _rig.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(ServiceServiceRig.Dept1) { UserId = ServiceServiceRig.ActorId };
        var log = new ListLogger<HotelServiceBindingService>();
        var transaction = new IsolationRecorder(new TransactionExecutor(db), Isolations, insideTransaction);
        var service = new HotelServiceBindingService(
            log, new HotelServiceBindingRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel), new ServiceTypeRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), hotel, new LogService(new LogRepository(db, _cache), user), user, transaction);
        return (service, hotel, log);
    }

    private static SaveHotelServiceBindingCommand Bind(string code, int serviceId, int? expected) => new() { BindingCode = code, ServiceId = serviceId, ExpectedServiceId = expected };

    private long Bindings => _rig.Count("SELECT COUNT(*) FROM \"HotelServiceBinding\"");

    private long Logs => _rig.Count("SELECT COUNT(*) FROM \"Log\"");

    [Fact]
    public async Task Gan_DongDaDuocNguoiKhacGan_ERR_STATE_KhongGhiKhongNhatKy()
    {
        var mine = _rig.SeedService(1, _roomType, "CUA_TOI", _unit);
        var theirs = _rig.SeedService(1, _roomType, "NGUOI_KHAC", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, theirs);   // người khác Gán sau lúc tôi mở hộp (tôi vẫn thấy «Chưa gán»)

        var response = await Build().Binding.SaveBinding(Bind("ROOM_DAY", mine, expected: null));

        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, nameof(SaveHotelServiceBindingCommand.ExpectedServiceId)));
        _rig.Rows("SELECT ServiceId FROM \"HotelServiceBinding\"").Should().ContainSingle().Which.Should().Be(theirs.ToString(), "không đè dịch vụ người khác vừa gán");
        Logs.Should().Be(0);
    }

    [Fact]
    public async Task Doi_DongDaBiDoiHoacBoGan_ERR_STATE_KhongGhi()
    {
        var seen = _rig.SeedService(1, _roomType, "DANG_THAY", _unit);
        var changed = _rig.SeedService(1, _roomType, "DA_DOI", _unit);
        var target = _rig.SeedService(1, _roomType, "MUON_DOI", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomHour, changed);   // tôi thấy «seen», người khác đã Đổi sang «changed»

        var afterChange = await Build().Binding.SaveBinding(Bind("ROOM_HOUR", target, expected: seen));
        var afterUnbind = await Build().Binding.SaveBinding(Bind("EAL_IN", target, expected: seen));   // tôi thấy «seen» ở EAL_IN, người khác đã Bỏ gán

        afterChange.Message.Should().Be(CatalogEditStamp.StateChangedMessage);
        afterUnbind.Message.Should().Be(CatalogEditStamp.StateChangedMessage);
        _rig.Rows("SELECT BindingCode, ServiceId FROM \"HotelServiceBinding\"").Should().Equal($"ROOM_HOUR|{changed}");
        Logs.Should().Be(0);
    }

    [Fact]
    public async Task BoGan_DichVuDangGanKhacDichVuDangThay_ERR_STATE_KhongXoa_DungMocThiXoa()
    {
        var seen = _rig.SeedService(1, _roomType, "DANG_THAY", _unit);
        var current = _rig.SeedService(1, _roomType, "HIEN_TAI", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.CancelFee, current);

        var stale = await Build().Binding.DeleteBinding("CANCEL_FEE", new DeleteHotelServiceBindingCommand { ExpectedServiceId = seen });
        var missing = await Build().Binding.DeleteBinding("CANCEL_FEE", new DeleteHotelServiceBindingCommand());
        Bindings.Should().Be(1, "lệch / thiếu mốc ⇒ KHÔNG xoá dòng người khác vừa Đổi");
        var fresh = await Build().Binding.DeleteBinding("CANCEL_FEE", new DeleteHotelServiceBindingCommand { ExpectedServiceId = current });

        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, nameof(DeleteHotelServiceBindingCommand.ExpectedServiceId)));
        missing.Message.Should().Be(CatalogEditStamp.StateChangedMessage);
        fresh.Status.Should().BeTrue(fresh.Message);
        Bindings.Should().Be(0);
    }

    [Fact]
    public async Task GanDoiBoGan_GiaoDichSerializable()
    {
        var first = _rig.SeedService(1, _roomType, "MOT", _unit);
        var second = _rig.SeedService(1, _roomType, "HAI", _unit);

        (await Build().Binding.SaveBinding(Bind("ROOM_DAY", first, expected: null))).Status.Should().BeTrue();
        (await Build().Binding.SaveBinding(Bind("ROOM_DAY", second, expected: first))).Status.Should().BeTrue();
        (await Build().Binding.DeleteBinding("ROOM_DAY", new DeleteHotelServiceBindingCommand { ExpectedServiceId = second })).Status.Should().BeTrue();

        Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable, IsolationLevel.Serializable], "Gán · Đổi · Bỏ gán: so mốc + ghi trong giao dịch SERIALIZABLE");
    }

    [Fact]
    public async Task Deadlock_GanVaBoGan_ConcurrentWrite_KhongGhiError()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.LateDeparture, service);
        static void Deadlock() => throw SqlExceptionFactory.Create(1205);

        var save = Build(Deadlock);
        var saved = await save.Binding.SaveBinding(Bind("ROOM_DAY", service, expected: null));
        var delete = Build(Deadlock);
        var deleted = await delete.Binding.DeleteBinding("EAL_OUT", new DeleteHotelServiceBindingCommand { ExpectedServiceId = service });

        saved.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        deleted.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        save.Log.Entries.Concat(delete.Log.Entries).Should().NotContain(e => e.Level >= LogLevel.Error, "nạn nhân deadlock là «thử lại», không phải lỗi hệ thống");
        Bindings.Should().Be(1);
    }

    [Fact]
    public async Task HotelIdNgoaiTapDuocPhep_403_KhongGhiError()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);

        var request = Build();
        var response = await request.Binding.SaveBinding(new SaveHotelServiceBindingCommand { BindingCode = "ROOM_DAY", ServiceId = service, HotelId = 2 });

        response.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<App.Modules.PMS.Domain.HotelScope.HotelAccessDeniedException>("vi phạm đã ghi ⇒ HotelScopeViolationFilter trả 403");
        request.Log.Entries.Should().NotContain(e => e.Level >= LogLevel.Error, "403 là quyết định bảo mật (đã có sự kiện bảo mật), không phải lỗi hệ thống");
        Bindings.Should().Be(0);
    }
}
