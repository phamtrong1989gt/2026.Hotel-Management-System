using System.Data.Common;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using HeaderEntity = App.Modules.PMS.Domain.TicketPriceForHour;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Tiêu đề giá giờ: thêm, sửa, bật / tắt, ràng buộc tên và tham chiếu (R-04-02-1…13, 28, 41, 42).</summary>
public sealed class TicketPriceForHourHeaderTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-9/41/42/44: thêm luôn tắt, không tắt tiêu đề đang bật; một dòng nhật ký mỗi trường; một EV-22 bộ giá Hour.</summary>
    [Fact]
    public async Task Them_LuonTat_KhongTatTieuDeDangBat_NhatKy_SuKien()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Service.Create(new() { Name = "  Moi  ", RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.Walkin });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data!.Id;
        _rig.Rows($"SELECT HotelId, Name, IsActive, CreatedUser, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\" WHERE Id = {id}").Should().Equal($"1|Moi|0|{Rig.ActorId}|");
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE Id = {old} AND IsActive = 1").Should().Be(1, "thêm không làm cặp mất giá giờ");
        _rig.Logs(before).Select(x => x.Split('|')[2]).Should().Equal(
            "Loại phòng: (trống) → 'Deluxe'", "Nhóm đối tác: (trống) → 'Khach le'", "Tên: (trống) → 'Moi'", "Hoạt động: (trống) → Ngừng");
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.HotelId, raised.PriceSet, raised.PartnerGroupId, raised.FromDate, raised.ToDate).Should().Be((1, "Hour", (int?)Rig.Walkin, null, null));
        raised.RoomTypeIds.Should().Equal(Rig.Deluxe);
        (response.Data.IsActive, response.Data.ItemCount, response.Data.MissingToHour).Should().Be((false, (int?)0, null));
    }

    /// <summary>R-04-02-5/6/7: bắt buộc, ≤ 200 sau khi cắt, duy nhất trong khách sạn kể cả tiêu đề đã tắt, sửa loại trừ chính nó, khách sạn khác dùng lại được.</summary>
    [Fact]
    public async Task Ten_BatBuoc_ToiDa200_DuyNhatTrongKhachSan()
    {
        Messages(new CreateTicketPriceForHourCommand { Name = "   ", RoomTypeId = 1, PartnerGroupId = 1 }).Should().Equal("Bạn chưa nhập tên");
        Messages(new CreateTicketPriceForHourCommand { Name = new string('a', 201), RoomTypeId = 1, PartnerGroupId = 1 }).Should().Equal("Tên tối đa 200 ký tự");
        Messages(new CreateTicketPriceForHourCommand { Name = " " + new string('a', 200) + " ", RoomTypeId = 1, PartnerGroupId = 1 }).Should().BeEmpty("cắt khoảng trắng trước khi đếm");
        Messages(new CreateTicketPriceForHourCommand { Name = "a" }).Should().BeEquivalentTo(["Bạn chưa chọn loại phòng", "Bạn chưa chọn nhóm đối tác"]);
        Messages(new EditTicketPriceForHourCommand { Id = 1, Name = "x" }).Should().Equal("Trạng thái hoạt động không được để trống", CatalogEditStamp.ExpectedRequiredMessage);   // A-141: lệnh Sửa bắt buộc mốc

        var first = await _rig.CreateHeaderAsync("Gia gio A");
        var duplicate = await _rig.Request().Service.Create(new() { Name = "Gia gio A", RoomTypeId = Rig.Suite, PartnerGroupId = Rig.Ota });
        (duplicate.Status, duplicate.Message).Should().Be((false, "Tên đã tồn tại"));

        var other = await _rig.CreateHeaderAsync("Gia gio B", Rig.Suite);
        (await _rig.Request().Service.Edit(new() { Id = other, ExpectedUpdatedDate = _rig.Stamp(other), Name = "Gia gio A", IsActive = false })).Message.Should().Be("Tên đã tồn tại");
        (await _rig.Request().Service.Edit(new() { Id = first, ExpectedUpdatedDate = _rig.Stamp(first), Name = "Gia gio A", IsActive = false })).Status.Should().BeTrue("loại trừ chính nó");

        await _rig.CreateHeaderAsync("Gia gio A", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(3);
    }

    /// <summary>R-04-02-2: loại phòng / nhóm của khách sạn khác (403) hoặc không tồn tại ⇒ không ghi.</summary>
    [Fact]
    public async Task Them_ThamChieuKhachSanKhacHoacKhongTonTai_KhongGhi()
    {
        var cross = _rig.Request();
        (await cross.Service.Create(new() { Name = "X", RoomTypeId = Rig.OtherHotelRoomType, PartnerGroupId = Rig.Walkin })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().NotBeNull();

        var crossGroup = _rig.Request();
        (await crossGroup.Service.Create(new() { Name = "X", RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.OtherHotelGroup })).Status.Should().BeFalse();
        crossGroup.Hotel.Violation.Should().NotBeNull();

        (await _rig.Request().Service.Create(new() { Name = "X", RoomTypeId = 999, PartnerGroupId = Rig.Walkin })).Message.Should().Be("Loại phòng không hợp lệ");
        (await _rig.Request().Service.Create(new() { Name = "X", RoomTypeId = Rig.Deluxe, PartnerGroupId = 999 })).Message.Should().Be("Nhóm đối tác không hợp lệ");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(0);
    }

    /// <summary>R-04-02-8: loại phòng và nhóm không đổi được sau lần lưu đầu.</summary>
    [Fact]
    public async Task Sua_KhongDoiDuocLoaiPhongVaNhom()
    {
        var id = await _rig.CreateHeaderAsync("A");

        (await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, RoomTypeId = Rig.Suite })).Message.Should().Be(TicketPriceForHourRules.MsgRoomTypeImmutable);
        (await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, PartnerGroupId = Rig.Ota })).Message.Should().Be(TicketPriceForHourRules.MsgPartnerGroupImmutable);
        _rig.Rows("SELECT RoomTypeId, PartnerGroupId, Name FROM \"TicketPriceForHour\"").Should().Equal($"{Rig.Deluxe}|{Rig.Walkin}|A");

        var ok = await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.Walkin });
        ok.Status.Should().BeTrue();
        _rig.Rows("SELECT RoomTypeId, PartnerGroupId, Name, UpdatedUser FROM \"TicketPriceForHour\"").Should().Equal($"{Rig.Deluxe}|{Rig.Walkin}|B|{Rig.ActorId}");
    }

    /// <summary>R-04-02-10/11/13: chỉ bật khi có mốc; bật tắt tiêu đề đang bật cùng bộ ba trong một lệnh, không đụng cặp khác; không đổi ⇒ không ghi; tắt không điều kiện.</summary>
    [Fact]
    public async Task Bat_ChiKhiCoMoc_TatTieuDeDangBatCungBoBa_TrongMotLenh()
    {
        var old = await _rig.CreateActiveAsync("Cu", Rig.Deluxe, Rig.Walkin, 1);
        var next = await _rig.CreateHeaderAsync("Moi");
        var otherRoom = await _rig.CreateActiveAsync("Phong khac", Rig.Suite, Rig.Walkin, 1);
        var otherGroup = await _rig.CreateActiveAsync("Nhom khac", Rig.Deluxe, Rig.Ota, 1);

        var blocked = await _rig.Request().Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true });
        (blocked.Status, blocked.Message).Should().Be((false, TicketPriceForHourRules.MsgNoItems));
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE Id = {old} AND IsActive = 1").Should().Be(1);

        await _rig.CreateItemAsync(next, 2);
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        var response = await request.Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\" ORDER BY Id").Should().Equal(
            $"{old}|0|{Rig.ActorId}", $"{next}|1|{Rig.ActorId}", $"{otherRoom}|1|{Rig.ActorId}", $"{otherGroup}|1|{Rig.ActorId}");
        _rig.Logs(before).Select(x => x.Split('|', 2)[1]).Should().Equal($"{old}|Hoạt động: Hoạt động → Ngừng", $"{next}|Hoạt động: Ngừng → Hoạt động");
        request.Events.Events.Should().ContainSingle();

        var same = _rig.Request();
        (await same.Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true })).Status.Should().BeTrue();
        same.Events.Events.Should().BeEmpty("không đổi giá trị ⇒ không EV-22");
        _rig.Logs(before).Should().HaveCount(2, "và không dòng nhật ký nào thêm");

        (await _rig.Request().Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = false })).Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE IsActive = 1").Should().Be(2);
    }

    /// <summary>R-04-02-12: người khác bật trước ⇒ chỉ mục lọc từ chối, rollback toàn bộ (không bật, không tắt, không nhật ký, không EV-22), đúng câu.</summary>
    [Fact]
    public async Task BatDongThoi_ViPhamChiMucLoc_HuyToanBo_BaoDungCau()
    {
        var mine = await _rig.CreateHeaderAsync("Cua toi");
        var theirs = await _rig.CreateHeaderAsync("Cua ho");
        await _rig.CreateItemAsync(mine, 1);
        var before = _rig.Logs().Count;
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<HeaderEntity>().Any(e => e.State == EntityState.Modified && e.Entity.IsActive),
            Competitor = $"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {theirs}",
        };

        var request = _rig.Request(interceptors: interceptor);
        var response = await request.Service.Edit(new() { Id = mine, ExpectedUpdatedDate = _rig.Stamp(mine), Name = "Cua toi", IsActive = true });

        interceptor.Fired.Should().BeTrue("tình huống đua phải được dựng");
        (response.Status, response.Message).Should().Be((false, "Tiêu đề đang bật của cặp loại phòng và nhóm đối tác này vừa đổi, hãy tải lại danh sách và thử lại"), request.Errors);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE Id = {mine} AND IsActive = 1").Should().Be(0);
        _rig.Logs(before).Should().BeEmpty("không nhật ký đổi trường");
        request.Events.Events.Should().BeEmpty("không EV-22");
    }

    /// <summary>Chỉ mục duy nhất lọc có thật trong mô hình; hàm chung nhận ra deadlock 1205, bỏ qua lỗi khác (R-04-02-11/12).</summary>
    [Fact]
    public async Task ChiMucLoc_VaNhanDienXungDot()
    {
        var a = await _rig.CreateHeaderAsync("A");
        var b = await _rig.CreateHeaderAsync("B");
        _rig.Execute($"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {a}");
        var act = () => _rig.Execute($"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {b}");
        act.Should().Throw<DbException>().WithMessage("*UNIQUE*");

        RatePriceRules.IsWriteConflict(new InvalidOperationException("transient", new DbUpdateException("x", new FakeSqlError(1205)))).Should().BeTrue();
        RatePriceRules.IsWriteConflict(new DbUpdateException("x", new FakeSqlError(547))).Should().BeFalse();
        RatePriceRules.IsWriteConflict(new InvalidOperationException("khac")).Should().BeFalse();
    }

    /// <summary>R-04-02-41: ghi lỗi (bên nhận từ chối) ⇒ rollback cả lệnh, không nhật ký.</summary>
    [Fact]
    public async Task PhatSuKienLoi_RollbackCaLenh()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false })).Status.Should().BeFalse();

        _rig.Rows("SELECT Name, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\"").Should().Equal("A|");
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>R-04-02-28: cảnh báo thiếu mốc tính lại mỗi lần đọc — chỉ tiêu đề đang bật; (b) chỉ ở cách chọn 1 khi mốc nhỏ nhất lớn hơn 1.</summary>
    [Fact]
    public async Task CanhBaoThieuMoc_TheoTrangThaiVaCachChonMoc()
    {
        var id = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 3, 5);

        var smallest = (await _rig.Request().Service.GetById(id)).Data!;
        (smallest.HourTierMode, smallest.ItemCount, smallest.MissingToHour).Should().Be((EHourTierMode.SmallestNotBelow, (int?)2, null));

        _rig.SeedSetting(EHourTierMode.LargestNotAbove);
        var largest = (await _rig.Request().Service.GetById(id)).Data!;
        (largest.HourTierMode, largest.MissingToHour).Should().Be((EHourTierMode.LargestNotAbove, (int?)2));
        (largest.RoomTypeName, largest.PartnerGroupName).Should().Be(("Deluxe", "Khach le"));

        _rig.Execute("DELETE FROM \"TicketPriceForHourItem\"");
        var empty = (await _rig.Request().Service.GetById(id)).Data!;
        (empty.IsActive, empty.ItemCount, empty.MissingToHour).Should().Be((true, (int?)0, null));

        await _rig.CreateItemAsync(id, 1);
        (await _rig.Request().Service.GetById(id)).Data!.MissingToHour.Should().BeNull("mốc nhỏ nhất 1 không có khoảng trống");
        await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "A", IsActive = false });
        _rig.Execute("UPDATE \"TicketPriceForHourItem\" SET Hour = 4");
        (await _rig.Request().Service.GetById(id)).Data!.MissingToHour.Should().BeNull("tiêu đề tắt không cảnh báo");
    }

    /// <summary>R-04-02-1: khách sạn khác không đọc / sửa / xoá được tiêu đề (403) và không thấy trong danh sách.</summary>
    [Fact]
    public async Task KhachSanKhac_KhongDocSuaXoaTieuDe()
    {
        var a = await _rig.CreateHeaderAsync("A");

        var read = _rig.Request(Rig.Dept2);
        (await read.Service.GetById(a)).Data.Should().BeNull();
        read.Hotel.Violation.Should().NotBeNull();
        var edit = _rig.Request(Rig.Dept2);
        (await edit.Service.Edit(new() { Id = a, ExpectedUpdatedDate = _rig.Stamp(a), Name = "Doi", IsActive = false })).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().NotBeNull();
        var remove = _rig.Request(Rig.Dept2);
        (await remove.Service.Delete(a)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().NotBeNull();
        _rig.Rows("SELECT Name, HotelId FROM \"TicketPriceForHour\"").Should().Equal("A|1");

        (await _rig.Request(Rig.Dept2).Service.SearchPagedAsync(new())).Data.Should().BeEmpty();
        (await _rig.Request(Rig.Dept2).Service.Count(new())).Data!.Single(x => x.Status is null).Count.Should().Be(0);
    }

    /// <summary>Các câu lỗi của bộ kiểm thuộc tính.</summary>
    private static List<string> Messages(object command)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new(command), results, validateAllProperties: true);
        return results.Select(x => x.ErrorMessage!).ToList();
    }

    /// <summary>Lỗi CSDL giả mang mã số như SQL Server.</summary>
    private sealed class FakeSqlError(int number) : DbException
    {
        /// <summary>Mã lỗi.</summary>
        public int Number { get; } = number;
    }
}
