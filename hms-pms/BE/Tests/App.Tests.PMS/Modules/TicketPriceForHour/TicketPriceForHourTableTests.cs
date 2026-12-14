using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using HeaderEntity = App.Modules.PMS.Domain.TicketPriceForHour;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Lưu cả bảng giá giờ, xoá bảng và đọc màn (R-04-02-1…23, 41, 42): một giao dịch, khoá lạc quan theo bảng, một bảng đang áp dụng mỗi cặp.</summary>
public sealed class TicketPriceForHourTableTests : IDisposable
{
    private const string Headers = "SELECT Id, IsActive FROM \"TicketPriceForHour\" ORDER BY Id";
    private const string Tiers = "SELECT Hour, CAST(PriceMonday AS INTEGER) FROM \"TicketPriceForHourItem\" ORDER BY Hour";

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ── TẠO ──

    /// <summary>R-04-02-5/19/41/42: tên trống ⇒ «loại phòng · nhóm», trùng thì đánh số; mốc đặt NET; nhật ký mỗi trường dưới Id bảng; một EV-22.</summary>
    [Fact]
    public async Task Tao_TenTrong_DatTenMacDinh_NhatKy_SuKien()
    {
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(Rig.NewTable("", Rig.Suite, Rig.Ota, false, Rig.Tier(2), Rig.Tier(1)), true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Name.Should().Be("Suite · Kenh OTA");
        response.Data.Items.Select(x => x.Hour).Should().Equal(1, 2);
        _rig.Rows("SELECT HotelId, IsActive, CreatedUser, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\"").Should().Equal($"1|0|{Rig.ActorId}|");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\" WHERE IsNET = 1").Should().Be(2);
        _rig.Logs().Should().HaveCount(4 + 2 * 9).And.OnlyContain(x => x.StartsWith($"TicketPriceForHour|{response.Data.Id}|"));
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.HotelId, raised.PriceSet, raised.PartnerGroupId).Should().Be((1, "Hour", (int?)Rig.Ota));
        raised.RoomTypeIds.Should().Equal(Rig.Suite);

        var second = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("   ", Rig.Suite, Rig.Ota), true);
        second.Data!.Name.Should().Be("Suite · Kenh OTA (2)");
    }

    /// <summary>R-04-02-9/11: bảng mới bật sẵn tắt bảng đang áp dụng của CÙNG cặp, không đụng cặp khác; bật bảng cũ lại cũng vậy.</summary>
    [Fact]
    public async Task ApDung_TatBangCuCungCap_KhongDungCapKhac()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var otherRoom = await _rig.CreateActiveAsync("Phong khac", Rig.Suite, Rig.Walkin, 1);
        var otherGroup = await _rig.CreateActiveAsync("Nhom khac", Rig.Deluxe, Rig.Ota, 1);
        var openedBefore = _rig.TableOf(old);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(Rig.NewTable("Moi", Rig.Deluxe, Rig.Walkin, true, Rig.Tier(2)), true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var next = response.Data!.Id;
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|1");
        _rig.Logs(before).Should().Contain($"TicketPriceForHour|{old}|Hoạt động: Hoạt động → Ngừng");
        request.Events.Events.Should().ContainSingle();

        // Người đang mở bảng cũ từ TRƯỚC khi nó bị tắt không được lưu đè để tự bật lại: tắt tự động cũng đẩy mốc khoá (R-04-02-48).
        var late = await _rig.Request().Service.SaveTableAsync(openedBefore, true);
        (late.Status, late.Message, late.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|1");

        await _rig.ActivateAsync(old);
        _rig.Rows(Headers).Should().Equal($"{old}|1", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|0");
    }

    // ── KIỂM ──

    /// <summary>R-04-02-10/14…17: giá trị sai ⇒ đúng câu, đúng ô, không ghi gì.</summary>
    [Fact]
    public async Task GiaTriSai_KhongGhi()
    {
        var fractional = Rig.Tier(1);
        fractional.PriceFriday = 10.5m;
        var missing = Rig.Tier(1);
        missing.PriceWednesday = null;
        var noFlag = Rig.NewTable("A");
        noFlag.IsActive = null;

        var cases = new (SaveTicketPriceForHourTableCommand Command, string Message, string Field)[]
        {
            (Rig.NewTable("A", isActive: true), TicketPriceForHourRules.MsgNoItems, "IsActive"),
            (Rig.NewTable("A", tiers: [Rig.Tier(1), Rig.Tier(1)]), TicketPriceForHourRules.MsgDuplicateHour, "Hour"),
            (Rig.NewTable("A", tiers: [Rig.Tier(25)]), TicketPriceForHourRules.MsgHourInvalid, "Hour"),
            (Rig.NewTable("A", tiers: [Rig.Tier(-1)]), TicketPriceForHourRules.MsgHourInvalid, "Hour"),
            (Rig.NewTable("A", tiers: [fractional]), TicketPriceForHourRules.MsgPriceInvalid, "PriceFriday"),
            (Rig.NewTable("A", tiers: [missing]), TicketPriceForHourRules.MsgPriceInvalid, "PriceWednesday"),
            (Rig.NewTable("A", tiers: [.. Enumerable.Range(0, 26).Select(x => Rig.Tier(x))]), TicketPriceForHourRules.MsgTooManyTiers, "Items"),
            (Rig.NewTable("A", tiers: [Rig.Tier(1, id: 5), Rig.Tier(2, id: 5)]), TicketPriceForHourRules.MsgTierRepeated, "Id"),
            (noFlag, "Trạng thái áp dụng không được để trống", "IsActive"),
        };

        foreach (var (command, message, field) in cases)
        {
            var response = await _rig.Request().Service.SaveTableAsync(command, true);
            (response.Status, response.Message, response.Field).Should().Be((false, message, field));
        }

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>R-04-02-14/16/17: biên hợp lệ — 25 mốc 0..24, giá 0 và trần.</summary>
    [Fact]
    public async Task BienHopLe_25Moc_Gia0VaTran()
    {
        var tiers = Enumerable.Range(0, 25).Select(x => Rig.Tier(x)).ToArray();
        tiers[0].PriceMonday = 0;
        tiers[24].PriceMonday = 9_999_999_999_999m;

        var response = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("A", isActive: true, tiers: tiers), true);

        response.Status.Should().BeTrue(response.Message);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(25);
    }

    /// <summary>Bộ kiểm thuộc tính của API: tên ≤ 200 sau khi cắt, thiếu cờ / danh sách / giá thì báo đúng câu.</summary>
    [Fact]
    public void BoKiemThuocTinh()
    {
        Messages(Rig.NewTable(new string('a', 201))).Should().Equal("Tên tối đa 200 ký tự");
        Messages(Rig.NewTable(" " + new string('a', 200) + " ")).Should().BeEmpty("cắt khoảng trắng trước khi đếm");
        Messages(new SaveTicketPriceForHourTableCommand()).Should().BeEquivalentTo(["Trạng thái áp dụng không được để trống", "Thiếu danh sách mốc giờ"]);
        var tier = Rig.Tier(1);
        tier.PriceWednesday = null;
        Messages(tier).Should().Equal("Giá Thứ tư không được để trống");
        Messages(new DeleteTicketPriceForHourTableCommand { Id = 1 }).Should().Equal(CatalogEditStamp.ExpectedRequiredMessage);
    }

    /// <summary>R-04-02-2: loại phòng / nhóm của khách sạn khác (403) hoặc không tồn tại ⇒ không ghi.</summary>
    [Fact]
    public async Task ThamChieuKhachSanKhacHoacKhongTonTai_KhongGhi()
    {
        var cross = _rig.Request();
        (await cross.Service.SaveTableAsync(Rig.NewTable("X", Rig.OtherHotelRoomType), true)).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().NotBeNull();

        var crossGroup = _rig.Request();
        (await crossGroup.Service.SaveTableAsync(Rig.NewTable("X", partnerGroupId: Rig.OtherHotelGroup), true)).Status.Should().BeFalse();
        crossGroup.Hotel.Violation.Should().NotBeNull();

        (await _rig.Request().Service.SaveTableAsync(Rig.NewTable("X", 999), true)).Message.Should().Be(TicketPriceForHourRules.MsgRoomTypeInvalid);
        (await _rig.Request().Service.SaveTableAsync(Rig.NewTable("X", partnerGroupId: 999), true)).Message.Should().Be(TicketPriceForHourRules.MsgPartnerGroupInvalid);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(0);
    }

    /// <summary>R-04-02-5/6/8: tên duy nhất trong khách sạn (loại trừ chính nó, khách sạn khác dùng lại được); sửa không được bỏ trống tên, không đổi loại phòng / nhóm.</summary>
    [Fact]
    public async Task Ten_VaTruongKhongDoiDuoc()
    {
        var first = await _rig.CreateHeaderAsync("Gia gio A");
        var duplicate = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("Gia gio A", Rig.Suite, Rig.Ota), true);
        (duplicate.Status, duplicate.Message, duplicate.Field).Should().Be((false, "Tên đã tồn tại", "Name"));

        var other = await _rig.CreateHeaderAsync("Gia gio B", Rig.Suite);
        var rename = _rig.TableOf(other);
        rename.Name = "Gia gio A";
        (await _rig.Request().Service.SaveTableAsync(rename, true)).Message.Should().Be("Tên đã tồn tại");
        (await _rig.Request().Service.SaveTableAsync(_rig.TableOf(first), true)).Status.Should().BeTrue("loại trừ chính nó");

        var blank = _rig.TableOf(first);
        blank.Name = " ";
        (await _rig.Request().Service.SaveTableAsync(blank, true)).Message.Should().Be(TicketPriceForHourRules.MsgNameMissing);
        var room = _rig.TableOf(first);
        room.RoomTypeId = Rig.Suite;
        (await _rig.Request().Service.SaveTableAsync(room, true)).Message.Should().Be(TicketPriceForHourRules.MsgRoomTypeImmutable);
        var group = _rig.TableOf(first);
        group.PartnerGroupId = Rig.Ota;
        (await _rig.Request().Service.SaveTableAsync(group, true)).Message.Should().Be(TicketPriceForHourRules.MsgPartnerGroupImmutable);

        await _rig.CreateHeaderAsync("Gia gio A", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(3);
    }

    // ── SỬA ──

    /// <summary>Một lần lưu vừa bỏ, vừa sửa, vừa thêm mốc: đúng dữ liệu, đúng dòng nhật ký, mốc bảng tăng, một EV-22.</summary>
    [Fact]
    public async Task Sua_ThemSuaBoMoc_MotLan()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100), Rig.Tier(2, 200), Rig.Tier(3, 300)]));
        var opened = _rig.Stamp(id)!.Value;
        var command = _rig.TableOf(id);
        command.Items!.RemoveAt(2);
        command.Items[1].PriceSunday = 900;
        command.Items.Add(Rig.Tier(5, 500));
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(command, true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Items.Select(x => x.Hour).Should().Equal(1, 2, 5);
        _rig.Rows(Tiers).Should().Equal("1|101", "2|201", "5|501");
        _rig.Stamp(id)!.Value.Should().BeAfter(opened);
        _rig.Logs(before).Select(x => x.Split('|')[2]).Should().HaveCount(19)
            .And.Contain("Mốc 2 giờ · Giá Chủ nhật: 207 → 900")
            .And.Contain("Mốc 3 giờ · Giờ: 3 → (trống)")
            .And.Contain("Mốc 5 giờ · Giờ: (trống) → 5");
        request.Events.Events.Should().ContainSingle();
    }

    /// <summary>R-04-02-15: hai mốc đổi giờ cho nhau, dồn giờ, dời sang giờ trống — không vướng chỉ mục (bảng, giờ); dời sang giờ trống giữ nguyên Id.</summary>
    [Fact]
    public async Task Sua_DoiChoGio()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100), Rig.Tier(2, 200), Rig.Tier(3, 300)]));

        var swap = _rig.TableOf(id);
        (swap.Items![0].Hour, swap.Items[1].Hour) = (2, 1);
        var request = _rig.Request();
        var swapped = await request.Service.SaveTableAsync(swap, true);
        swapped.Status.Should().BeTrue(swapped.Message + request.Errors);
        _rig.Rows(Tiers).Should().Equal("1|201", "2|101", "3|301");

        var shift = _rig.TableOf(id);
        (shift.Items![0].Hour, shift.Items[1].Hour) = (2, 4);
        (await _rig.Request().Service.SaveTableAsync(shift, true)).Status.Should().BeTrue();
        _rig.Rows(Tiers).Should().Equal("2|201", "3|301", "4|101");

        var move = _rig.TableOf(id);
        var movedId = move.Items![1].Id;
        move.Items[1].Hour = 7;
        (await _rig.Request().Service.SaveTableAsync(move, true)).Status.Should().BeTrue();
        _rig.Rows($"SELECT Hour FROM \"TicketPriceForHourItem\" WHERE Id = {movedId}").Should().Equal("7");
    }

    /// <summary>R-04-02-44: không đổi gì ⇒ không ghi, không nhật ký, không EV-22, mốc bảng đứng yên.</summary>
    [Fact]
    public async Task Sua_KhongDoi_KhongGhi()
    {
        var id = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 2);
        var stamp = _rig.Stamp(id);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        (await request.Service.SaveTableAsync(_rig.TableOf(id), canRemoveTiers: false)).Status.Should().BeTrue(request.Errors);

        _rig.Stamp(id).Should().Be(stamp);
        _rig.Logs(before).Should().BeEmpty();
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Bỏ mốc đòi quyền Xoá; sửa giá thì không.</summary>
    [Fact]
    public async Task Sua_BoMoc_CanQuyenXoa()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100), Rig.Tier(2, 200)]));
        var remove = _rig.TableOf(id);
        remove.Items!.RemoveAt(1);

        var refused = await _rig.Request().Service.SaveTableAsync(remove, canRemoveTiers: false);
        (refused.Status, refused.Message, refused.Field).Should().Be((false, TicketPriceForHourRules.MsgTierDeleteForbidden, "Items"));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(2);

        var change = _rig.TableOf(id);
        change.Items![0].PriceMonday = 7;
        (await _rig.Request().Service.SaveTableAsync(change, canRemoveTiers: false)).Status.Should().BeTrue();
    }

    // ── KHOÁ LẠC QUAN / ĐỒNG THỜI ──

    /// <summary>A-141: thiếu mốc khoá / mốc cũ / mốc giờ không còn thuộc bảng ⇒ từ chối, không ghi.</summary>
    [Fact]
    public async Task Sua_DuLieuCu_TuChoi_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100)]));

        var missing = _rig.TableOf(id);
        missing.ExpectedUpdatedDate = null;
        (await _rig.Request().Service.SaveTableAsync(missing, true)).Message.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var stale = _rig.TableOf(id);
        var change = _rig.TableOf(id);
        change.Items![0].PriceMonday = 7;
        await _rig.SaveAsync(change);
        stale.Name = "B";
        var rejected = await _rig.Request().Service.SaveTableAsync(stale, true);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), "sửa giá mốc cũng đẩy mốc khoá của bảng");

        var unknown = _rig.TableOf(id);
        unknown.Items![0].Id = 9999;
        (await _rig.Request().Service.SaveTableAsync(unknown, true)).Field.Should().Be(CatalogEditStamp.Field);
        _rig.Rows("SELECT Name FROM \"TicketPriceForHour\"").Should().Equal("A");
    }

    /// <summary>R-04-02-20: Id mốc CÓ THẬT nhưng của bảng khác (cùng hay khác khách sạn) ⇒ từ chối, không bảng nào đổi.</summary>
    [Fact]
    public async Task Sua_MocCuaBangKhac_TuChoi_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100)]));
        var sameHotel = await _rig.SaveAsync(Rig.NewTable("B", Rig.Suite, tiers: [Rig.Tier(1, 200)]));
        var otherHotel = await _rig.SaveAsync(Rig.NewTable("H2", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, false, Rig.Tier(1, 300)), Rig.Dept2);
        var all = "SELECT TicketPriceForHourId, Hour, CAST(PriceMonday AS INTEGER) FROM \"TicketPriceForHourItem\" ORDER BY TicketPriceForHourId";
        var saved = _rig.Rows(all);

        foreach (var foreign in new[] { sameHotel, otherHotel })
        {
            var command = _rig.TableOf(id);
            command.Items![0].Id = _rig.TableOf(foreign).Items![0].Id;
            command.Items[0].PriceMonday = 9;

            var response = await _rig.Request().Service.SaveTableAsync(command, true);

            (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        }

        _rig.Rows(all).Should().Equal(saved);
    }

    /// <summary>Người khác ghi chen giữa lúc nạp và lúc lưu (mốc bảng là concurrency token) ⇒ ERR-STATE, không ghi.</summary>
    [Fact]
    public async Task Sua_GhiChen_ErrState()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100)]));
        var command = _rig.TableOf(id);
        command.Name = "Cua toi";
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<HeaderEntity>().Any(e => e.State == EntityState.Modified),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.SaveTableAsync(command, true);

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Rows("SELECT Name FROM \"TicketPriceForHour\"").Should().Equal("A");
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>R-04-02-12: hai người cùng bật cho một cặp ⇒ chỉ mục lọc từ chối, rollback toàn bộ, đúng câu — cả khi sửa lẫn khi tạo mới.</summary>
    [Fact]
    public async Task ApDungDongThoi_ViPhamChiMucLoc_HuyToanBo()
    {
        var mine = await _rig.SaveAsync(Rig.NewTable("Cua toi", tiers: [Rig.Tier(1)]));
        var theirs = await _rig.CreateHeaderAsync("Cua ho");
        var command = _rig.TableOf(mine);
        command.IsActive = true;
        var before = _rig.Logs().Count;
        var edit = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<HeaderEntity>().Any(e => e.State == EntityState.Modified && e.Entity.IsActive),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {theirs}",
        };

        var request = _rig.Request(interceptors: edit);
        var response = await request.Service.SaveTableAsync(command, true);

        edit.Fired.Should().BeTrue("tình huống đua phải được dựng");
        (response.Status, response.Message).Should().Be((false, TicketPriceForHourRules.MsgActiveConflict), request.Errors);

        var insert = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<HeaderEntity>().Any(e => e.State == EntityState.Added && e.Entity.IsActive),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {theirs}",
        };
        var second = _rig.Request(interceptors: insert);
        var created = await second.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Tier(1)]), true);

        insert.Fired.Should().BeTrue();
        (created.Status, created.Message).Should().Be((false, TicketPriceForHourRules.MsgActiveConflict), second.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE IsActive = 1").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(2);
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>Bảng đang bị tắt đã đổi giữa chừng ⇒ câu xung đột áp dụng, không ghi.</summary>
    [Fact]
    public async Task ApDung_BangBiTatVuaDoi_XungDotApDung()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<HeaderEntity>().Any(e => e.State == EntityState.Modified && e.Entity.Id == old),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {old}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Tier(1)]), true);

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, TicketPriceForHourRules.MsgActiveConflict), request.Errors);
        _rig.Rows(Headers).Should().Equal($"{old}|1");
    }

    /// <summary>A-145: lưu và xoá chạy Serializable; loại phòng / nhóm được đọc lại TRONG giao dịch ghi.</summary>
    [Fact]
    public async Task Serializable_VaDocThamChieuTrongGiaoDich()
    {
        var probe = new TicketPriceReferenceReadProbe();
        var isolation = new TicketPriceForHourIsolationRecorder();
        var request = _rig.Request(interceptors: [probe, isolation]);

        var response = await request.Service.SaveTableAsync(Rig.NewTable("A"), true);

        response.Status.Should().BeTrue(request.Errors);
        isolation.Last.Should().Be(IsolationLevel.Serializable);
        probe.Touching("RoomType", "TicketPriceForHour").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction);
        probe.Touching("PartnerGroup", "TicketPriceForHour").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction);

        var removal = new TicketPriceForHourIsolationRecorder();
        var id = response.Data!.Id;
        (await _rig.Request(interceptors: removal).Service.DeleteTableAsync(Delete(id))).Status.Should().BeTrue();
        removal.Last.Should().Be(IsolationLevel.Serializable);
    }

    /// <summary>A-142: bế tắc 1205 ở lưu / xoá ⇒ câu «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task Deadlock_ConcurrentWrite_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1)]));
        TicketPriceDeadlockInterceptor Any() => new() { When = t => t.Entries().Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && e.Entity is HeaderEntity or TicketPriceForHourItem) };
        var rename = _rig.TableOf(id);
        rename.Name = "B";

        (await _rig.Request(interceptors: Any()).Service.SaveTableAsync(rename, true)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Service.SaveTableAsync(Rig.NewTable("C", Rig.Suite), true)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Any()).Service.DeleteTableAsync(Delete(id))).Message.Should().Be(ResponseMessages.ConcurrentWrite);

        _rig.Rows("SELECT Name FROM \"TicketPriceForHour\"").Should().Equal("A");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(1);
    }

    /// <summary>R-04-02-41: bên nhận EV-22 từ chối ⇒ rollback cả lệnh, không nhật ký.</summary>
    [Fact]
    public async Task PhatSuKienLoi_RollbackCaLenh()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1, 100), Rig.Tier(2, 200)]));
        var command = _rig.TableOf(id);
        command.Name = "B";
        command.Items!.RemoveAt(0);
        command.Items.Add(Rig.Tier(3, 300));
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Service.SaveTableAsync(command, true)).Status.Should().BeFalse();

        _rig.Rows("SELECT Name, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\"").Should().Equal("A|");
        _rig.Rows(Tiers).Should().Equal("1|101", "2|201");
        _rig.Logs(before).Should().BeEmpty();
    }

    // ── XOÁ ──

    /// <summary>R-04-02-21: xoá bảng xoá luôn mọi mốc, nhật ký đủ, một EV-22, tên dùng lại được; xoá lần hai ⇒ không tồn tại.</summary>
    [Fact]
    public async Task Xoa_CaBangVaMoc()
    {
        var id = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 2);
        var command = Delete(id);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.DeleteTableAsync(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Items.Should().HaveCount(2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(2 * 9 + 4).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        request.Events.Events.Should().ContainSingle();
        (await _rig.Request().Service.DeleteTableAsync(command)).Message.Should().Be(ResponseMessages.NotFound);
        await _rig.CreateHeaderAsync("A");
    }

    /// <summary>A-141: xoá bảng người khác vừa sửa ⇒ ERR-STATE, không xoá.</summary>
    [Fact]
    public async Task Xoa_MocCu_ErrState()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var command = Delete(id);
        await _rig.CreateItemAsync(id, 1);

        var response = await _rig.Request().Service.DeleteTableAsync(command);

        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(1);
    }

    /// <summary>R-04-02-22: còn bản ghi tham chiếu mốc ⇒ không bỏ được mốc, không xoá được bảng; câu báo gộp theo tên bảng.</summary>
    [Fact]
    public async Task ConThamChieu_ChanBoMocVaXoaBang()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Tier(1), Rig.Tier(2)]));
        var counter = new Mock<ITicketPriceForHourReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        counter.Setup(x => x.CountItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceForHourReferenceCount("BangKhac", 2)]);
        var remove = _rig.TableOf(id);
        remove.Items!.RemoveAt(1);

        (await _rig.Request(counter: counter.Object).Service.SaveTableAsync(remove, true)).Message.Should().Be("Không thể xoá vì còn 2 bản ghi tham chiếu (BangKhac: 2)");
        (await _rig.Request(counter: counter.Object).Service.DeleteTableAsync(Delete(id))).Message.Should().Be("Không thể xoá vì còn 4 bản ghi tham chiếu (BangKhac: 4)");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(2);
    }

    // ── PHẠM VI KHÁCH SẠN / ĐỌC MÀN ──

    /// <summary>R-04-02-1/20: khách sạn khác không sửa / xoá được bảng (403).</summary>
    [Fact]
    public async Task KhachSanKhac_KhongSuaXoa()
    {
        var id = await _rig.CreateHeaderAsync("A");

        var save = _rig.Request(Rig.Dept2);
        (await save.Service.SaveTableAsync(_rig.TableOf(id), true)).Status.Should().BeFalse();
        save.Hotel.Violation.Should().NotBeNull();
        var remove = _rig.Request(Rig.Dept2);
        (await remove.Service.DeleteTableAsync(Delete(id))).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().NotBeNull();
        _rig.Rows("SELECT Name, HotelId FROM \"TicketPriceForHour\"").Should().Equal("A|1");
    }

    /// <summary>Đọc màn: nhóm đang dùng + nhóm ngừng còn bảng; tự chọn nhóm đang có giá; chỉ bảng và loại phòng của khách sạn đang mở; mốc giờ tăng dần; tham số và phút ân hạn.</summary>
    [Fact]
    public async Task DocMan()
    {
        var walkin = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 3, 1);
        var draft = await _rig.CreateHeaderAsync("Nhap", Rig.Suite, Rig.Ota);
        await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.StoppedGroup, 1);
        await _rig.CreateHeaderAsync("B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {Rig.Suite}");

        var board = (await _rig.Request().Service.GetBoardAsync(new())).Data!;

        board.PartnerGroupId.Should().Be(Rig.Walkin);
        board.PartnerGroups.Select(x => (x.Id, x.Status, x.HasActivePrice)).Should().Equal((Rig.Ota, true, false), (Rig.Walkin, true, true), (Rig.StoppedGroup, false, true));
        board.Tables.Should().ContainSingle().Which.Id.Should().Be(walkin);
        board.Tables[0].Items.Select(x => x.Hour).Should().Equal(1, 3);
        board.RoomTypes.Select(x => x.Id).Should().Equal(Rig.Deluxe);
        (board.HourTierMode, board.HourToDayAfterHours, board.GraceMinutes).Should().Be((EHourTierMode.SmallestNotBelow, null, Rig.MinutesBlock));

        _rig.SeedSetting(EHourTierMode.LargestNotAbove, 3);
        var ota = (await _rig.Request().Service.GetBoardAsync(new() { PartnerGroupId = Rig.Ota })).Data!;
        ota.Tables.Should().ContainSingle().Which.Id.Should().Be(draft);
        ota.RoomTypes.Select(x => (x.Id, x.Status)).Should().Equal((Rig.Deluxe, true), (Rig.Suite, false));
        (ota.HourTierMode, ota.HourToDayAfterHours).Should().Be((EHourTierMode.LargestNotAbove, (int?)3));

        var foreign = _rig.Request();
        var fallback = (await foreign.Service.GetBoardAsync(new() { PartnerGroupId = Rig.OtherHotelGroup })).Data!;
        fallback.PartnerGroupId.Should().Be(Rig.Walkin);
        foreign.Hotel.Violation.Should().BeNull();
    }

    /// <summary>Lệnh xoá với mốc khoá đang lưu.</summary>
    private DeleteTicketPriceForHourTableCommand Delete(int id) => new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id) };

    /// <summary>Các câu lỗi của bộ kiểm thuộc tính.</summary>
    private static List<string> Messages(object command)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new(command), results, validateAllProperties: true);
        return results.Select(x => x.ErrorMessage!).ToList();
    }
}
