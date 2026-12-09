using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Ghi chú nâng cao THEO KHÁCH SẠN (A-97; R-01-05-3/4/8/9/11/17/21/23): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm / chạy lô trên ghi chú của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đếm tham chiếu chỉ cho ghi chú của khách sạn đang mở;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; đơn vị chưa gán khách sạn ⇒ fail-closed.
/// </summary>
public sealed class AdvancedNoteHotelScopeTests : IDisposable
{
    private const int Dept1 = AdvancedNoteServiceRig.Dept1;
    private const int Dept2 = AdvancedNoteServiceRig.Dept2;

    private readonly AdvancedNoteServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Danh sách, tổng số và hàng chip chỉ tính ghi chú của khách sạn của vai trò; <c>HotelId</c> do máy chủ gán.</summary>
    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept1);
        await _rig.CreateNoteAsync("QUIET", "Yên tĩnh", departmentId: Dept2);

        var page = await _rig.Request(Dept1).Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1 });
        page.Status.Should().BeTrue(page.Message);
        page.Total.Should().Be(1);
        page.Data!.Select(x => x.Code).Should().Equal("SEA");
        var chips = await _rig.Request(Dept1).Service.Count(new AdvancedNoteCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        // Lọc «Chưa phân loại» (điều kiện OR dựng tay) KHÔNG được phá điều kiện khách sạn.
        var unclassified = await _rig.Request(Dept2).Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand
        {
            PageIndex = 1, Type = [App.Modules.PMS.Domain.EAdvancedNoteType.GuestFacing], TypeUnclassified = true,
        });
        unclassified.Data!.Select(x => x.Code).Should().Equal("QUIET");
        _rig.Rows("SELECT Code, HotelId FROM \"AdvancedNote\" ORDER BY Id").Should().Equal("SEA|1", "QUIET|2");
    }

    /// <summary>Mã / Tên trùng bị chặn TRONG khách sạn (kể cả Ngừng sử dụng, khác hoa thường); khách sạn khác dùng cùng Mã / Tên được, cả khi Thêm lẫn khi Sửa.</summary>
    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept1);
        await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept2);

        var sameCode = await _rig.Request(Dept1).Service.Create(AdvancedNoteServiceRig.NewNote("sea", "Khác"));
        (sameCode.Status, sameCode.Field).Should().Be((false, "Code"));
        var sameName = await _rig.Request(Dept1).Service.Create(AdvancedNoteServiceRig.NewNote("KHAC", "Hướng biển"));
        (sameName.Status, sameName.Field).Should().Be((false, "Name"));
        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(2);

        var own = await _rig.CreateNoteAsync("HILL", "Hướng đồi", departmentId: Dept2);
        await _rig.CreateNoteAsync("GARDEN", "Hướng vườn", departmentId: Dept1);
        var reuse = _rig.Request(Dept2);
        // Mã không đổi được sau khi tạo (R-01-05-6): dùng lại chỉ còn áp cho Tên — khách sạn 2 đổi sang Tên đang chỉ có ở khách sạn 1.
        var edited = await reuse.Service.Edit(_rig.EditNote(own, "HILL", "Hướng vườn"));
        edited.Status.Should().BeTrue(edited.Message + reuse.Errors);
        _rig.Rows($"SELECT HotelId, Code, Name FROM \"AdvancedNote\" WHERE Id = {own}").Should().Equal("2|HILL|Hướng vườn");
    }

    /// <summary>Mọi đường gọi theo Id trên ghi chú của khách sạn khác (đọc, sửa, xoá, đếm một dòng, đếm theo lô — kể cả lô trộn Id của mình) ⇒ bị từ chối với vi phạm 403, không đổi gì.</summary>
    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var own = await _rig.CreateNoteAsync("OWN", "Của tôi", departmentId: Dept1);
        var foreign = await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept2);
        _rig.SeedRoomLink(201, foreign);

        var actions = new Dictionary<string, Func<AdvancedNoteRequest, Task<(bool Status, object? Data)>>>
        {
            ["GetById"] = async r => { var x = await r.Service.GetById(foreign); return (x.Status, x.Data); },
            ["Edit"] = async r => { var x = await r.Service.Edit(_rig.EditNote(foreign, "SEA", "Bị đổi", status: false)); return (x.Status, x.Data); },
            ["Delete"] = async r => { var x = await r.Service.Delete(foreign); return (x.Status, x.Data); },
            ["CountReferences"] = async r => { var x = await r.Service.CountReferences(foreign); return (x.Status, x.Data); },
            ["CountReferencesBatch"] = async r => { var x = await r.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] }); return (x.Status, x.Data); },
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(Dept1);
            var (status, data) = await act(request);
            status.Should().BeFalse(name);
            data.Should().BeNull($"{name}: không trả dữ liệu của khách sạn khác");
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{name}: bộ lọc action đổi vi phạm thành 403");
        }

        _rig.Rows($"SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"AdvancedNote\" WHERE Id = {foreign}").Should().Equal("2|SEA|Hướng biển|1|");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(1);
    }

    /// <summary>Thao tác hàng loạt trộn Id của mình và của khách sạn khác: dòng khách sạn khác báo NOT_FOUND và nguyên vẹn, dòng của mình được xử lý (R-01-05-21).</summary>
    [Fact]
    public async Task HangLoat_DongKhachSanKhac_NotFound_KhongBiDung()
    {
        var own = await _rig.CreateNoteAsync("OWN", "Của tôi", departmentId: Dept1);
        var foreign = await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept2);

        var off = await _rig.Request(Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        off.Data!.SuccessIds.Should().Equal(own);
        off.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));
        _rig.Rows("SELECT Code, Status, IFNULL(UpdatedUser, '') FROM \"AdvancedNote\" ORDER BY Id").Should().Equal($"OWN|0|{AdvancedNoteServiceRig.ActorId}", "SEA|1|");

        _rig.Execute($"UPDATE \"AdvancedNote\" SET Status = 0 WHERE Id = {foreign}");
        var on = await _rig.Request(Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        on.Data!.SuccessIds.Should().Equal(own);
        _rig.Rows("SELECT Code, Status FROM \"AdvancedNote\" ORDER BY Id").Should().Equal("OWN|1", "SEA|0");

        var delete = await _rig.Request(Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [own, foreign], ConfirmIrreversible = true });
        delete.Data!.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"AdvancedNote\"").Should().Equal(["SEA"], "chỉ dòng của khách sạn mình bị xoá");
    }

    /// <summary>Sửa giữ nguyên <c>HotelId</c>; đếm tham chiếu và chặn xoá tính theo GHI CHÚ của khách sạn đang mở — hàng nối của ghi chú cùng Mã ở khách sạn khác không được tính.</summary>
    [Fact]
    public async Task Sua_GiuNguyenHotelId_DemThamChieuVaXoa_ChiGhiChuCuaKhachSan()
    {
        var own = await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept1);
        var twin = await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept2);
        var edit = _rig.Request(Dept1);
        var edited = await edit.Service.Edit(_rig.EditNote(own, "SEA", "Hướng biển mới"));
        edited.Status.Should().BeTrue(edited.Message + edit.Errors);
        _rig.Rows($"SELECT HotelId, Name FROM \"AdvancedNote\" WHERE Id = {own}").Should().Equal("1|Hướng biển mới");

        _rig.SeedRoomLink(201, twin);
        _rig.SeedRoomLink(202, twin);
        (await _rig.Request(Dept1).Service.CountReferences(own)).Data.Should().BeEmpty("hàng nối thuộc ghi chú của khách sạn khác");
        (await _rig.Request(Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own] })).Data.Should().BeEmpty();
        (await _rig.Request(Dept2).Service.CountReferences(twin)).Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("RoomAdvancedNote", 2));
        var blocked = await _rig.Request(Dept2).Service.Delete(twin);
        (blocked.Status, blocked.Message).Should().Be((false, "Không thể xoá vì đã có 2 bản ghi khác sử dụng"));

        (await _rig.Request(Dept1).Service.Delete(own)).Status.Should().BeTrue();
        _rig.Rows("SELECT HotelId FROM \"AdvancedNote\"").Should().Equal("2");
    }

    /// <summary>Đơn vị của vai trò chưa gán khách sạn: đọc, ghi, đếm đều bị chặn (fail-closed), không ghi gì.</summary>
    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var id = await _rig.CreateNoteAsync("SEA", "Hướng biển", departmentId: Dept1);

        var read = _rig.Request(99);
        (await read.Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1 })).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var chips = _rig.Request(99);
        (await chips.Service.Count(new AdvancedNoteCountCommand())).Status.Should().BeFalse();
        chips.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var count = _rig.Request(99);
        (await count.Service.CountReferences(id)).Status.Should().BeFalse();
        count.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var write = _rig.Request(99);
        (await write.Service.Create(AdvancedNoteServiceRig.NewNote("X", "X"))).Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(1);
    }
}
