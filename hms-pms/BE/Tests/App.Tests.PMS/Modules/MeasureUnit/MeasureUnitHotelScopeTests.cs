using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Đơn vị tính THEO KHÁCH SẠN (A-97; R-01-03-3/4/5/8…12/17): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm đơn vị của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đơn vị đang được dịch vụ / sản phẩm của khách sạn dùng thì không xoá được và đổi tên phải xác nhận;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; đơn vị (Department) chưa gán khách sạn ⇒ fail-closed.
/// </summary>
public sealed class MeasureUnitHotelScopeTests : IDisposable
{
    private readonly MeasureUnitServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateAsync(MeasureUnitServiceRig.Dept1, "LON", "Lon");
        await _rig.CreateAsync(MeasureUnitServiceRig.Dept2, "CHAI", "Chai");

        var page = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.SearchPagedAsync(new UnitSearchPagedCommand { PageIndex = 1 });
        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("LON");
        var chips = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Count(new UnitCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        _rig.Rows("SELECT Code, HotelId FROM \"Unit\" ORDER BY Id").Should().Equal("LON|1", "CHAI|2");
    }

    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        await _rig.CreateAsync(MeasureUnitServiceRig.Dept1, "LON", "Lon");
        await _rig.CreateAsync(MeasureUnitServiceRig.Dept2, "LON", "Lon");

        var sameCode = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Create(new CreateUnitCommand { Code = "LON", Name = "Khac" });
        (sameCode.Status, sameCode.Field).Should().Be((false, "Code"));
        var sameName = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Create(new CreateUnitCommand { Code = "KHAC", Name = "Lon" });
        (sameName.Status, sameName.Field).Should().Be((false, "Name"));
        _rig.Rows("SELECT COUNT(*) FROM \"Unit\"").Should().Equal("2");
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var foreign = await _rig.CreateAsync(MeasureUnitServiceRig.Dept2, "LON", "Lon");

        var actions = new Dictionary<string, Func<MeasureUnitRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditUnitCommand { Id = foreign, ExpectedUpdatedDate = _rig.StampOf(foreign), Code = "LON", Name = "Bi doi", Status = false })).Status,
            ["Delete"] = async r => (await r.Service.Delete(foreign)).Status,
            ["CountReferences"] = async r => (await r.Service.CountReferences(foreign)).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(MeasureUnitServiceRig.Dept1);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{name}: bộ lọc action đổi vi phạm thành 403");
        }

        _rig.Rows("SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"Unit\"").Should().Equal("2|LON|Lon|1|");
    }

    [Fact]
    public async Task HaiKhachSan_DonViDangDung_KhongXoaDuoc_DoiTenPhaiXacNhan_KhachSanKhacKhongBiAnhHuong()
    {
        var used1 = await _rig.CreateAsync(MeasureUnitServiceRig.Dept1, "LON", "Lon");
        var used2 = await _rig.CreateAsync(MeasureUnitServiceRig.Dept2, "LON", "Lon");
        var free2 = await _rig.CreateAsync(MeasureUnitServiceRig.Dept2, "CHAI", "Chai");
        _rig.SeedService(1, "DV1", used1);
        _rig.SeedProduct(1, "SP1", used1);
        _rig.SeedProduct(2, "SP2", used2);
        _rig.SeedService(2, "LAC", used1);   // dữ liệu lệch của khách sạn khác: KHÔNG được tính (đếm trong khách sạn đang mở — R-01-03-9, A-97)

        var count = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.CountReferences(used1);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("Service", 1), ("Product", 1));
        var blocked1 = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Delete(used1);
        (blocked1.Status, blocked1.Message).Should().Be((false, "Không thể xoá vì đã có 2 bản ghi khác sử dụng"));
        var rename1 = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Edit(new EditUnitCommand { Id = used1, ExpectedUpdatedDate = _rig.StampOf(used1), Code = "LON", Name = "Lon nho", Status = true });
        (rename1.Status, rename1.Message, rename1.Field).Should().Be((false, "Đơn vị tính đã được dùng nên không đổi được Tên", "Name"));

        // Khách sạn 2 cùng Mã / Tên: đếm và chặn theo tham chiếu CỦA NÓ — xoá bị chặn (1 sản phẩm), đổi Tên bị khoá (UNIT_NAME_LOCKED).
        var blocked2 = await _rig.Request(MeasureUnitServiceRig.Dept2).Service.Delete(used2);
        (blocked2.Status, blocked2.Message).Should().Be((false, "Không thể xoá vì đã có 1 bản ghi khác sử dụng"));
        var rename2 = await _rig.Request(MeasureUnitServiceRig.Dept2).Service.Edit(new EditUnitCommand { Id = used2, ExpectedUpdatedDate = _rig.StampOf(used2), Code = "LON", Name = "LON", Status = true });
        rename2.Status.Should().BeFalse("đổi hoa thường cũng là đổi tên (R-01-03-11)");
        _rig.Rows("SELECT Id, Name FROM \"Unit\" ORDER BY Id").Should().Equal($"{used1}|Lon", $"{used2}|Lon", $"{free2}|Chai");

        // Đơn vị không ai trong khách sạn dùng: vẫn đổi Tên được, xoá thật được.
        var renameFree = await _rig.Request(MeasureUnitServiceRig.Dept2).Service.Edit(new EditUnitCommand { Id = free2, ExpectedUpdatedDate = _rig.StampOf(free2), Code = "CHAI", Name = "Chai to", Status = true });
        renameFree.Status.Should().BeTrue(renameFree.Message);
        (await _rig.Request(MeasureUnitServiceRig.Dept2).Service.Delete(free2)).Status.Should().BeTrue();

        // Không còn luồng xác nhận đổi tên (dev 2026-12-09): đơn vị đang được dùng thì Tên bị khoá dù client cũ còn gửi cờ thừa — chỉ đổi được phần khác (Trạng thái).
        var renameUsed = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Edit(new EditUnitCommand { Id = used1, ExpectedUpdatedDate = _rig.StampOf(used1), Code = "LON", Name = "Lon nho", Status = true });
        (renameUsed.Status, renameUsed.Message, renameUsed.Field).Should().Be((false, "Đơn vị tính đã được dùng nên không đổi được Tên", "Name"));
        _rig.Rows("SELECT Id, HotelId, Name FROM \"Unit\" ORDER BY Id").Should().Equal($"{used1}|1|Lon", $"{used2}|2|Lon");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        await _rig.CreateAsync(MeasureUnitServiceRig.Dept1, "LON", "Lon");

        var read = _rig.Request(99);
        (await read.Service.SearchPagedAsync(new UnitSearchPagedCommand { PageIndex = 1 })).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var write = _rig.Request(99);
        (await write.Service.Create(new CreateUnitCommand { Code = "X", Name = "X" })).Status.Should().BeFalse();
        _rig.Rows("SELECT COUNT(*) FROM \"Unit\"").Should().Equal("1");
    }
}
