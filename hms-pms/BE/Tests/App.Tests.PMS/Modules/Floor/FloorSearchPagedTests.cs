using App.Modules.PMS.Application.Command;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (e) PHÂN TRANG + SẮP XẾP + LỌC của SearchPaged (R-02-03-18; model.yaml <c>listStandard.pageSize</c> 50 / 100): cỡ trang mặc định 50 khi client không gửi (≤ 0), tối đa 100 khi gửi lớn hơn (qua <c>ListStandard.ClampPageSize</c> của lõi), giữ nguyên khi hợp lệ; thứ tự mặc định Thứ tự tăng dần rồi Mã;
/// <c>SortType</c> KHÔNG phân biệt hoa thường («ASC» = «asc»); cột sắp ngoài danh sách cho phép rơi về thứ tự mặc định; lọc theo Khu vực (chọn MỘT), Mã, Tên; mỗi dòng mang <c>ZoneId</c> + <c>ZoneName</c>. Dùng <c>ResponseService</c> THẬT của lõi + repository có phạm vi trên SQLite — chỉ khách sạn của vai trò vào tổng số dòng.
/// </summary>
public sealed class FloorSearchPagedTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Nạp 105 tầng khách sạn 1 (Thứ tự = số thứ tự) + 3 của khách sạn 2: cỡ trang 0 / âm ⇒ 50, 500 ⇒ 100, 20 ⇒ 20, Tổng = 105 (không tính khách sạn 2); thứ tự mặc định Thứ tự rồi Mã; SortType «ASC» / «Desc» không phân biệt hoa thường;
    /// cột lạ (<c>HotelId</c>) ⇒ mặc định; chuỗi nhiều cột chỉ lấy cột đầu hợp lệ.
    /// </summary>
    [Fact]
    public async Task SearchPaged_KepCoTrang50Va100_SortTypeKhongPhanBietHoaThuong_CotLaRoiVeMacDinh()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(2, "KV-B", "Khu B");
        _rig.SeedFloors(hotelId: 1, zoneId: zoneA, count: 105);
        _rig.SeedFloors(hotelId: 2, zoneId: zoneB, count: 3);

        var def = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new());
        def.Data!.Should().HaveCount(50, "không gửi cỡ trang ⇒ mặc định 50 (khung mặc định 20)");
        def.Total.Should().Be(105, "tổng chỉ tính khách sạn của vai trò");
        def.Data.Select(x => x.Code).Should().Equal(Enumerable.Range(1, 50).Select(i => $"T{i:D3}"), "thứ tự mặc định: Thứ tự tăng dần rồi Mã");
        def.Data.Should().OnlyContain(x => x.ZoneId == zoneA && x.ZoneName == "Khu A", "mỗi dòng mang ZoneId + tên khu vực phẳng");

        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = -3 })).Data!.Should().HaveCount(50, "cỡ trang âm ⇒ mặc định 50");
        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = 500 })).Data!.Should().HaveCount(100, "vượt trần ⇒ kẹp về 100 (khung cho tới 1000)");
        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = 20 })).Data!.Should().HaveCount(20, "cỡ trang hợp lệ giữ nguyên");

        var upper = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Code", SortType = "ASC", PageSize = 5 });
        upper.Data!.Select(x => x.Code).Should().Equal("T001", "T002", "T003", "T004", "T005");   // «ASC» vẫn là tăng dần (bản cũ so sánh phân biệt hoa thường ⇒ giảm dần)
        var desc = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Code", SortType = "Desc", PageSize = 3 });
        desc.Data!.Select(x => x.Code).Should().Equal("T105", "T104", "T103");
        var byOrder = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Order", SortType = "desc", PageSize = 2 });
        byOrder.Data!.Select(x => x.Order).Should().Equal(105, 104);
        var multi = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Code,Name", SortType = "desc", PageSize = 2 });
        multi.Data!.Select(x => x.Code).Should().Equal(["T105", "T104"], "chuỗi nhiều cột chỉ lấy cột đầu hợp lệ");

        var unknown = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "HotelId", SortType = "desc", PageSize = 2 });
        unknown.Data!.Select(x => x.Code).Should().Equal(["T001", "T002"], "cột sắp ngoài danh sách cho phép rơi về thứ tự mặc định, không báo lỗi");
    }

    /// <summary>
    /// Lọc theo Khu vực (chọn MỘT) / Mã / Tên / Trạng thái và tổ hợp; thứ tự mặc định Thứ tự rồi Mã trộn lẫn các khu vực (KHÔNG nhóm theo khu vực); tên khu vực gắn đúng từng dòng bằng MỘT truy vấn khu vực; tầng khách sạn khác cùng Mã không vào.
    /// «Số chip = số dòng lưới»: với MỖI bộ lọc chip «Tất cả» / «Sử dụng» / «Không sử dụng» của <c>Count</c> bằng đúng <c>Total</c> của <c>SearchPaged</c> không lọc / lọc Status = true / false; <c>Count</c> bỏ qua cột chip (<c>Status</c>) và phân trang.
    /// </summary>
    [Fact]
    public async Task SearchPaged_LocTheoKhuVucMaTen_TenKhuVucDungTungDong_ChipBangTotalCuaLuoi()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(1, "KV-B", "Khu B");
        var zoneC = _rig.SeedZone(2, "KV-C", "Khu C");
        var a1 = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "A01", "Tang A1", order: 2);
        var a2 = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "A02", "Tang A2", order: 5);
        await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneB, "B01", "Tang B1", order: 1);
        var b2 = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneB, "B02", "Tang A2", order: 5);   // cùng Tên với A02 nhưng KHÁC khu vực ⇒ được
        await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneC, "A01", "Tang A1", order: 1);           // khách sạn khác — không tính
        _rig.Execute($"UPDATE \"Floor\" SET Status = 0 WHERE Id IN ({a2}, {b2})");                        // ngừng sử dụng: A02, B02

        var all = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new());
        all.Data!.Select(x => (x.Code, x.ZoneName)).Should().Equal([("B01", "Khu B"), ("A01", "Khu A"), ("A02", "Khu A"), ("B02", "Khu B")], "Thứ tự rồi Mã, trộn các khu vực; mỗi dòng đúng tên khu vực");
        all.Data!.Single(x => x.Id == a1).ZoneId.Should().Be(zoneA);

        var byZone = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new() { ZoneId = zoneB });
        byZone.Data!.Select(x => x.Code).Should().Equal("B01", "B02");

        (string Code, string Name, int? Zone, int All, int On, int Off)[] cases =
        [
            ("", "", null, 4, 2, 2),        // không lọc
            ("", "", zoneA, 2, 1, 1),       // Khu vực A
            ("", "", zoneB, 2, 1, 1),       // Khu vực B
            ("A0", "", null, 2, 1, 1),      // Mã chứa «A0»
            ("", "A2", null, 2, 0, 2),      // Tên chứa «A2»: A02 và B02 đều ngừng
            ("A0", "A2", zoneA, 1, 0, 1),   // tổ hợp khu vực + Mã + Tên
            ("ZZZ", "", null, 0, 0, 0),     // không khớp ⇒ cả ba chip 0
        ];
        foreach (var (code, name, zone, allCount, on, off) in cases)
        {
            var service = _rig.Request(FloorServiceRig.Dept1).Service;
            var chips = (await service.Count(new FloorCountCommand { Code = code, Name = name, ZoneId = zone, Status = true, PageSize = 1 })).Data!;   // Status + PageSize bị Count bỏ qua
            var label = $"bộ lọc Mã «{code}» · Tên «{name}» · Khu vực {zone}";
            chips.Select(c => c.Status).Should().Equal(new EFlagStatus?[] { null, EFlagStatus.On, EFlagStatus.Off }, label);

            var gridAll = (int)((await service.SearchPagedAsync(new FloorSearchPagedCommand { Code = code, Name = name, ZoneId = zone })).Total ?? -1);
            var gridOn = (int)((await service.SearchPagedAsync(new FloorSearchPagedCommand { Code = code, Name = name, ZoneId = zone, Status = true })).Total ?? -1);
            var gridOff = (int)((await service.SearchPagedAsync(new FloorSearchPagedCommand { Code = code, Name = name, ZoneId = zone, Status = false })).Total ?? -1);
            chips.Select(c => c.Count).Should().Equal(new[] { gridAll, gridOn, gridOff }, $"số chip = số dòng lưới — {label}");
            (gridAll, gridOn, gridOff).Should().Be((allCount, on, off), $"giá trị kỳ vọng thật — {label}");
        }
    }
}
