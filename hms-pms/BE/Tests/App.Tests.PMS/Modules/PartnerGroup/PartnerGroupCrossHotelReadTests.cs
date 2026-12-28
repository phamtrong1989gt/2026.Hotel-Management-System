using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// ĐỌC CHÉO KHÁCH SẠN CHỈ-ĐỌC (R-03-01-2; prep-prompt mục 1; A-93): ô lọc Khách sạn cho XEM nhóm của khách sạn khác ở <c>SearchPaged</c> / <c>Count</c> (quyền <c>Index</c>) bằng đường TƯỜNG MINH <c>GetAllFromHotelAsync</c> — lọc, sắp, cắt trang đúng; không ghi,
/// không vi phạm phạm vi; khách sạn Ngừng sử dụng / không tồn tại bị từ chối và KHÔNG có trong danh sách chọn <c>SearchHotels</c>. Phần đối xứng — GHI vào khách sạn khác ⇒ 403 — nằm ở <see cref="PartnerGroupHotelIsolationTests"/>.
/// </summary>
public sealed class PartnerGroupCrossHotelReadTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task SeedAsync()
    {
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "A1", "Nhom A1");
        var b1 = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B1", "Nhom B1", isOta: true);
        var b2 = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B2", "Nhom B2");
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B3", "Nhom B3");
        var stop = await _rig.Request(PartnerGroupServiceRig.Dept2).Service.Edit(new() { Id = b2, ExpectedUpdatedDate = _rig.StampOf(b2), Code = "B2", Name = "Nhom B2", IsOta = false, Status = false });
        stop.Status.Should().BeTrue(stop.Message);
        b1.Should().BeGreaterThan(0);
    }

    /// <summary>Khách sạn 1 chọn khách sạn 2 ở ô lọc ⇒ thấy ĐÚNG nhóm của khách sạn 2 (kể cả Ngừng sử dụng), Id giảm dần, kèm tên khách sạn; lọc Mã / Tên / OTA / Trạng thái, sắp theo cột, cắt trang và tổng số đúng; không vi phạm phạm vi, không ghi gì.</summary>
    [Fact]
    public async Task DocKhachSanKhac_SearchPaged_LocSapTrang_ChiDoc()
    {
        await SeedAsync();
        var snapshot = _rig.Rows("SELECT Id, HotelId, Code, Name, IsOta, Status, IFNULL(UpdatedUser, '') FROM \"PartnerGroup\" ORDER BY Id");

        var all = _rig.Request(PartnerGroupServiceRig.Dept1);
        var page = await all.Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2 });
        page.Status.Should().BeTrue(page.Message + " " + all.Errors);
        page.Data!.Select(x => x.Code).Should().Equal("B3", "B2", "B1");   // mặc định Id giảm dần (R-03-01-20)
        page.Data.Should().OnlyContain(x => x.HotelId == 2 && x.HotelName == "Khach san Hai");
        page.Total.Should().Be(3);
        all.Hotel.Violation.Should().BeNull("đọc chéo đi đường tường minh — không phải vi phạm phạm vi");

        var ota = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, IsOta = true });
        ota.Data!.Select(x => x.Code).Should().Equal("B1");
        var active = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Status = true });
        active.Data!.Select(x => x.Code).Should().Equal("B3", "B1");
        var byCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Code = "B2" });   // chứa chuỗi; không phân biệt hoa thường do collation SQL Server (SQLite INSTR phân biệt) — chưa kiểm trên SQL Server thật
        byCode.Data!.Select(x => x.Code).Should().Equal("B2");
        var byName = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Name = "Nhom B" });
        byName.Total.Should().Be(3);
        var none = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Code = "A1" });
        none.Data.Should().BeEmpty("nhóm A1 là của khách sạn 1 — không lẫn sang kết quả đọc chéo");

        var sorted = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, SortBy = "Code", SortType = "asc" });
        sorted.Data!.Select(x => x.Code).Should().Equal("B1", "B2", "B3");
        var paged = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, PageIndex = 2, PageSize = 2 });
        paged.Data!.Select(x => x.Code).Should().Equal("B1");
        (paged.Total, paged.PageIndex, paged.PageSize).Should().Be((3L, 2, 2));
        var badSort = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, SortBy = "Password", SortType = "asc" });
        badSort.Data!.Select(x => x.Code).Should().Equal("B3", "B2", "B1");   // cột sắp lạ rơi về mặc định, không lỗi

        _rig.Rows("SELECT Id, HotelId, Code, Name, IsOta, Status, IFNULL(UpdatedUser, '') FROM \"PartnerGroup\" ORDER BY Id").Should().Equal(snapshot, "đọc chéo KHÔNG ghi gì");
    }

    /// <summary>Chọn khách sạn đang mở (cùng Id hoặc bỏ trống) ⇒ đường có phạm vi thường, chỉ thấy nhóm của mình; khách sạn 1 KHÔNG thấy nhóm khách sạn 2 nếu không chọn khách sạn 2.</summary>
    [Fact]
    public async Task ChonKhachSanDangMo_HoacBoTrong_DuongThuong_ChiThayNhomCuaMinh()
    {
        await SeedAsync();

        var own = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 1 });
        own.Data!.Select(x => x.Code).Should().Equal("A1");
        var empty = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand());
        empty.Data!.Select(x => x.Code).Should().Equal("A1");
        var zero = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 0 });
        zero.Data!.Select(x => x.Code).Should().Equal(["A1"], "0 = không chọn");
    }

    /// <summary>Hàng chip đọc chéo: «Tất cả» / Sử dụng / Không sử dụng đếm đúng nhóm của khách sạn xem, bỏ qua cột Trạng thái của bộ lọc, theo các bộ lọc khác.</summary>
    [Fact]
    public async Task DocKhachSanKhac_Count_DemDungNhomCuaKhachSanXem()
    {
        await SeedAsync();

        var chips = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Count(new PartnerGroupCountCommand { HotelId = 2, Status = false });   // Status của bộ lọc bị bỏ qua
        chips.Status.Should().BeTrue(chips.Message);
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(3);
        chips.Data.Single(c => c.Status == EFlagStatus.On).Count.Should().Be(2);
        chips.Data.Single(c => c.Status == EFlagStatus.Off).Count.Should().Be(1);

        var ownChips = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Count(new PartnerGroupCountCommand());
        ownChips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "không chọn khách sạn khác ⇒ chỉ đếm nhóm của khách sạn đang mở");

        var otaOnly = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Count(new PartnerGroupCountCommand { HotelId = 2, IsOta = true });
        otaOnly.Data!.Single(c => c.Status is null).Count.Should().Be(1);
    }

    /// <summary>Khách sạn Ngừng sử dụng hoặc không tồn tại ở ô lọc ⇒ từ chối «Khách sạn không hợp lệ» (field <c>HotelId</c>) ở cả SearchPaged lẫn Count — KHÔNG đọc gì (R-03-01-2: danh sách chọn chỉ có khách sạn Sử dụng).</summary>
    [Fact]
    public async Task KhachSanNgungSuDungHoacKhongCo_BiTuChoi()
    {
        await SeedAsync();

        foreach (var hotelId in new[] { PartnerGroupServiceRig.HotelStopped, 99 })
        {
            var request = _rig.Request(PartnerGroupServiceRig.Dept1);
            var page = await request.Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = hotelId });
            (page.Status, page.Field, page.Message).Should().Be((false, "HotelId", "Khách sạn không hợp lệ"));
            var chips = await request.Service.Count(new PartnerGroupCountCommand { HotelId = hotelId });
            (chips.Status, chips.Field).Should().Be((false, "HotelId"));
        }
    }

    /// <summary>A-243: người dùng KHÔNG có vai trò ở khách sạn 2 ⇒ không đọc được nhóm của nó, không thấy nó ở ô chọn; câu báo GIỐNG khách sạn không tồn tại (không lộ khách sạn nào có thật).</summary>
    [Fact]
    public async Task KhongCoVaiTroOKhachSanKhac_KhongDocDuoc_KhongThayTrongDanhSachChon()
    {
        await SeedAsync();
        _rig.RoleDepartments.Remove(PartnerGroupServiceRig.Dept2);

        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        var page = await request.Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2 });
        (page.Status, page.Field, page.Message, page.Data?.Count ?? 0).Should().Be((false, "HotelId", "Khách sạn không hợp lệ", 0));
        var chips = await request.Service.Count(new PartnerGroupCountCommand { HotelId = 2 });
        (chips.Status, chips.Field).Should().Be((false, "HotelId"));
        (await request.Service.SearchHotels(null)).Data!.Select(x => x.Id).Should().Equal(1);
        (await request.Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 1 })).Data.Should().ContainSingle(x => x.Code == "A1", "khách sạn của chính vai trò vẫn đọc như thường");
    }

    /// <summary>Ô lọc Khách sạn (<c>SearchHotels</c>): chỉ khách sạn Sử dụng, khách sạn của vai trò xếp đầu và <c>IsCurrent</c>; lọc theo từ khoá Mã / Tên không phân biệt hoa thường; khách sạn Ngừng sử dụng không có; vai trò khách sạn 2 thấy khách sạn 2 là «hiện tại».</summary>
    [Fact]
    public async Task SearchHotels_ChiKhachSanSuDung_KhachSanCuaVaiTroDauVaIsCurrent()
    {
        var one = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchHotels(null);
        one.Status.Should().BeTrue(one.Message);
        one.Data!.Select(x => (x.Id, x.IsCurrent, x.DisplayName)).Should().Equal([(1, true, "KS1 - Khach san Mot"), (2, false, "KS2 - Khach san Hai")], "khách sạn 3 đã Ngừng sử dụng ⇒ không có trong danh sách chọn");

        var two = await _rig.Request(PartnerGroupServiceRig.Dept2).Service.SearchHotels(string.Empty);
        two.Data!.Select(x => (x.Id, x.IsCurrent)).Should().Equal([(2, true), (1, false)], "khách sạn của vai trò luôn xếp đầu");

        var filtered = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchHotels(" HAI ");
        filtered.Data!.Select(x => x.Id).Should().Equal(2);
        var byCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchHotels("ks3");
        byCode.Data.Should().BeEmpty("khách sạn Ngừng sử dụng không tìm ra được");
    }

    /// <summary>Khách sạn của vai trò đã Ngừng sử dụng vẫn thấy chính nó trong danh sách chọn (để đổi về) nhưng không thấy khách sạn Ngừng sử dụng khác.</summary>
    [Fact]
    public async Task SearchHotels_VaiTroOKhachSanNgung_VanThayChinhNo()
    {
        _rig.Execute("UPDATE Hotel SET Status = 0 WHERE Id = 1");

        var one = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchHotels(null);
        one.Data!.Select(x => (x.Id, x.IsCurrent)).Should().Equal([(1, true), (2, false)]);
    }

    /// <summary>Vi phạm phạm vi vẫn được ghi nhận khi dịch vụ đọc nhóm của khách sạn khác THEO ID dù đang ở màn đọc chéo (không có đường «xem chi tiết» chéo): GetById của nhóm khách sạn 2 từ khách sạn 1 ⇒ 403 dù khách sạn 2 xem được ở danh sách.</summary>
    [Fact]
    public async Task DocChoDuocDanhSach_NhungGetByIdNhomKhachSanKhac_VanLa403()
    {
        var b = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B1", "Nhom B1");

        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        var list = await request.Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2 });
        list.Data.Should().ContainSingle(x => x.Id == b);

        var detail = await request.Service.GetById(b);
        detail.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc chéo chỉ ở danh sách / chip; hàm THEO ID vẫn 403 (A-84 mục 5)");
    }
}
