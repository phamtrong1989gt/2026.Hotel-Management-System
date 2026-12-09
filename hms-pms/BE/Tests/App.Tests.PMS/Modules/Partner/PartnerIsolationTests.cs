using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// Ca CÁCH LY và BẢO VỆ KHI XOÁ của đối tác (danh mục THEO KHÁCH SẠN — R-03-02-1/2/20/24/25/35): lệnh Thêm / Sửa mang <c>HotelId</c> khác khách sạn của vai trò ⇒ vi phạm (403), không ghi; thao tác hàng loạt mang Id khách sạn khác ⇒ NOT_FOUND từng dòng, hàng của khách sạn khác nguyên vẹn;
/// xoá bị chặn khi còn tham chiếu và với đối tác mặc định; <c>IPartnerDirectory</c> hỏi khách sạn khác ⇒ vi phạm (403).
/// </summary>
public sealed class PartnerIsolationTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Thêm một đối tác ở khách sạn của đơn vị (nhóm đang Sử dụng của khách sạn đó) và trả Id.</summary>
    private async Task<int> CreateAsync(int departmentId, string code)
    {
        var request = _rig.Request(departmentId);
        var groupId = departmentId == PartnerServiceRig.Dept1 ? 10 : 20;
        var response = await request.Service.Create(PartnerServiceRig.NewPartner(groupId, code));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data!.Id;
    }

    private List<string> Snapshot() => _rig.Rows("SELECT Id, HotelId, Code, Name, Status, IsDefault FROM \"Partner\" ORDER BY Id");

    [Fact]
    public async Task ThemVaSua_MangHotelIdKhacKhachSanCuaVaiTro_ViPham403_KhongGhi()
    {
        var own = await CreateAsync(PartnerServiceRig.Dept1, "P01");
        var before = Snapshot();
        var logs = _rig.Rows("SELECT COUNT(*) FROM \"Log\"");

        var create = _rig.Request(PartnerServiceRig.Dept1);
        var command = PartnerServiceRig.NewPartner(10, "P02");
        command.HotelId = 2;
        var created = await create.Service.Create(command);
        created.Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lệnh Thêm mang khách sạn khác (R-03-02-1/2)");

        var edit = _rig.Request(PartnerServiceRig.Dept1);
        var edited = await edit.Service.Edit(new EditPartnerCommand { Id = own, HotelId = 2, PartnerGroupId = 10, Code = "P01", Name = "Doi ten", Status = false, ConfirmWarnings = true });
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lệnh Sửa mang khách sạn khác");

        Snapshot().Should().Equal(before, "không ghi gì");
        _rig.Rows("SELECT COUNT(*) FROM \"Log\"").Should().Equal(logs, "không ghi nhật ký");
    }

    [Fact]
    public async Task HangLoat_IdKhachSanKhac_NotFoundTungDong_HangKhachSanKhacNguyenVen()
    {
        var own = await CreateAsync(PartnerServiceRig.Dept1, "P01");
        var foreign = await CreateAsync(PartnerServiceRig.Dept2, "P01");
        var foreignRow = _rig.Rows($"SELECT Code, Status, UpdatedDate IS NULL FROM \"Partner\" WHERE Id = {foreign}");

        var off = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        off.Status.Should().BeTrue(off.Message);
        off.Data!.SuccessIds.Should().Equal(own);
        off.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));

        var on = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        on.Status.Should().BeTrue(on.Message);
        on.Data!.SuccessIds.Should().Equal(own);
        on.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));

        var delete = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [own, foreign], ConfirmIrreversible = true });
        delete.Status.Should().BeTrue(delete.Message);
        delete.Data!.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));

        _rig.Rows($"SELECT Code, Status, UpdatedDate IS NULL FROM \"Partner\" WHERE Id = {foreign}").Should().Equal(foreignRow, "hàng của khách sạn 2 không bị đụng");
        _rig.Rows($"SELECT COUNT(*) FROM \"Partner\" WHERE Id = {own}").Should().Equal("0");
    }

    [Fact]
    public async Task Xoa_ConThamChieuHoacDoiTacMacDinh_BiChan_DonVaHangLoat()
    {
        var isDefault = await CreateAsync(PartnerServiceRig.Dept1, PartnerRules.DefaultCode);
        var booked = await CreateAsync(PartnerServiceRig.Dept1, "CO_DON");
        var paid = await CreateAsync(PartnerServiceRig.Dept1, "CO_PHIEU");
        var free = await CreateAsync(PartnerServiceRig.Dept1, "TRONG");
        _rig.SeedReservation(1, booked, "R1");
        _rig.SeedReservation(1, booked, "R2");
        _rig.SeedReceipt(1, paid);

        (await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(isDefault)).Message.Should().Be("Đối tác mặc định không xoá được");
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(booked)).Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(paid)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var editor = _rig.Request(PartnerServiceRig.Dept1);
        var stamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Partner>(editor.Db, isDefault);
        var deactivate = await editor.Service.Edit(new EditPartnerCommand { Id = isDefault, PartnerGroupId = 10, Code = PartnerRules.DefaultCode, Name = "Doi tac KHACH_LE", Status = false, ExpectedUpdatedDate = stamp });
        deactivate.Status.Should().BeFalse();
        deactivate.Field.Should().Be("Status", "đối tác mặc định không ngừng sử dụng được (R-03-02-24)");

        var batch = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [isDefault, booked, paid, free], ConfirmIrreversible = true });
        batch.Status.Should().BeTrue(batch.Message);
        batch.Data!.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(isDefault, "DEFAULT_PROTECTED"), (booked, "IN_USE"), (paid, "IN_USE")]);
        _rig.Rows("SELECT Code FROM \"Partner\" ORDER BY Id").Should().Equal(PartnerRules.DefaultCode, "CO_DON", "CO_PHIEU");
    }

    [Fact]
    public async Task Directory_HoiKhachSanKhac_ViPham403_KhongTraDuLieu()
    {
        var foreign = await CreateAsync(PartnerServiceRig.Dept2, "P02");

        var search = _rig.Request(PartnerServiceRig.Dept1);
        var found = await search.Directory.SearchAsync(2, null);
        found.Status.Should().BeFalse();
        found.Data.Should().BeNull();
        search.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var list = _rig.Request(PartnerServiceRig.Dept1);
        (await list.Directory.ListAsync(2, 1, 50)).Data.Should().BeNull();
        list.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var get = _rig.Request(PartnerServiceRig.Dept1);
        (await get.Directory.GetAsync(2, foreign)).Data.Should().BeNull();
        get.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        // Khách sạn của vai trò + Id của khách sạn khác: truy vấn theo điều kiện chỉ LỌC ⇒ «không tồn tại», không vi phạm (R-03-02-26).
        var own = _rig.Request(PartnerServiceRig.Dept1);
        (await own.Directory.GetAsync(1, foreign)).Message.Should().Be("Dữ liệu không tồn tại");
        own.Hotel.Violation.Should().BeNull();
    }
}
