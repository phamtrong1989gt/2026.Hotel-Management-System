using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.GuestClass;

/// <summary>
/// Hạng khách THEO KHÁCH SẠN (A-97; R-01-02-3/4/5/8/9/17): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm hạng của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đếm tham chiếu chỉ trong khách sạn;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; đơn vị chưa gán khách sạn ⇒ fail-closed.
/// </summary>
public sealed class GuestClassHotelScopeTests : IDisposable
{
    private readonly GuestClassServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateAsync(GuestClassServiceRig.Dept1, "VIP", "VIP");
        await _rig.CreateAsync(GuestClassServiceRig.Dept2, "VVIP", "VVIP");

        var page = await _rig.Request(GuestClassServiceRig.Dept1).Service.SearchPagedAsync(new GuestClassSearchPagedCommand { PageIndex = 1 });
        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("VIP");
        var chips = await _rig.Request(GuestClassServiceRig.Dept1).Service.Count(new GuestClassCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        _rig.Rows("SELECT Code, HotelId FROM \"GuestClass\" ORDER BY Id").Should().Equal("VIP|1", "VVIP|2");
    }

    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        await _rig.CreateAsync(GuestClassServiceRig.Dept1, "VIP", "Khach VIP");
        await _rig.CreateAsync(GuestClassServiceRig.Dept2, "VIP", "Khach VIP");

        var sameCode = await _rig.Request(GuestClassServiceRig.Dept1).Service.Create(new CreateGuestClassCommand { Code = "VIP", Name = "Khac" });
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        var sameName = await _rig.Request(GuestClassServiceRig.Dept1).Service.Create(new CreateGuestClassCommand { Code = "KHAC", Name = "Khach VIP" });
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        _rig.Rows("SELECT COUNT(*) FROM \"GuestClass\"").Should().Equal("2");
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var foreign = await _rig.CreateAsync(GuestClassServiceRig.Dept2, "VIP", "Khach VIP");

        var actions = new Dictionary<string, Func<GuestClassRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditGuestClassCommand { Id = foreign, ExpectedUpdatedDate = _rig.StampOf(foreign), IsHighlighted = false, Code = "VIP", Name = "Bi doi", Status = false })).Status,
            ["Delete"] = async r => (await r.Service.Delete(foreign)).Status,
            ["CountReferences"] = async r => (await r.Service.CountReferences(foreign)).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(GuestClassServiceRig.Dept1);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{name}: bộ lọc action đổi vi phạm thành 403");
        }

        _rig.Rows("SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"GuestClass\"").Should().Equal("2|VIP|Khach VIP|1|");
    }

    [Fact]
    public async Task Sua_GiuNguyenHotelId_DemThamChieuVaXoa_ChiTrongKhachSan()
    {
        var own = await _rig.CreateAsync(GuestClassServiceRig.Dept1, "VIP", "Khach VIP");
        var edit = _rig.Request(GuestClassServiceRig.Dept1);
        var edited = await edit.Service.Edit(new EditGuestClassCommand { Id = own, ExpectedUpdatedDate = _rig.StampOf(own), IsHighlighted = false, Code = "VIP", Name = "Doi ten", Status = true });
        edited.Status.Should().BeTrue(edited.Message + edit.Errors);
        _rig.Rows("SELECT HotelId, Name FROM \"GuestClass\"").Should().Equal("1|Doi ten");

        _rig.SeedCustomer(1, own);
        _rig.SeedCustomer(2, own);   // dữ liệu lệch của khách sạn khác: KHÔNG được tính (đếm trong khách sạn đang mở — R-01-02-9)
        var count = await _rig.Request(GuestClassServiceRig.Dept1).Service.CountReferences(own);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("Customer", 1));
        var blocked = await _rig.Request(GuestClassServiceRig.Dept1).Service.Delete(own);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var free = await _rig.CreateAsync(GuestClassServiceRig.Dept1, "THUONG", "Thường");
        (await _rig.Request(GuestClassServiceRig.Dept1).Service.Delete(free)).Status.Should().BeTrue();
        _rig.Rows("SELECT COUNT(*) FROM \"GuestClass\"").Should().Equal("1");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        await _rig.CreateAsync(GuestClassServiceRig.Dept1, "VIP", "Khach VIP");

        var read = _rig.Request(99);
        (await read.Service.SearchPagedAsync(new GuestClassSearchPagedCommand { PageIndex = 1 })).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var write = _rig.Request(99);
        (await write.Service.Create(new CreateGuestClassCommand { Code = "X", Name = "X" })).Status.Should().BeFalse();
        _rig.Rows("SELECT COUNT(*) FROM \"GuestClass\"").Should().Equal("1");
    }
}
