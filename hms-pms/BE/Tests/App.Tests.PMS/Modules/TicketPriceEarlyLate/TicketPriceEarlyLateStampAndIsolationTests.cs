using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.TicketPriceForHour;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// A-141 / A-142 (Dev chốt theo đề xuất reviewer 2026-12-03) cho phụ phí đến sớm / về muộn: mốc khoá lạc quan của lệnh Sửa tiêu đề, khoá lạc quan của mốc (giờ + bảy giá), Xoá mốc SERIALIZABLE,
/// bế tắc 1205 ⇒ ConcurrentWrite, lô nối MapFailure, Thêm mốc ĐỌC LẠI tiêu đề cha sau khi ghi (như giá theo giờ).
/// </summary>
public sealed class TicketPriceEarlyLateStampAndIsolationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Sửa tiêu đề: thiếu mốc / mốc lệch ⇒ không ghi; người khác ghi chen ⇒ concurrency token ⇒ ERR-STATE; mốc đúng ⇒ mốc mới lớn hơn.</summary>
    [Fact]
    public async Task SuaTieuDe_Moc_ErrState_VaToken()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var opened = _rig.Stamp(id)!.Value;

        (await _rig.Request().Service.Edit(new EditTicketPriceEALCheckInCommand { Id = id, Name = "B", IsActive = false })).Message.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);
        var stale = await _rig.Request().Service.Edit(new EditTicketPriceEALCheckInCommand { Id = id, Name = "B", IsActive = false, ExpectedUpdatedDate = opened.AddTicks(-1) });
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));

        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET Name = 'Nguoi khac', UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}",
        };
        var raced = _rig.Request(interceptors: interceptor);
        var response = await raced.Service.Edit(new EditTicketPriceEALCheckInCommand { Id = id, Name = "B", IsActive = false, ExpectedUpdatedDate = opened });
        interceptor.Fired.Should().BeTrue();
        response.Field.Should().Be(CatalogEditStamp.Field, raced.Errors);
        _rig.Rows($"SELECT Name FROM \"TicketPriceEALCheckIn\" WHERE Id = {id}").Should().ContainSingle().Which.Should().Be("A", "tên của tôi KHÔNG được ghi (lượt chen chạy trên cùng kết nối nên huỷ theo giao dịch)");

        (await _rig.Request().Service.Edit(new EditTicketPriceEALCheckInCommand { Id = id, Name = "B", IsActive = false, ExpectedUpdatedDate = opened })).Status.Should().BeTrue();
        _rig.Stamp(id)!.Value.Should().BeAfter(opened);
    }

    /// <summary>Sửa mốc: bản chụp lệch (người khác đổi một giá sau lúc mở) ⇒ ERR-STATE, không ghi; bản chụp đúng ⇒ ghi.</summary>
    [Fact]
    public async Task SuaMoc_BanChupLech_ErrState()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 1);
        var change = _rig.EditOf(item, Rig.NewItem(header, 1, price: 5000));
        _rig.Execute($"UPDATE \"TicketPriceEALCheckInItem\" SET PriceSaturday = '1.0' WHERE Id = {item}");

        var stale = await _rig.Request().Items.Edit(change);
        (stale.Status, stale.Field).Should().Be((false, CatalogEditStamp.Field));
        _rig.Rows($"SELECT PriceMonday FROM \"TicketPriceEALCheckInItem\" WHERE Id = {item}").Single().Should().StartWith("100001");

        (await _rig.Request().Items.Edit(_rig.EditOf(item, Rig.NewItem(header, 1, price: 5000)))).Status.Should().BeTrue();
    }

    /// <summary>Xoá mốc SERIALIZABLE; bế tắc 1205 ở Sửa / Xoá tiêu đề và Thêm / Sửa / Xoá mốc ⇒ ConcurrentWrite, không ghi.</summary>
    [Fact]
    public async Task XoaMocSerializable_VaDeadlock_ConcurrentWrite()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var empty = await _rig.CreateHeaderAsync("Rong");
        var item = await _rig.CreateItemAsync(header, 1);
        var spare = await _rig.CreateItemAsync(header, 2);
        var isolation = new TicketPriceForHourIsolationRecorder();
        (await _rig.Request(interceptors: isolation).Items.Delete(spare)).Status.Should().BeTrue();
        isolation.Last.Should().Be(IsolationLevel.Serializable);

        TicketPriceDeadlockInterceptor Any() => new() { When = t => t.Entries().Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && e.Entity is TicketPriceEALCheckIn or TicketPriceEALCheckInItem) };
        (await _rig.Request(interceptors: Any()).Service.Edit(new EditTicketPriceEALCheckInCommand { Id = header, Name = "B", IsActive = false, ExpectedUpdatedDate = _rig.Stamp(header) })).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Service.Delete(empty)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Create(Rig.NewItem(header, 5))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Edit(_rig.EditOf(item, Rig.NewItem(header, 1, price: 9)))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Items.Delete(item)).Message.Should().Be(ResponseMessages.ConcurrentWrite);

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(1);
    }

    /// <summary>A-143: Xoá mốc mà DELETE chạm 0 dòng (giờ + bảy giá là concurrency token) — hàng CÒN (người khác vừa sửa) ⇒ ERR-STATE như nhánh Sửa; hàng MẤT (người khác đã xoá) ⇒ «Dữ liệu không tồn tại». Không EV-22.</summary>
    [Fact]
    public async Task XoaMoc_NguoiKhacGhiChen_ConLaErrState_MatLaKhongTonTai()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var changed = await _rig.CreateItemAsync(header, 1);
        var gone = await _rig.CreateItemAsync(header, 2);
        static bool Deleting(Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker t) => t.Entries<TicketPriceEALCheckInItem>().Any(e => e.State == EntityState.Deleted);

        var race = new TicketPriceForHourRaceInterceptor { When = Deleting, Competitor = $"UPDATE \"TicketPriceEALCheckInItem\" SET PriceSaturday = '1.0' WHERE Id = {changed}" };
        var request = _rig.Request(interceptors: race);
        var response = await request.Items.Delete(changed);
        race.Fired.Should().BeTrue();
        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\" WHERE Id = {changed}").Should().Be(1, "không xoá mốc người khác vừa sửa");
        request.Events.Events.Should().BeEmpty();

        var raceGone = new TicketPriceForHourRaceInterceptor { When = Deleting, Competitor = $"DELETE FROM \"TicketPriceEALCheckInItem\" WHERE Id = {gone}" };
        var committed = new TicketPriceAfterRollbackInterceptor { After = () => _rig.Execute($"DELETE FROM \"TicketPriceEALCheckInItem\" WHERE Id = {gone}") };
        var goneRequest = _rig.Request(interceptors: new Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] { raceGone, committed });
        var goneResponse = await goneRequest.Items.Delete(gone);
        (raceGone.Fired, committed.Fired).Should().Be((true, true));
        (goneResponse.Status, goneResponse.Message).Should().Be((false, ResponseMessages.NotFound), goneRequest.Errors);
        goneRequest.Events.Events.Should().BeEmpty();
    }

    /// <summary>Thêm mốc ĐỌC LẠI tiêu đề cha SAU khi ghi: tiêu đề bị xoá chen giữa lúc kiểm và lúc ghi ⇒ «Dữ liệu không tồn tại», huỷ cả giao dịch (không mốc mồ côi, không nhật ký, không EV-22).</summary>
    [Fact]
    public async Task ThemMoc_TieuDeBiXoaChen_KhongTonTai_Rollback()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var logs = _rig.Logs().Count;
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckInItem>().Any(e => e.State == EntityState.Added),
            Competitor = $"DELETE FROM \"TicketPriceEALCheckIn\" WHERE Id = {header}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Items.Create(Rig.NewItem(header, 3));

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, ResponseMessages.NotFound), request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(0);
        _rig.Logs().Should().HaveCount(logs);
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Lô Ngừng hoạt động: dòng bị ghi chen ⇒ lỗi dòng ERR-STATE qua MapFailure; dòng khác vẫn tắt.</summary>
    [Fact]
    public async Task LoNgungHoatDong_GhiChen_ErrState_MapFailure()
    {
        var a = await _rig.CreateHeaderAsync("A", Rig.Deluxe, Rig.Walkin);
        await _rig.CreateItemAsync(a, 1);
        await _rig.ActivateAsync(a, "A");
        var b = await _rig.CreateHeaderAsync("B", Rig.Suite, Rig.Walkin);
        await _rig.CreateItemAsync(b, 1);
        await _rig.ActivateAsync(b, "B");
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified && e.Entity.Id == a),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {a}",
        };

        var response = await _rig.Request(interceptors: interceptor).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [a, b] });

        interceptor.Fired.Should().BeTrue();
        response.Data!.SuccessIds.Should().Equal(b);
        response.Data.Failed.Select(x => (x.Id, x.Code)).Should().Equal((a, HotelCatalogWriteErrors.CodeErrState));
    }
}
