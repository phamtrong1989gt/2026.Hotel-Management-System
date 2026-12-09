using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Dev chốt 2026-12-03 (thay R-06-02-5 «chọn đối tác ⇒ điền nhóm»): NHÓM ĐỐI TÁC chọn TRƯỚC, đối tác lọc theo nhóm.
/// (1) SearchPartners <c>PartnerGroupId</c> ⇒ chỉ đối tác thuộc nhóm, ghép <c>ActiveOnly</c>, cắt 20 SAU lọc; (2) GetFormContext trả đối tác mặc định «Khách lẻ» (null khi không có / Ngừng);
/// (3) CreateReservation: đối tác không thuộc nhóm gửi lên ⇒ <c>PARTNER_NOT_IN_GROUP</c> dưới ô Đối tác, không ghi gì;
/// (4) đã BỎ — ĐỔI 2026-12-04 theo dev (decisions #107 mục 8): ô «Mã đặt phòng trực tuyến» luôn hiện ⇒ gỡ cờ <c>IsOta</c> khỏi SearchPartnerGroups / đối tác mặc định (thêm ở #105 S2) cùng ca test của nó.
/// </summary>
public sealed class ReservationPartnerGroupFirstTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private int SeedGroup(string code, bool active) => _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", code), ("Name", "Nhóm " + code), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedPartner(string code, int group, bool active, string? name = null)
        => _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", code), ("Name", name ?? "Đối tác " + code), ("IsDefault", 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    [Fact]
    public async Task SearchPartners_TheoNhom_GhepActiveOnly_Cat20SauLoc()
    {
        var ota = SeedGroup("OTA", true);
        for (var i = 0; i < 25; i++)
            SeedPartner($"A{i:00}", _rig.Group, true, $"A đối tác lẻ {i:00}");   // 25 dòng nhóm khác, tên đứng TRƯỚC
        var stopped = SeedPartner("ZN", ota, false, "Z OTA ngừng");
        var live = SeedPartner("ZL", ota, true, "Z OTA đang dùng");

        var inGroup = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand { PartnerGroupId = ota });
        inGroup.Status.Should().BeTrue(inGroup.Message);
        inGroup.Data.Select(x => x.Id).Should().BeEquivalentTo([stopped, live], "chỉ đối tác của nhóm, lọc TRƯỚC khi cắt 20 (25 dòng nhóm khác đứng trước theo tên)");

        var activeInGroup = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand { PartnerGroupId = ota, ActiveOnly = true });
        activeInGroup.Data.Select(x => x.Id).Should().Equal(live);

        var keyed = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand { PartnerGroupId = _rig.Group, Key = "A đối tác lẻ 0" });
        keyed.Data.Should().HaveCount(10).And.OnlyContain(x => x.PartnerGroupId == _rig.Group);

        var all = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand());
        all.Data.Should().HaveCount(20, "không gửi nhóm ⇒ hành vi cũ (mọi nhóm)");
    }

    [Fact]
    public async Task GetFormContext_DoiTacMacDinh_NullKhiNgungHoacNhomNgung()
    {
        var form = await _rig.Request().Service.GetFormContext();
        form.Status.Should().BeTrue(form.Message);
        form.Data.DefaultPartner.Should().NotBeNull();
        form.Data.DefaultPartner!.Id.Should().Be(_rig.Partner);
        form.Data.DefaultPartner.PartnerGroupId.Should().Be(_rig.Group);
        form.Data.DefaultPartner.Name.Should().Be("Khách lẻ");

        _rig.Base.Execute($"UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = {_rig.Group}");
        (await _rig.Request().Service.GetFormContext()).Data.DefaultPartner.Should().BeNull("nhóm của đối tác mặc định Ngừng ⇒ không điền sẵn");

        _rig.Base.Execute($"UPDATE \"PartnerGroup\" SET Status = 1 WHERE Id = {_rig.Group}");
        _rig.Base.Execute($"UPDATE \"Partner\" SET Status = 0 WHERE Id = {_rig.Partner}");
        (await _rig.Request().Service.GetFormContext()).Data.DefaultPartner.Should().BeNull("đối tác mặc định Ngừng ⇒ null");

        _rig.Base.Execute($"UPDATE \"Partner\" SET Status = 1, IsDefault = 0 WHERE Id = {_rig.Partner}");
        (await _rig.Request().Service.GetFormContext()).Data.DefaultPartner.Should().BeNull("không có đối tác mặc định ⇒ null");
    }

    [Fact]
    public async Task TaoDon_DoiTacKhongThuocNhom_TuChoiDuoiODoiTac_KhongGhi_CungNhomThiQua()
    {
        var ota = SeedGroup("OTA", true);
        var command = _rig.Create(requestId: "pg-x");
        command.PartnerGroupId = ota;   // đối tác Khách lẻ thuộc nhóm LE
        var rejected = await _rig.Request().Service.CreateReservation(command, true);
        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be(nameof(CreateReservationCommand.PartnerId));
        rejected.Message.Should().Be(ReservationRules.MsgPartnerNotInGroup);
        rejected.Data!.ResultCode.Should().Be(ReservationRules.CodePartnerNotInGroup);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Reservation\"").Should().Be(0);

        var same = _rig.Create(requestId: "pg-ok");
        same.PartnerGroupId = _rig.Group;
        (await _rig.Request().Service.CreateReservation(same, true)).Status.Should().BeTrue();
        var empty = _rig.Create(requestId: "pg-null");
        empty.PartnerGroupId = null;
        (await _rig.Request().Service.CreateReservation(empty, true)).Status.Should().BeTrue("không gửi nhóm ⇒ nhóm của đối tác (như cũ)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE PartnerGroupId = {_rig.Group}").Should().Be(2);
    }
}
