using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.TicketPriceForHour;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Lưu cả bảng phụ phí (hai phần «Đến sớm», «Về muộn»), xoá bảng và đọc màn (R-04-03-1…25, 40, 41, 48): một giao dịch, khoá lạc quan theo bảng, một bảng đang áp dụng mỗi cặp.</summary>
public sealed class TicketPriceEarlyLateTableTests : IDisposable
{
    private const string Headers = "SELECT Id, IsActive FROM \"TicketPriceEALCheckIn\" ORDER BY Id";
    private const string Tiers = "SELECT Type, Hour, CAST(PriceMonday AS INTEGER) FROM \"TicketPriceEALCheckInItem\" ORDER BY Type, Hour";

    /// <summary>Số dòng nhật ký của một mốc (loại, giờ, bảy giá, giá NET) và của một bảng (loại phòng, nhóm, tên, hoạt động).</summary>
    private const int TierLines = 10, HeaderLines = 4;

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ── TẠO ──

    /// <summary>R-04-03-5/20/40/41: tên trống ⇒ «loại phòng · nhóm», trùng thì đánh số; mốc đặt NET, xếp đến sớm trước; nhật ký mỗi trường dưới Id bảng; một EV-22.</summary>
    [Fact]
    public async Task Tao_TenTrong_DatTenMacDinh_NhatKy_SuKien()
    {
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(Rig.NewTable("", Rig.Suite, Rig.Ota, false, Rig.Late(1), Rig.Early(2), Rig.Early(1)), true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Name.Should().Be("Suite · Kenh OTA");
        response.Data.Items.Select(x => (x.Type, x.Hour)).Should().Equal(
            (ETicketPriceEALCheckInItemType.CheckInSom, 1), (ETicketPriceEALCheckInItemType.CheckInSom, 2), (ETicketPriceEALCheckInItemType.CheckOutMuon, 1));
        _rig.Rows("SELECT HotelId, IsActive, CreatedUser, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\"").Should().Equal($"1|0|{Rig.ActorId}|");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\" WHERE IsNET = 1").Should().Be(3);
        _rig.Logs().Should().HaveCount(HeaderLines + 3 * TierLines).And.OnlyContain(x => x.StartsWith($"TicketPriceEarlyLate|{response.Data.Id}|"));
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.HotelId, raised.PriceSet, raised.PartnerGroupId).Should().Be((1, RatePriceChangedEvent.Eal, (int?)Rig.Ota));
        raised.RoomTypeIds.Should().Equal(Rig.Suite);

        var second = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("   ", Rig.Suite, Rig.Ota), true);
        second.Data!.Name.Should().Be("Suite · Kenh OTA (2)");
    }

    /// <summary>R-04-03-9/11/48: bảng mới bật sẵn tắt bảng đang áp dụng của CÙNG cặp, không đụng cặp khác; người đang mở bảng cũ không lưu đè để tự bật lại được.</summary>
    [Fact]
    public async Task ApDung_TatBangCuCungCap_KhongDungCapKhac()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var otherRoom = await _rig.CreateActiveAsync("Phong khac", Rig.Suite, Rig.Walkin, 1);
        var otherGroup = await _rig.CreateActiveAsync("Nhom khac", Rig.Deluxe, Rig.Ota, 1);
        var openedBefore = _rig.TableOf(old);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(Rig.NewTable("Moi", Rig.Deluxe, Rig.Walkin, true, Rig.Early(2)), true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var next = response.Data!.Id;
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|1");
        _rig.Logs(before).Should().Contain($"TicketPriceEarlyLate|{old}|Hoạt động: Hoạt động → Ngừng");
        request.Events.Events.Should().ContainSingle();

        var late = await _rig.Request().Service.SaveTableAsync(openedBefore, true);
        (late.Status, late.Message, late.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|1");

        await _rig.ActivateAsync(old);
        _rig.Rows(Headers).Should().Equal($"{old}|1", $"{otherRoom}|1", $"{otherGroup}|1", $"{next}|0");
    }

    // ── KIỂM ──

    /// <summary>R-04-03-10/14…18: giá trị sai ⇒ đúng câu, đúng ô, không ghi gì.</summary>
    [Fact]
    public async Task GiaTriSai_KhongGhi()
    {
        var fractional = Rig.Early(1);
        fractional.PriceFriday = 10.5m;
        var missing = Rig.Late(1);
        missing.PriceWednesday = null;
        var noType = Rig.Early(1);
        noType.Type = null;
        var oddType = Rig.Early(1);
        oddType.Type = (ETicketPriceEALCheckInItemType)7;
        var noFlag = Rig.NewTable("A");
        noFlag.IsActive = null;
        var noList = Rig.NewTable("A");
        noList.Items = null;

        var cases = new (SaveTicketPriceEALTableCommand Command, string Message, string Field)[]
        {
            (Rig.NewTable("A", isActive: true), TicketPriceEALRules.MsgNoItems, "IsActive"),
            (Rig.NewTable("A", tiers: [Rig.Early(1), Rig.Early(1)]), TicketPriceEALRules.MsgDuplicateHour, "Hour"),
            (Rig.NewTable("A", tiers: [Rig.Late(25)]), TicketPriceEALRules.MsgHourInvalid, "Hour"),
            (Rig.NewTable("A", tiers: [Rig.Early(-1)]), TicketPriceEALRules.MsgHourInvalid, "Hour"),
            (Rig.NewTable("A", tiers: [noType]), TicketPriceEALRules.MsgTypeInvalid, "Type"),
            (Rig.NewTable("A", tiers: [oddType]), TicketPriceEALRules.MsgTypeInvalid, "Type"),
            (Rig.NewTable("A", tiers: [fractional]), TicketPriceEALRules.MsgPriceInvalid, "PriceFriday"),
            (Rig.NewTable("A", tiers: [missing]), TicketPriceEALRules.MsgPriceInvalid, "PriceWednesday"),
            (Rig.NewTable("A", tiers: [Rig.Early(1, id: 5), Rig.Early(2, id: 5)]), TicketPriceEALRules.MsgTierRepeated, "Id"),
            (noFlag, "Trạng thái áp dụng không được để trống", "IsActive"),
            (noList, "Thiếu danh sách mốc giờ", "Items"),
        };

        foreach (var (command, message, field) in cases)
        {
            var response = await _rig.Request().Service.SaveTableAsync(command, true);
            (response.Status, response.Message, response.Field).Should().Be((false, message, field));
        }

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>R-04-03-15…18: biên hợp lệ — mỗi phần 25 mốc 0..24 (cùng giờ ở hai phần), giá 0 và trần.</summary>
    [Fact]
    public async Task BienHopLe_HaiPhanDu25Moc_Gia0VaTran()
    {
        var tiers = Enumerable.Range(0, 25).Select(x => Rig.Early(x)).Concat(Enumerable.Range(0, 25).Select(x => Rig.Late(x))).ToArray();
        tiers[0].PriceMonday = 0;
        tiers[^1].PriceMonday = 9_999_999_999_999m;

        var response = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("A", isActive: true, tiers: tiers), true);

        response.Status.Should().BeTrue(response.Message);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(50);
    }

    /// <summary>Bộ kiểm thuộc tính của API: tên ≤ 200 sau khi cắt, thiếu cờ / danh sách / loại / giá thì báo đúng câu.</summary>
    [Fact]
    public void BoKiemThuocTinh()
    {
        Messages(Rig.NewTable(new string('a', 201))).Should().Equal("Tên tối đa 200 ký tự");
        Messages(Rig.NewTable(" " + new string('a', 200) + " ")).Should().BeEmpty("cắt khoảng trắng trước khi đếm");
        Messages(new SaveTicketPriceEALTableCommand()).Should().BeEquivalentTo(["Trạng thái áp dụng không được để trống", "Thiếu danh sách mốc giờ"]);
        var tier = Rig.Early(1);
        tier.PriceWednesday = null;
        tier.Type = null;
        Messages(tier).Should().BeEquivalentTo(["Giá Thứ tư không được để trống", "Loại mốc không được để trống"]);
        Messages(new DeleteTicketPriceEALTableCommand { Id = 1 }).Should().Equal(CatalogEditStamp.ExpectedRequiredMessage);
    }

    /// <summary>R-04-03-2: loại phòng / nhóm của khách sạn khác (403) hoặc không tồn tại ⇒ không ghi.</summary>
    [Fact]
    public async Task ThamChieuKhachSanKhacHoacKhongTonTai_KhongGhi()
    {
        var cross = _rig.Request();
        (await cross.Service.SaveTableAsync(Rig.NewTable("X", Rig.OtherHotelRoomType), true)).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().NotBeNull();

        var crossGroup = _rig.Request();
        (await crossGroup.Service.SaveTableAsync(Rig.NewTable("X", partnerGroupId: Rig.OtherHotelGroup), true)).Status.Should().BeFalse();
        crossGroup.Hotel.Violation.Should().NotBeNull();

        (await _rig.Request().Service.SaveTableAsync(Rig.NewTable("X", 999), true)).Message.Should().Be(TicketPriceEALRules.MsgRoomTypeInvalid);
        (await _rig.Request().Service.SaveTableAsync(Rig.NewTable("X", partnerGroupId: 999), true)).Message.Should().Be(TicketPriceEALRules.MsgPartnerGroupInvalid);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
    }

    /// <summary>R-04-03-5/6/8: tên duy nhất trong khách sạn (loại trừ chính nó, khách sạn khác dùng lại được); sửa không được bỏ trống tên, không đổi loại phòng / nhóm.</summary>
    [Fact]
    public async Task Ten_VaTruongKhongDoiDuoc()
    {
        var first = await _rig.CreateHeaderAsync("Phu phi A");
        var duplicate = await _rig.Request().Service.SaveTableAsync(Rig.NewTable("Phu phi A", Rig.Suite, Rig.Ota), true);
        (duplicate.Status, duplicate.Message, duplicate.Field).Should().Be((false, "Tên đã tồn tại", "Name"));

        var other = await _rig.CreateHeaderAsync("Phu phi B", Rig.Suite);
        var rename = _rig.TableOf(other);
        rename.Name = "Phu phi A";
        (await _rig.Request().Service.SaveTableAsync(rename, true)).Message.Should().Be("Tên đã tồn tại");
        (await _rig.Request().Service.SaveTableAsync(_rig.TableOf(first), true)).Status.Should().BeTrue("loại trừ chính nó");

        var blank = _rig.TableOf(first);
        blank.Name = " ";
        (await _rig.Request().Service.SaveTableAsync(blank, true)).Message.Should().Be(TicketPriceEALRules.MsgNameMissing);
        var room = _rig.TableOf(first);
        room.RoomTypeId = Rig.Suite;
        (await _rig.Request().Service.SaveTableAsync(room, true)).Message.Should().Be(TicketPriceEALRules.MsgRoomTypeImmutable);
        var group = _rig.TableOf(first);
        group.PartnerGroupId = Rig.Ota;
        (await _rig.Request().Service.SaveTableAsync(group, true)).Message.Should().Be(TicketPriceEALRules.MsgPartnerGroupImmutable);

        await _rig.CreateHeaderAsync("Phu phi A", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(3);
    }

    // ── SỬA ──

    /// <summary>Một lần lưu vừa bỏ, vừa sửa, vừa thêm mốc ở cả hai phần: đúng dữ liệu, đúng dòng nhật ký, mốc bảng tăng, một EV-22.</summary>
    [Fact]
    public async Task Sua_ThemSuaBoMoc_MotLan()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100), Rig.Early(2, 200), Rig.Late(3, 300)]));
        var opened = _rig.Stamp(id)!.Value;
        var command = _rig.TableOf(id);
        command.Items!.RemoveAt(2);
        command.Items[1].PriceSunday = 900;
        command.Items.Add(Rig.Late(5, 500));
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(command, true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Items.Select(x => x.Hour).Should().Equal(1, 2, 5);
        _rig.Rows(Tiers).Should().Equal("0|1|101", "0|2|201", "1|5|501");
        _rig.Stamp(id)!.Value.Should().BeAfter(opened);
        _rig.Logs(before).Select(x => x.Split('|')[2]).Should().HaveCount(2 * TierLines + 1)
            .And.Contain("Mốc CheckIn sớm 2 giờ · Giá Chủ nhật: 207 → 900")
            .And.Contain("Mốc CheckOut muộn 3 giờ · Giờ: 3 → (trống)")
            .And.Contain("Mốc CheckOut muộn 5 giờ · Giờ: (trống) → 5");
        request.Events.Events.Should().ContainSingle();
    }

    /// <summary>R-04-03-16: hai mốc cùng phần đổi giờ cho nhau, dồn giờ, dời sang giờ trống — không vướng chỉ mục (bảng, loại, giờ), không đụng phần kia; dời sang giờ trống giữ nguyên Id.</summary>
    [Fact]
    public async Task Sua_DoiChoGio()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100), Rig.Early(2, 200), Rig.Early(3, 300), Rig.Late(1, 800)]));

        var swap = _rig.TableOf(id);
        (swap.Items![0].Hour, swap.Items[1].Hour) = (2, 1);
        var request = _rig.Request();
        var swapped = await request.Service.SaveTableAsync(swap, true);
        swapped.Status.Should().BeTrue(swapped.Message + request.Errors);
        _rig.Rows(Tiers).Should().Equal("0|1|201", "0|2|101", "0|3|301", "1|1|801");

        var shift = _rig.TableOf(id);
        (shift.Items![0].Hour, shift.Items[1].Hour) = (2, 4);
        (await _rig.Request().Service.SaveTableAsync(shift, true)).Status.Should().BeTrue();
        _rig.Rows(Tiers).Should().Equal("0|2|201", "0|3|301", "0|4|101", "1|1|801");

        var move = _rig.TableOf(id);
        var movedId = move.Items![1].Id;
        move.Items[1].Hour = 7;
        (await _rig.Request().Service.SaveTableAsync(move, true)).Status.Should().BeTrue();
        _rig.Rows($"SELECT Hour FROM \"TicketPriceEALCheckInItem\" WHERE Id = {movedId}").Should().Equal("7");
    }

    /// <summary>R-04-03-14: mốc đã lưu không chuyển từ phần này sang phần kia được.</summary>
    [Fact]
    public async Task Sua_DoiLoaiMocDaLuu_TuChoi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100)]));
        var command = _rig.TableOf(id);
        command.Items![0].Type = ETicketPriceEALCheckInItemType.CheckOutMuon;

        var response = await _rig.Request().Service.SaveTableAsync(command, true);

        (response.Status, response.Message, response.Field).Should().Be((false, TicketPriceEALRules.MsgTypeImmutable, "Items"));
        _rig.Rows(Tiers).Should().Equal("0|1|101");
    }

    /// <summary>Không đổi gì ⇒ không ghi, không nhật ký, không EV-22, mốc bảng đứng yên.</summary>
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

    /// <summary>R-04-03-22: bỏ mốc đòi quyền Xoá; sửa giá thì không.</summary>
    [Fact]
    public async Task Sua_BoMoc_CanQuyenXoa()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100), Rig.Late(2, 200)]));
        var remove = _rig.TableOf(id);
        remove.Items!.RemoveAt(1);

        var refused = await _rig.Request().Service.SaveTableAsync(remove, canRemoveTiers: false);
        (refused.Status, refused.Message, refused.Field).Should().Be((false, TicketPriceEALRules.MsgTierDeleteForbidden, "Items"));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(2);

        var change = _rig.TableOf(id);
        change.Items![0].PriceMonday = 7;
        (await _rig.Request().Service.SaveTableAsync(change, canRemoveTiers: false)).Status.Should().BeTrue();
    }

    // ── KHOÁ LẠC QUAN / ĐỒNG THỜI ──

    /// <summary>A-141 / R-04-03-48: thiếu mốc khoá / mốc cũ / mốc giờ không còn thuộc bảng ⇒ từ chối, không ghi.</summary>
    [Fact]
    public async Task Sua_DuLieuCu_TuChoi_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100)]));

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
        _rig.Rows("SELECT Name FROM \"TicketPriceEALCheckIn\"").Should().Equal("A");
    }

    /// <summary>R-04-03-21: Id mốc CÓ THẬT nhưng của bảng khác (cùng hay khác khách sạn) ⇒ từ chối, không bảng nào đổi.</summary>
    [Fact]
    public async Task Sua_MocCuaBangKhac_TuChoi_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100)]));
        var sameHotel = await _rig.SaveAsync(Rig.NewTable("B", Rig.Suite, tiers: [Rig.Early(1, 200)]));
        var otherHotel = await _rig.SaveAsync(Rig.NewTable("H2", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, false, Rig.Early(1, 300)), Rig.Dept2);
        var all = "SELECT TicketPriceEALCheckInId, Hour, CAST(PriceMonday AS INTEGER) FROM \"TicketPriceEALCheckInItem\" ORDER BY TicketPriceEALCheckInId";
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
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100)]));
        var command = _rig.TableOf(id);
        command.Name = "Cua toi";
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.SaveTableAsync(command, true);

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Rows("SELECT Name FROM \"TicketPriceEALCheckIn\"").Should().Equal("A");
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>R-04-03-12: hai người cùng bật cho một cặp ⇒ chỉ mục lọc từ chối, rollback toàn bộ, đúng câu — cả khi sửa lẫn khi tạo mới.</summary>
    [Fact]
    public async Task ApDungDongThoi_ViPhamChiMucLoc_HuyToanBo()
    {
        var mine = await _rig.SaveAsync(Rig.NewTable("Cua toi", tiers: [Rig.Early(1)]));
        var theirs = await _rig.CreateHeaderAsync("Cua ho");
        var command = _rig.TableOf(mine);
        command.IsActive = true;
        var before = _rig.Logs().Count;
        var edit = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified && e.Entity.IsActive),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}",
        };

        var request = _rig.Request(interceptors: edit);
        var response = await request.Service.SaveTableAsync(command, true);

        edit.Fired.Should().BeTrue("tình huống đua phải được dựng");
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);

        var insert = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Added && e.Entity.IsActive),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}",
        };
        var second = _rig.Request(interceptors: insert);
        var created = await second.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Early(1)]), true);

        insert.Fired.Should().BeTrue();
        (created.Status, created.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), second.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE IsActive = 1").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(2);
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>Bảng đang bị tắt đã đổi giữa chừng ⇒ câu xung đột áp dụng, không ghi.</summary>
    [Fact]
    public async Task ApDung_BangBiTatVuaDoi_XungDotApDung()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified && e.Entity.Id == old),
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {old}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Early(1)]), true);

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);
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
        probe.Touching("RoomType", "TicketPriceEALCheckIn").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction);
        probe.Touching("PartnerGroup", "TicketPriceEALCheckIn").Should().NotBeEmpty().And.OnlyContain(x => x.InTransaction);

        var removal = new TicketPriceForHourIsolationRecorder();
        var id = response.Data!.Id;
        (await _rig.Request(interceptors: removal).Service.DeleteTableAsync(Delete(id))).Status.Should().BeTrue();
        removal.Last.Should().Be(IsolationLevel.Serializable);
    }

    /// <summary>A-142 / A-213: bế tắc 1205 ở MỌI lượt ⇒ chạy đủ ba lượt rồi báo «ghi cùng lúc» (đang bật thì câu R-04-03-12), không ghi.</summary>
    [Fact]
    public async Task Deadlock_HetLuot_BaoLoi_KhongGhi()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1)]));
        var before = _rig.Logs().Count;
        var rename = _rig.TableOf(id);
        rename.Name = "B";
        var activate = _rig.TableOf(id);
        activate.IsActive = true;

        var first = Deadlock(int.MaxValue);
        (await _rig.Request(interceptors: first).Service.SaveTableAsync(rename, true)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        first.Count.Should().Be(3);
        (await _rig.Request(interceptors: Deadlock(int.MaxValue)).Service.SaveTableAsync(Rig.NewTable("C", Rig.Suite), true)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        (await _rig.Request(interceptors: Deadlock(int.MaxValue)).Service.SaveTableAsync(activate, true)).Message.Should().Be(TicketPriceEALRules.MsgActiveConflict);
        var removal = Deadlock(int.MaxValue);
        (await _rig.Request(interceptors: removal).Service.DeleteTableAsync(Delete(id))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        removal.Count.Should().Be(3);

        _rig.Rows("SELECT Name, IsActive FROM \"TicketPriceEALCheckIn\"").Should().Equal("A|0");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(1);
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>A-213: bế tắc một lần ở bước ghi CUỐI (đã tắt bảng cũ và ghi tiêu đề) ⇒ chạy lại trọn lệnh, kết quả và nhật ký như không có gì xảy ra — sửa lẫn tạo.</summary>
    [Fact]
    public async Task Deadlock_MotLan_ChayLai_LuuDu()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var mine = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1)]));
        var command = _rig.TableOf(mine);
        command.Name = "B";
        command.IsActive = true;
        command.Items!.Add(Rig.Late(2));
        var before = _rig.Logs().Count;
        var edit = DeadlockOnNewTier();
        var request = _rig.Request(interceptors: edit);

        var response = await request.Service.SaveTableAsync(command, true);

        edit.Count.Should().Be(1);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{mine}|1");
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\" WHERE TicketPriceEALCheckInId = {mine}").Should().Be(2);
        _rig.Logs(before).Should().HaveCount(3 + TierLines).And.OnlyHaveUniqueItems();   // tắt bảng cũ, đổi tên, bật, một mốc mới
        request.Events.Events.Should().ContainSingle();

        var insert = DeadlockOnNewTier();
        var second = _rig.Request(interceptors: insert);
        var created = await second.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Early(1)]), true);

        insert.Count.Should().Be(1);
        created.Status.Should().BeTrue(created.Message + second.Errors);
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{mine}|0", $"{created.Data!.Id}|1");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(4);
        second.Events.Events.Should().ContainSingle();
    }

    /// <summary>A-213: bế tắc một lần khi xoá ⇒ chạy lại và xoá trọn, nhật ký một lượt.</summary>
    [Fact]
    public async Task Deadlock_MotLan_XoaVanXong()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1)]));
        var before = _rig.Logs().Count;
        var removal = Deadlock(1);
        var request = _rig.Request(interceptors: removal);

        var response = await request.Service.DeleteTableAsync(Delete(id));

        removal.Count.Should().Be(1);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(HeaderLines + TierLines);
    }

    /// <summary>R-04-03-12 / A-213: bị bế tắc rồi trong lúc chờ chạy lại người khác bật bảng cùng cặp ⇒ giữ câu xung đột, KHÔNG tắt bảng của họ — sửa lẫn tạo, kể cả khi lúc đầu chưa bảng nào áp dụng.</summary>
    [Fact]
    public async Task Deadlock_NguoiKhacVuaBat_ChayLai_KhongTatBangCuaHo()
    {
        var mine = await _rig.SaveAsync(Rig.NewTable("Cua toi", tiers: [Rig.Early(1)]));
        var theirs = await _rig.SaveAsync(Rig.NewTable("Cua ho", tiers: [Rig.Early(1)]));
        var command = _rig.TableOf(mine);
        command.IsActive = true;
        var before = _rig.Logs().Count;
        var activateTheirs = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}";
        var competitor = new TicketPriceEarlyLateRetryCompetitor { Competitor = activateTheirs };
        var request = _rig.Request(interceptors: [Deadlock(1), competitor]);

        var response = await request.Service.SaveTableAsync(command, true);

        competitor.Fired.Should().BeTrue("tình huống đua phải được dựng");
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);
        _rig.Rows(Headers).Should().Equal($"{mine}|0", $"{theirs}|1");

        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 0 WHERE Id = {theirs}");
        var again = new TicketPriceEarlyLateRetryCompetitor { Competitor = activateTheirs };
        var second = _rig.Request(interceptors: [Deadlock(1), again]);
        var created = await second.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Early(1)]), true);

        again.Fired.Should().BeTrue();
        (created.Status, created.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), second.Errors);
        _rig.Rows(Headers).Should().Equal($"{mine}|0", $"{theirs}|1");
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>R-04-03-12 / A-213: bảng đang áp dụng ĐỔI SANG bảng khác giữa hai lượt (số bảng đang áp dụng vẫn là một) ⇒ vẫn là xung đột.</summary>
    [Fact]
    public async Task Deadlock_BangApDungDoiSangBangKhac_ChayLai_KhongTatBangCuaHo()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var mine = await _rig.SaveAsync(Rig.NewTable("Cua toi", tiers: [Rig.Early(1)]));
        var theirs = await _rig.SaveAsync(Rig.NewTable("Cua ho", tiers: [Rig.Early(1)]));
        var command = _rig.TableOf(mine);
        command.IsActive = true;
        var competitor = new TicketPriceEarlyLateRetryCompetitor
        {
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 0 WHERE Id = {old}; UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}",
        };
        var request = _rig.Request(interceptors: [Deadlock(1), competitor]);

        var response = await request.Service.SaveTableAsync(command, true);

        competitor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);
        _rig.Rows(Headers).Should().Equal($"{old}|0", $"{mine}|0", $"{theirs}|1");
    }

    /// <summary>R-04-03-12 / A-213: bế tắc nổ ở câu ĐỌC, trước khi lượt đầu kịp thấy bảng đang áp dụng, rồi người khác bật ⇒ vẫn không tắt bảng của họ — sửa lẫn tạo. Không ai chen thì lượt chạy lại lưu bình thường.</summary>
    [Fact]
    public async Task Deadlock_ODocDauTien_NguoiKhacBat_KhongTatBangCuaHo()
    {
        var mine = await _rig.SaveAsync(Rig.NewTable("Cua toi", tiers: [Rig.Early(1)]));
        var theirs = await _rig.SaveAsync(Rig.NewTable("Cua ho", tiers: [Rig.Early(1)]));
        var command = _rig.TableOf(mine);
        command.IsActive = true;
        var activateTheirs = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}";

        var read = new TicketPriceEarlyLateReadDeadlock();
        var competitor = new TicketPriceEarlyLateRetryCompetitor { Competitor = activateTheirs };
        var request = _rig.Request(interceptors: [read, competitor]);
        var response = await request.Service.SaveTableAsync(command, true);

        (read.Fired, competitor.Fired).Should().Be((true, true));
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);
        _rig.Rows(Headers).Should().Equal($"{mine}|0", $"{theirs}|1");

        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 0 WHERE Id = {theirs}");
        var readOnInsert = new TicketPriceEarlyLateReadDeadlock();
        var again = new TicketPriceEarlyLateRetryCompetitor { Competitor = activateTheirs };
        var second = _rig.Request(interceptors: [readOnInsert, again]);
        var created = await second.Service.SaveTableAsync(Rig.NewTable("Moi", isActive: true, tiers: [Rig.Early(1)]), true);

        (readOnInsert.Fired, again.Fired).Should().Be((true, true));
        (created.Status, created.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), second.Errors);
        _rig.Rows(Headers).Should().Equal($"{mine}|0", $"{theirs}|1");

        var alone = new TicketPriceEarlyLateReadDeadlock();
        var third = _rig.Request(interceptors: alone);
        var retry = _rig.TableOf(mine);
        retry.IsActive = true;
        var saved = await third.Service.SaveTableAsync(retry, true);

        alone.Fired.Should().BeTrue();
        saved.Status.Should().BeTrue(saved.Message + third.Errors);
        _rig.Rows(Headers).Should().Equal($"{mine}|1", $"{theirs}|0");
    }

    /// <summary>R-04-03-48 / A-213: lượt chạy lại đọc lại mốc khoá — người khác vừa sửa chính bảng đó thì báo dữ liệu đã đổi, không ghi đè.</summary>
    [Fact]
    public async Task Deadlock_NguoiKhacVuaSua_ChayLai_KhongGhiDe()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1)]));
        var command = _rig.TableOf(id);
        command.Name = "B";
        var competitor = new TicketPriceEarlyLateRetryCompetitor
        {
            Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET Name = 'Cua ho', UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}",
        };
        var request = _rig.Request(interceptors: [Deadlock(1), competitor]);

        var response = await request.Service.SaveTableAsync(command, true);

        competitor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, CatalogEditStamp.StateChangedMessage), request.Errors);
        _rig.Rows("SELECT Name FROM \"TicketPriceEALCheckIn\"").Should().Equal("Cua ho");
    }

    /// <summary>Bế tắc giả ở <paramref name="times"/> lần lưu đầu chạm bảng hoặc mốc phụ phí.</summary>
    private static TicketPriceDeadlockInterceptor Deadlock(int times) => new()
    {
        Times = times,
        When = t => t.Entries().Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && e.Entity is TicketPriceEALCheckIn or TicketPriceEALCheckInItem),
    };

    /// <summary>Bế tắc giả một lần đúng lúc chèn mốc mới — sau khi đã ghi tiêu đề.</summary>
    private static TicketPriceDeadlockInterceptor DeadlockOnNewTier() => new()
    {
        When = t => t.Entries<TicketPriceEALCheckInItem>().Any(e => e.State == EntityState.Added),
    };

    /// <summary>R-04-03-40: bên nhận EV-22 từ chối ⇒ rollback cả lệnh, không nhật ký.</summary>
    [Fact]
    public async Task PhatSuKienLoi_RollbackCaLenh()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1, 100), Rig.Late(2, 200)]));
        var command = _rig.TableOf(id);
        command.Name = "B";
        command.Items!.RemoveAt(0);
        command.Items.Add(Rig.Late(3, 300));
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Service.SaveTableAsync(command, true)).Status.Should().BeFalse();

        _rig.Rows("SELECT Name, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\"").Should().Equal("A|");
        _rig.Rows(Tiers).Should().Equal("0|1|101", "1|2|201");
        _rig.Logs(before).Should().BeEmpty();
    }

    // ── XOÁ ──

    /// <summary>R-04-03-22: xoá bảng xoá luôn mọi mốc của hai phần, nhật ký đủ, một EV-22, tên dùng lại được; xoá lần hai ⇒ không tồn tại.</summary>
    [Fact]
    public async Task Xoa_CaBangVaMoc()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", isActive: true, tiers: [Rig.Early(1), Rig.Late(2)]));
        var command = Delete(id);
        var opened = _rig.TableOf(id);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.DeleteTableAsync(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data!.Items.Should().HaveCount(2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(2 * TierLines + HeaderLines).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        request.Events.Events.Should().ContainSingle();
        var again = await _rig.Request().Service.DeleteTableAsync(command);
        (again.Status, again.Message, again.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), "người khác đã xoá trước ⇒ màn nạp lại");
        var save = await _rig.Request().Service.SaveTableAsync(opened, true);
        (save.Status, save.Message, save.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        await _rig.CreateHeaderAsync("A");
    }

    /// <summary>R-04-03-20: mốc nạp ngoài còn trống cờ NET không bị ghi lại khi chỉ sửa chỗ khác của bảng.</summary>
    [Fact]
    public async Task Sua_MocKhongDung_GiuCoNetTrong()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1), Rig.Late(2)]));
        _rig.Execute("UPDATE \"TicketPriceEALCheckInItem\" SET IsNET = NULL");
        var command = _rig.TableOf(id);
        command.Items!.Single(x => x.Type == ETicketPriceEALCheckInItemType.CheckOutMuon).PriceMonday = 123000;
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.SaveTableAsync(command, true);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows("SELECT Type, IFNULL(IsNET, 'null') FROM \"TicketPriceEALCheckInItem\" ORDER BY Type").Should().Equal("0|null", "1|1");
        _rig.Logs(before).Should().NotBeEmpty().And.OnlyContain(x => x.Contains("CheckOut muộn"));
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
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(1);
    }

    /// <summary>R-04-03-23: còn bản ghi tham chiếu mốc ⇒ không bỏ được mốc, không xoá được bảng; câu báo gộp theo tên bảng.</summary>
    [Fact]
    public async Task ConThamChieu_ChanBoMocVaXoaBang()
    {
        var id = await _rig.SaveAsync(Rig.NewTable("A", tiers: [Rig.Early(1), Rig.Late(2)]));
        var counter = new Mock<ITicketPriceEALReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        counter.Setup(x => x.CountItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceEALReferenceCount("BangKhac", 2)]);
        var remove = _rig.TableOf(id);
        remove.Items!.RemoveAt(1);

        (await _rig.Request(counter: counter.Object).Service.SaveTableAsync(remove, true)).Message.Should().Be("Không thể xoá vì còn 2 bản ghi tham chiếu (BangKhac: 2)");
        (await _rig.Request(counter: counter.Object).Service.DeleteTableAsync(Delete(id))).Message.Should().Be("Không thể xoá vì còn 4 bản ghi tham chiếu (BangKhac: 4)");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(2);
    }

    // ── PHẠM VI KHÁCH SẠN / ĐỌC MÀN ──

    /// <summary>R-04-03-1/2: khách sạn khác không sửa / xoá được bảng (403).</summary>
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
        _rig.Rows("SELECT Name, HotelId FROM \"TicketPriceEALCheckIn\"").Should().Equal("A|1");
    }

    /// <summary>R-04-03-25: nhóm đang dùng + nhóm ngừng còn bảng; tự chọn nhóm đang có phụ phí; chỉ bảng và loại phòng của khách sạn đang mở; mốc đến sớm trước; cách chọn mốc, phút ân hạn, giờ chuẩn.</summary>
    [Fact]
    public async Task DocMan()
    {
        var walkin = await _rig.SaveAsync(Rig.NewTable("A", isActive: true, tiers: [Rig.Late(1), Rig.Early(3), Rig.Early(1)]));
        var draft = await _rig.CreateHeaderAsync("Nhap", Rig.Suite, Rig.Ota);
        await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.StoppedGroup, 1);
        await _rig.CreateHeaderAsync("B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {Rig.Suite}");

        var board = (await _rig.Request().Service.GetBoardAsync(new())).Data!;

        board.PartnerGroupId.Should().Be(Rig.Walkin);
        board.PartnerGroups.Select(x => (x.Id, x.Status, x.HasActivePrice)).Should().Equal((Rig.Ota, true, false), (Rig.Walkin, true, true), (Rig.StoppedGroup, false, true));
        board.Tables.Should().ContainSingle().Which.Id.Should().Be(walkin);
        board.Tables[0].Items.Select(x => ((int)x.Type, x.Hour)).Should().Equal((0, 1), (0, 3), (1, 1));
        board.RoomTypes.Select(x => x.Id).Should().Equal(Rig.Deluxe);
        (board.HourTierMode, board.GraceMinutes, board.CheckInTime, board.CheckOutTime).Should().Be((EHourTierMode.SmallestNotBelow, Rig.MinutesBlock, "14:00", "12:00"));

        _rig.SetHourTierMode(EHourTierMode.LargestNotAbove);
        var ota = (await _rig.Request().Service.GetBoardAsync(new() { PartnerGroupId = Rig.Ota })).Data!;
        ota.Tables.Should().ContainSingle().Which.Id.Should().Be(draft);
        ota.RoomTypes.Select(x => (x.Id, x.Status)).Should().Equal((Rig.Deluxe, true), (Rig.Suite, false));
        ota.HourTierMode.Should().Be(EHourTierMode.LargestNotAbove);

        var foreign = _rig.Request();
        var fallback = (await foreign.Service.GetBoardAsync(new() { PartnerGroupId = Rig.OtherHotelGroup })).Data!;
        fallback.PartnerGroupId.Should().Be(Rig.Walkin);
        foreign.Hotel.Violation.Should().BeNull();
    }

    /// <summary>Lệnh xoá với mốc khoá đang lưu.</summary>
    private DeleteTicketPriceEALTableCommand Delete(int id) => new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id) };

    /// <summary>Các câu lỗi của bộ kiểm thuộc tính.</summary>
    private static List<string> Messages(object command)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new(command), results, validateAllProperties: true);
        return results.Select(x => x.ErrorMessage!).ToList();
    }
}
