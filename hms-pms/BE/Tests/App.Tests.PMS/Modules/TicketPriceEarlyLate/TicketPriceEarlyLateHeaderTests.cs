using System.Data.Common;
using System.Text.Json;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Luật của TIÊU ĐỀ phụ phí (R-04-03-5…13, 40, 41): thêm luôn tắt, tên duy nhất, khoá loại phòng / nhóm, bật chỉ khi có mốc và tắt tiêu đề đang bật khác trong một giao dịch, xung đột đồng thời, nhật ký + EV-22.</summary>
public sealed class TicketPriceEarlyLateHeaderTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-03-9: JSON của lệnh Thêm mang <c>isActive: true</c> vẫn ghi tắt; tiêu đề đang bật của cùng cặp KHÔNG bị tắt; nhật ký bốn dòng «(trống) → …», một EV-22.</summary>
    [Fact]
    public async Task Them_LuonTat_KhongTatTieuDeDangBat_NhatKyTungTruong_VaMotSuKien()
    {
        var old = await _rig.CreateHeaderAsync("Cu");
        await _rig.CreateItemAsync(old, 1);
        await _rig.ActivateAsync(old, "Cu");
        var before = _rig.Logs().Count;

        var json = $"{{\"roomTypeId\":{Rig.Deluxe},\"partnerGroupId\":{Rig.Walkin},\"name\":\"  Moi  \",\"isActive\":true,\"hotelId\":2}}";
        var command = JsonSerializer.Deserialize<CreateTicketPriceEALCheckInCommand>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var request = _rig.Request();
        var response = await request.Service.Create(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data!.Id;
        _rig.Rows($"SELECT HotelId, Name, IsActive, CreatedUser, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\" WHERE Id = {id}").Should().Equal($"1|Moi|0|{Rig.ActorId}|");
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {old} AND IsActive = 1").Should().Be(1, "thêm không làm cặp mất phụ phí");
        _rig.Logs(before).Select(x => x.Split('|')[2]).Should().Equal(
            "Loại phòng: (trống) → 'Deluxe'", "Nhóm đối tác: (trống) → 'Khach le'", "Tên: (trống) → 'Moi'", "Hoạt động: (trống) → Ngừng");
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.HotelId, raised.PriceSet, raised.PartnerGroupId, raised.FromDate, raised.ToDate).Should().Be((1, "EAL", (int?)Rig.Walkin, null, null));
        raised.RoomTypeIds.Should().Equal(Rig.Deluxe);
        response.Data.IsActive.Should().BeFalse();
    }

    /// <summary>R-04-03-5/6: tên trống / toàn khoảng trắng và quá 200 ký tự bị ràng buộc từ chối đúng câu; trùng tên trong khách sạn (kể cả tiêu đề tắt) bị chặn dưới ô Name; khách sạn khác dùng được cùng tên.</summary>
    [Fact]
    public async Task Ten_BatBuoc_ToiDa200_DuyNhatTrongKhachSan()
    {
        Messages(new CreateTicketPriceEALCheckInCommand { Name = "   ", RoomTypeId = 1, PartnerGroupId = 1 }).Should().Equal("Bạn chưa nhập tên");
        Messages(new CreateTicketPriceEALCheckInCommand { Name = new string('a', 201), RoomTypeId = 1, PartnerGroupId = 1 }).Should().Equal("Tên tối đa 200 ký tự");
        Messages(new CreateTicketPriceEALCheckInCommand { Name = " " + new string('a', 200) + " ", RoomTypeId = 1, PartnerGroupId = 1 }).Should().BeEmpty("cắt khoảng trắng trước khi đếm");
        Messages(new EditTicketPriceEALCheckInCommand { Id = 1, Name = "x" }).Should().Equal("Trạng thái hoạt động không được để trống", CatalogEditStamp.ExpectedRequiredMessage);   // A-141: lệnh Sửa bắt buộc mốc

        var first = await _rig.CreateHeaderAsync("Phu phi A");
        var duplicate = await _rig.Request().Service.Create(new() { Name = "Phu phi A", RoomTypeId = Rig.Suite, PartnerGroupId = Rig.Ota });
        (duplicate.Status, duplicate.Message).Should().Be((false, "Tên đã tồn tại"));

        var other = await _rig.CreateHeaderAsync("Phu phi B", Rig.Suite);
        var renamed = await _rig.Request().Service.Edit(new() { Id = other, ExpectedUpdatedDate = _rig.Stamp(other), Name = "Phu phi A", IsActive = false });
        renamed.Message.Should().Be("Tên đã tồn tại");
        (await _rig.Request().Service.Edit(new() { Id = first, ExpectedUpdatedDate = _rig.Stamp(first), Name = "Phu phi A", IsActive = false })).Status.Should().BeTrue("loại trừ chính nó");

        await _rig.CreateHeaderAsync("Phu phi A", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(3);
    }

    /// <summary>R-04-03-2: loại phòng / nhóm của khách sạn khác ⇒ vi phạm 403; không tồn tại ⇒ lỗi dưới đúng ô; không ghi gì.</summary>
    [Fact]
    public async Task Them_ThamChieuKhachSanKhacHoacKhongTonTai_KhongGhi()
    {
        var cross = _rig.Request();
        var response = await cross.Service.Create(new() { Name = "X", RoomTypeId = Rig.OtherHotelRoomType, PartnerGroupId = Rig.Walkin });
        response.Status.Should().BeFalse();
        cross.Hotel.Violation.Should().NotBeNull();

        var crossGroup = _rig.Request();
        (await crossGroup.Service.Create(new() { Name = "X", RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.OtherHotelGroup })).Status.Should().BeFalse();
        crossGroup.Hotel.Violation.Should().NotBeNull();

        (await _rig.Request().Service.Create(new() { Name = "X", RoomTypeId = 999, PartnerGroupId = Rig.Walkin })).Message.Should().Be("Loại phòng không hợp lệ");
        (await _rig.Request().Service.Create(new() { Name = "X", RoomTypeId = Rig.Deluxe, PartnerGroupId = 999 })).Message.Should().Be("Nhóm đối tác không hợp lệ");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
    }

    /// <summary>R-04-03-8: gửi loại phòng / nhóm khác giá trị đã lưu bị từ chối và không đổi gì; gửi đúng giá trị cũ thì được.</summary>
    [Fact]
    public async Task Sua_KhongDoiDuocLoaiPhongVaNhom()
    {
        var id = await _rig.CreateHeaderAsync("A");

        (await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, RoomTypeId = Rig.Suite })).Message.Should().Be(TicketPriceEALRules.MsgRoomTypeImmutable);
        (await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, PartnerGroupId = Rig.Ota })).Message.Should().Be(TicketPriceEALRules.MsgPartnerGroupImmutable);
        _rig.Rows("SELECT RoomTypeId, PartnerGroupId, Name FROM \"TicketPriceEALCheckIn\"").Should().Equal($"{Rig.Deluxe}|{Rig.Walkin}|A");

        var ok = await _rig.Request().Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false, RoomTypeId = Rig.Deluxe, PartnerGroupId = Rig.Walkin });
        ok.Status.Should().BeTrue();
        _rig.Rows("SELECT RoomTypeId, PartnerGroupId, Name, UpdatedUser FROM \"TicketPriceEALCheckIn\"").Should().Equal($"{Rig.Deluxe}|{Rig.Walkin}|B|{Rig.ActorId}");
    }

    /// <summary>R-04-03-10/11/41: bật khi chưa có mốc bị chặn; bật khi có mốc tắt đúng tiêu đề đang bật của CÙNG bộ ba (cặp khác giữ nguyên), ghi nhật ký cả hai, một EV-22; tắt không điều kiện; sửa không đổi gì thì không ghi.</summary>
    [Fact]
    public async Task Bat_ChiKhiCoMoc_TatTieuDeDangBatCungBoBa_TrongMotLenh()
    {
        var old = await _rig.CreateHeaderAsync("Cu");
        var next = await _rig.CreateHeaderAsync("Moi");
        var otherPair = await _rig.CreateHeaderAsync("Cap khac", Rig.Suite);
        await _rig.CreateItemAsync(old, 1);
        await _rig.CreateItemAsync(otherPair, 1);
        await _rig.ActivateAsync(old, "Cu");
        await _rig.ActivateAsync(otherPair, "Cap khac");

        var blocked = await _rig.Request().Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true });
        (blocked.Status, blocked.Message).Should().Be((false, TicketPriceEALRules.MsgNoItems));
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {old} AND IsActive = 1").Should().Be(1);

        await _rig.CreateItemAsync(next, 2, ETicketPriceEALCheckInItemType.CheckOutMuon);   // mốc ở loại NÀO cũng được
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        var response = await request.Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\" ORDER BY Id").Should().Equal($"{old}|0|{Rig.ActorId}", $"{next}|1|{Rig.ActorId}", $"{otherPair}|1|{Rig.ActorId}");
        _rig.Logs(before).Select(x => x.Split('|', 2)[1]).Should().Equal($"{old}|Hoạt động: Hoạt động → Ngừng", $"{next}|Hoạt động: Ngừng → Hoạt động");
        request.Events.Events.Should().ContainSingle();

        var same = _rig.Request();
        (await same.Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = true })).Status.Should().BeTrue();
        same.Events.Events.Should().BeEmpty("không đổi giá trị ⇒ không EV-22");
        _rig.Logs(before).Should().HaveCount(2, "và không dòng nhật ký nào thêm");

        (await _rig.Request().Service.Edit(new() { Id = next, ExpectedUpdatedDate = _rig.Stamp(next), Name = "Moi", IsActive = false })).Status.Should().BeTrue();
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE IsActive = 1").Should().Be(1);
    }

    /// <summary>R-04-03-12: người khác bật tiêu đề cùng bộ ba giữa lúc đọc và lúc ghi ⇒ chỉ mục duy nhất lọc chặn, huỷ TOÀN BỘ (không bật, không nhật ký, không giữ EV-22) với đúng câu.</summary>
    [Fact]
    public async Task BatDongThoi_ViPhamChiMucLoc_HuyToanBo_BaoDungCau()
    {
        var mine = await _rig.CreateHeaderAsync("Cua toi");
        var theirs = await _rig.CreateHeaderAsync("Cua ho");
        await _rig.CreateItemAsync(mine, 1);
        var before = _rig.Logs().Count;
        var interceptor = new TicketPriceEarlyLateActivationInterceptor { Competitor = $"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {theirs}" };

        var request = _rig.Request(interceptors: interceptor);
        var response = await request.Service.Edit(new() { Id = mine, ExpectedUpdatedDate = _rig.Stamp(mine), Name = "Cua toi", IsActive = true });

        interceptor.Fired.Should().BeTrue("tình huống đua phải được dựng");
        (response.Status, response.Message).Should().Be((false, TicketPriceEALRules.MsgActiveConflict), request.Errors);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {mine} AND IsActive = 1").Should().Be(0);
        _rig.Logs(before).Should().BeEmpty("không nhật ký đổi trường");
        request.Events.Events.Should().BeEmpty("không EV-22");
    }

    /// <summary>Chỉ mục duy nhất lọc chỉ chặn tiêu đề ĐANG BẬT; bộ nhận xung đột nhận deadlock 1205 (không chạy được trên SQLite) và không nhận lỗi khác.</summary>
    [Fact]
    public async Task ChiMucLoc_VaNhanDienXungDot()
    {
        var a = await _rig.CreateHeaderAsync("A");
        var b = await _rig.CreateHeaderAsync("B");
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {a}");
        var act = () => _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {b}");
        act.Should().Throw<DbException>().WithMessage("*UNIQUE*");

        RatePriceRules.IsWriteConflict(new InvalidOperationException("transient", new DbUpdateException("x", new FakeSqlError(1205)))).Should().BeTrue();
        RatePriceRules.IsWriteConflict(new DbUpdateException("x", new FakeSqlError(547))).Should().BeFalse();
        RatePriceRules.IsWriteConflict(new InvalidOperationException("khac")).Should().BeFalse();
    }

    /// <summary>R-04-03-40: bên nhận EV-22 từ chối ⇒ cả lệnh rollback (không đổi, không nhật ký).</summary>
    [Fact]
    public async Task PhatSuKienLoi_RollbackCaLenh()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.Stamp(id), Name = "B", IsActive = false })).Status.Should().BeFalse();

        _rig.Rows("SELECT Name, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\"").Should().Equal("A|");
        _rig.Logs(before).Should().BeEmpty();
    }

    /// <summary>Hàm làm gì: chạy ràng buộc DataAnnotations như MVC. Tham số: <paramref name="command"/>. Trả về: các câu báo.</summary>
    /// <param name="command">Lệnh.</param>
    /// <returns>Câu báo.</returns>
    private static List<string> Messages(object command)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new(command), results, validateAllProperties: true);
        return results.Select(x => x.ErrorMessage!).ToList();
    }

    /// <summary>Lỗi CSDL giả mang mã <c>Number</c> như <c>SqlException</c>.</summary>
    /// <param name="number">Mã lỗi.</param>
    private sealed class FakeSqlError(int number) : DbException
    {
        /// <summary>Mã lỗi.</summary>
        public int Number { get; } = number;
    }
}
