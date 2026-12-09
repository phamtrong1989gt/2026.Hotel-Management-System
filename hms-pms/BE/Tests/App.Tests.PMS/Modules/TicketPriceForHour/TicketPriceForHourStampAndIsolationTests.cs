using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// A-141 / A-142 (Dev chốt theo đề xuất reviewer 2026-12-03) cho giá theo giờ: mốc khoá lạc quan của lệnh Sửa tiêu đề (ExpectedUpdatedDate, Next, concurrency token), khoá lạc quan của mốc (giờ + bảy giá),
/// tham số giá giờ (mốc + khách sạn của hộp), Xoá mốc SERIALIZABLE, bế tắc 1205 ⇒ ConcurrentWrite, lô nối MapFailure + mốc Next(ctx.Now).
/// </summary>
public sealed class TicketPriceForHourStampAndIsolationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Sửa tiêu đề: thiếu mốc ⇒ câu «thiếu mốc»; mốc lệch ⇒ ERR-STATE dưới ExpectedUpdatedDate, không ghi, không nhật ký; mốc đúng ⇒ ghi và mốc mới LỚN HƠN mốc cũ.</summary>
    [Fact]
    public async Task SuaTieuDe_MocLech_ErrState_KhongGhi_MocMoiTang()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var opened = _rig.Stamp(id)!.Value;
        var logs = _rig.Logs().Count;

        var missing = await _rig.Request().Service.Edit(new EditTicketPriceForHourCommand { Id = id, Name = "B", IsActive = false });
        (missing.Status, missing.Message, missing.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var stale = await _rig.Request().Service.Edit(new EditTicketPriceForHourCommand { Id = id, Name = "B", IsActive = false, ExpectedUpdatedDate = opened.AddSeconds(-1) });
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name FROM \"TicketPriceForHour\" WHERE Id = {id}").Should().Equal("A");
        _rig.Logs().Should().HaveCount(logs);

        var ok = await _rig.Request().Service.Edit(new EditTicketPriceForHourCommand { Id = id, Name = "B", IsActive = false, ExpectedUpdatedDate = opened });
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Stamp(id)!.Value.Should().BeAfter(opened);

        // Mốc cũ dùng lại sau khi đã lưu ⇒ lệch (người ghi sau KHÔNG thắng nữa).
        (await _rig.Request().Service.Edit(new EditTicketPriceForHourCommand { Id = id, Name = "C", IsActive = false, ExpectedUpdatedDate = opened })).Field.Should().Be(CatalogEditStamp.Field);
    }

    /// <summary>Concurrency token UpdatedDate: người khác ghi chen giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ ERR-STATE (không còn «Dữ liệu không tồn tại» khi hàng vẫn còn), không ghi.</summary>
    [Fact]
    public async Task SuaTieuDe_NguoiKhacGhiChen_ConcurrencyToken_ErrState()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<App.Modules.PMS.Domain.TicketPriceForHour>().Any(e => e.State == EntityState.Modified),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET Name = 'Nguoi khac', UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.Edit(new EditTicketPriceForHourCommand { Id = id, Name = "Cua toi", IsActive = false, ExpectedUpdatedDate = _rig.Stamp(id) });

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Rows($"SELECT Name FROM \"TicketPriceForHour\" WHERE Id = {id}").Should().ContainSingle().Which.Should().Be("A", "tên của tôi KHÔNG được ghi (lượt chen chạy trên cùng kết nối nên huỷ theo giao dịch)");
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Sửa mốc: thiếu bản chụp ⇒ «thiếu mốc»; giờ / một giá đã bị người khác đổi so với lúc mở ⇒ ERR-STATE, không ghi; bản chụp đúng ⇒ ghi.</summary>
    [Fact]
    public async Task SuaMoc_BanChupLech_ErrState_KhongGhi()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 2, 1000);
        var change = _rig.EditOf(item, Rig.NewItem(header, 2, 5000));

        var noSnapshot = _rig.EditOf(item, Rig.NewItem(header, 2, 5000));
        noSnapshot.Expected = null;
        (await _rig.Request().Items.Edit(noSnapshot)).Message.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        _rig.Execute($"UPDATE \"TicketPriceForHourItem\" SET PriceFriday = '999.0' WHERE Id = {item}");   // người khác đổi giá Thứ sáu sau lúc mở
        var stale = await _rig.Request().Items.Edit(change);
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT PriceMonday FROM \"TicketPriceForHourItem\" WHERE Id = {item}").Single().Should().StartWith("1001");

        var fresh = _rig.EditOf(item, Rig.NewItem(header, 2, 5000));
        (await _rig.Request().Items.Edit(fresh)).Status.Should().BeTrue();
        _rig.Rows($"SELECT PriceMonday FROM \"TicketPriceForHourItem\" WHERE Id = {item}").Single().Should().StartWith("5001");
    }

    /// <summary>Giờ + bảy giá là concurrency token: người khác đổi mốc giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ ERR-STATE, không ghi.</summary>
    [Fact]
    public async Task SuaMoc_NguoiKhacGhiChen_ConcurrencyToken_ErrState()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 2, 1000);
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceForHourItem>().Any(e => e.State == EntityState.Modified),
            Competitor = $"UPDATE \"TicketPriceForHourItem\" SET PriceSunday = '7.0' WHERE Id = {item}",   // SQLite lưu decimal dạng chữ «n.0» như EF
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Items.Edit(_rig.EditOf(item, Rig.NewItem(header, 2, 5000)));

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Field).Should().Be((false, CatalogEditStamp.Field), request.Errors);
        _rig.Rows($"SELECT PriceMonday FROM \"TicketPriceForHourItem\" WHERE Id = {item}").Single().Should().StartWith("1001", "giá mới KHÔNG được ghi (lượt chen chạy trên cùng kết nối nên huỷ theo giao dịch)");
    }

    /// <summary>Xoá mốc chạy trong giao dịch SERIALIZABLE (trước là RepeatableRead mặc định).</summary>
    [Fact]
    public async Task XoaMoc_Serializable()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 2);
        var isolation = new TicketPriceForHourIsolationRecorder();

        (await _rig.Request(interceptors: isolation).Items.Delete(item)).Status.Should().BeTrue();

        isolation.Last.Should().Be(IsolationLevel.Serializable);
    }

    /// <summary>A-143: Xoá mốc mà DELETE chạm 0 dòng (giờ + bảy giá là concurrency token) — hàng CÒN (người khác vừa sửa) ⇒ ERR-STATE như nhánh Sửa; hàng MẤT (người khác đã xoá) ⇒ «Dữ liệu không tồn tại». Không EV-22.</summary>
    [Fact]
    public async Task XoaMoc_NguoiKhacGhiChen_ConLaErrState_MatLaKhongTonTai()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var changed = await _rig.CreateItemAsync(header, 2);
        var gone = await _rig.CreateItemAsync(header, 3);
        static bool Deleting(Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker t) => t.Entries<TicketPriceForHourItem>().Any(e => e.State == EntityState.Deleted);

        var race = new TicketPriceForHourRaceInterceptor { When = Deleting, Competitor = $"UPDATE \"TicketPriceForHourItem\" SET PriceSunday = '7.0' WHERE Id = {changed}" };
        var request = _rig.Request(interceptors: race);
        var response = await request.Items.Delete(changed);
        race.Fired.Should().BeTrue();
        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHourItem\" WHERE Id = {changed}").Should().Be(1, "không xoá mốc người khác vừa sửa");
        request.Events.Events.Should().BeEmpty();

        var raceGone = new TicketPriceForHourRaceInterceptor { When = Deleting, Competitor = $"DELETE FROM \"TicketPriceForHourItem\" WHERE Id = {gone}" };
        var committed = new TicketPriceAfterRollbackInterceptor { After = () => _rig.Execute($"DELETE FROM \"TicketPriceForHourItem\" WHERE Id = {gone}") };
        var goneRequest = _rig.Request(interceptors: new Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] { raceGone, committed });
        var goneResponse = await goneRequest.Items.Delete(gone);
        (raceGone.Fired, committed.Fired).Should().Be((true, true));
        (goneResponse.Status, goneResponse.Message).Should().Be((false, ResponseMessages.NotFound), goneRequest.Errors);
        goneRequest.Events.Events.Should().BeEmpty();
    }

    /// <summary>Bế tắc 1205 ở Sửa / Xoá tiêu đề, Thêm / Sửa / Xoá mốc ⇒ câu «ghi cùng lúc» (ConcurrentWrite), không phải lỗi hệ thống; không ghi.</summary>
    [Fact]
    public async Task Deadlock_TieuDeVaMoc_ConcurrentWrite()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var empty = await _rig.CreateHeaderAsync("Rong");
        var item = await _rig.CreateItemAsync(header, 2);
        TicketPriceDeadlockInterceptor Any() => new() { When = t => t.Entries().Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && e.Entity is App.Modules.PMS.Domain.TicketPriceForHour or TicketPriceForHourItem) };

        (await _rig.Request(interceptors: Any()).Service.Edit(new EditTicketPriceForHourCommand { Id = header, Name = "B", IsActive = false, ExpectedUpdatedDate = _rig.Stamp(header) })).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Service.Delete(empty)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Create(Rig.NewItem(header, 5))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Edit(_rig.EditOf(item, Rig.NewItem(header, 2, 9)))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Delete(item)).Message.Should().Be(ResponseMessages.ConcurrentWrite);

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(1);
        _rig.Rows($"SELECT Name FROM \"TicketPriceForHour\" WHERE Id = {header}").Should().Equal("A");
    }

    /// <summary>Lô Ngừng hoạt động: dòng bị người khác ghi chen ⇒ lỗi dòng ERR-STATE (MapFailure, không «Lỗi xử lý bản ghi»); dòng khác vẫn tắt, mốc mới không lùi.</summary>
    [Fact]
    public async Task LoNgungHoatDong_GhiChen_ErrState_MapFailure()
    {
        var a = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        var b = await _rig.CreateActiveAsync("B", Rig.Suite, Rig.Walkin, 1);
        var before = _rig.Stamp(b)!.Value;
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<App.Modules.PMS.Domain.TicketPriceForHour>().Any(e => e.State == EntityState.Modified && e.Entity.Id == a),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {a}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [a, b] });

        interceptor.Fired.Should().BeTrue();
        response.Data!.SuccessIds.Should().Equal(b);
        response.Data.Failed.Select(x => (x.Id, x.Code, x.Message)).Should().Equal((a, HotelCatalogWriteErrors.CodeErrState, CatalogEditStamp.StateChangedMessage));
        _rig.Stamp(b)!.Value.Should().BeAfter(before);
    }

    /// <summary>Tham số giá giờ: GetSetting trả khách sạn + mốc; mốc lệch / hộp mở lúc chưa có dòng mà nay đã có ⇒ ERR-STATE (không ghi đè); khách sạn của hộp khác khách sạn đang làm việc ⇒ từ chối, không ghi.</summary>
    [Fact]
    public async Task ThamSo_MocVaKhachSan()
    {
        var initial = (await _rig.Request().Settings.GetAsync()).Data!;
        (initial.HotelId, initial.CreatedDate, initial.UpdatedDate).Should().Be((1, (DateTime?)null, (DateTime?)null));

        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 3);
        var read = (await _rig.Request().Settings.GetAsync()).Data!;
        read.HotelId.Should().Be(1);
        var stamp = CatalogEditStamp.Of(read.UpdatedDate, read.CreatedDate!.Value);

        var openedEmpty = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1 });
        (openedEmpty.Status, openedEmpty.Message, openedEmpty.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingConflict, CatalogEditStamp.Field));
        var stale = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1, ExpectedUpdatedDate = stamp.AddSeconds(-1) });
        stale.Field.Should().Be(CatalogEditStamp.Field);

        var otherHotel = _rig.Request(Rig.Dept2);
        var wrong = await otherHotel.Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1, ExpectedUpdatedDate = stamp });
        (wrong.Status, wrong.Message, wrong.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelChanged, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\" WHERE HotelId = 2").Should().Be(0, "không ghi tham số sang khách sạn đang làm việc mới");
        otherHotel.Events.Events.Should().BeEmpty();

        var ok = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 3, HotelId = 1, ExpectedUpdatedDate = stamp });
        ok.Status.Should().BeTrue(ok.Message);
        _rig.SettingStamp()!.Value.Should().BeAfter(stamp);
        _rig.Rows("SELECT HourTierMode FROM \"TicketPriceHourSetting\" WHERE HotelId = 1").Should().Equal("1");
    }

    /// <summary>A-143: HotelId BẮT BUỘC. Hộp mở ở khách sạn 1 lúc CHƯA có dòng (mốc trống) rồi người dùng đổi sang khách sạn 2 (cũng chưa có dòng):
    /// thiếu HotelId ⇒ từ chối (bộ kiểm lệnh + dịch vụ); HotelId = 1 ≠ khách sạn đang làm việc ⇒ từ chối; cả hai KHÔNG chèn dòng nào ở khách sạn 2.</summary>
    [Fact]
    public async Task ThamSo_HotelIdBatBuoc_KhongChenNhamKhachSan2()
    {
        var missing = new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 2 };
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(missing, new(missing), results, validateAllProperties: true);
        results.Select(x => (x.ErrorMessage, x.MemberNames.Single())).Should().Equal((TicketPriceForHourRules.MsgSettingHotelMissing, nameof(SaveTicketPriceHourSettingCommand.HotelId)));

        var noHotel = _rig.Request(Rig.Dept2);
        var rejected = await noHotel.Settings.SaveAsync(missing);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelMissing, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        noHotel.Events.Events.Should().BeEmpty();

        var otherHotel = _rig.Request(Rig.Dept2);
        var wrong = await otherHotel.Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 2, HotelId = 1 });
        (wrong.Status, wrong.Message, wrong.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelChanged, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        otherHotel.Events.Events.Should().BeEmpty();

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\"").Should().Be(0, "không có dòng nào ở khách sạn 2 (cũng không ở khách sạn 1)");
        _rig.Logs().Should().BeEmpty();
    }

    /// <summary>Hàm thuần SameTier: khớp đủ tám cột; lệch một cột / thiếu bản chụp ⇒ false.</summary>
    [Fact]
    public void SameTier_HamThuan()
    {
        var snapshot = new TicketPriceItemExpected { Hour = 2, PriceMonday = 1, PriceTuesday = 2, PriceWednesday = 3, PriceThursday = 4, PriceFriday = 5, PriceSaturday = 6, PriceSunday = 7 };
        RatePriceRules.SameTier(snapshot, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeTrue();
        RatePriceRules.SameTier(snapshot, 3, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse("giờ lệch");
        RatePriceRules.SameTier(snapshot, 2, 1, 2, 3, 4, 5, 6, 8).Should().BeFalse("giá Chủ nhật lệch");
        RatePriceRules.SameTier(snapshot, 2, 1.00m, 2, 3, 4, 5, 6, 7).Should().BeTrue("decimal so theo giá trị, không theo số chữ số lẻ");
        RatePriceRules.SameTier(null, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse();
        RatePriceRules.SameTier(new TicketPriceItemExpected { Hour = 2 }, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse("thiếu giá");
    }
}
