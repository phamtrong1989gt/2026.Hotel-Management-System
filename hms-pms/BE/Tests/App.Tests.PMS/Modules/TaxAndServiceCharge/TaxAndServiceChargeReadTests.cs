using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Đọc (R-02-13-15): thứ tự mặc định Loại rồi Mức tăng dần, lọc Loại (danh sách) + Trạng thái, cỡ trang 50 / trần 100, cột sắp ngoài danh sách rơi về mặc định, hàng chip trạng thái theo bộ lọc Loại.</summary>
public sealed class TaxAndServiceChargeReadTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static string Show(IEnumerable<App.Modules.PMS.Application.DTO.TaxAndServiceChargeDTO> rows) => string.Join(",", rows.Select(x => $"{(int)x.Type}:{x.Percentage}"));

    [Fact]
    public async Task SearchPaged_MacDinhLoaiRoiMucTang_LocLoaiVaTrangThai_SapTheoCotChoPhep()
    {
        _rig.SeedLevel(1, 1, 7.5m);
        _rig.SeedLevel(1, 0, 10m);
        _rig.SeedLevel(1, 1, 5m, active: false);
        _rig.SeedLevel(1, 0, 8m);
        _rig.SeedLevel(1, 0, 0m);
        _rig.SeedLevel(2, 0, 5m);   // khách sạn khác — không thấy

        var all = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new())).Data!;
        var taxOnly = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { Type = [ETaxServiceChargeType.Tax] })).Data!;
        var bothTypes = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { Type = [ETaxServiceChargeType.Tax, ETaxServiceChargeType.ServiceCharge] })).Data!;
        var active = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { Status = true })).Data!;
        var stopped = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { Status = false })).Data!;
        var byPercentDesc = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { SortBy = "Percentage", SortType = "desc" })).Data!;
        var badSort = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { SortBy = "HotelId", SortType = "desc" })).Data!;

        Show(all).Should().Be("0:0,0:8,0:10,1:5,1:7.5", "mặc định Loại rồi Mức tăng dần (R-02-13-15)");
        Show(taxOnly).Should().Be("0:0,0:8,0:10");
        Show(bothTypes).Should().Be(Show(all), "chọn cả hai Loại = Tất cả");
        Show(active).Should().Be("0:0,0:8,0:10,1:7.5");
        Show(stopped).Should().Be("1:5");
        Show(byPercentDesc).Should().Be("0:10,0:8,1:7.5,1:5,0:0", "sắp theo Mức giảm dần khi người dùng bấm tiêu đề cột");
        Show(badSort).Should().Be(Show(all), "cột sắp ngoài danh sách rơi về mặc định, không báo lỗi");
    }

    [Fact]
    public async Task SearchPaged_CoTrangMacDinh50_Tran100()
    {
        for (var i = 1; i <= 60; i++) _rig.SeedLevel(1, 1, i * 1.5m);   // 1,5 … 90 (phí dịch vụ ≤ 100)

        var first = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new());
        var huge = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { PageSize = 5000 });
        var second = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new TaxAndServiceChargeSearchPagedCommand { PageIndex = 2 });

        first.Data!.Count.Should().Be(50, "mặc định 50 dòng (R-02-13-15)");
        first.Data[0].Percentage.Should().Be(1.5m);
        huge.Data!.Count.Should().Be(60, "5000 bị cắt về 100 — chỉ có 60 dòng");
        second.Data!.Count.Should().Be(10);
    }

    [Fact]
    public async Task Count_ChipTrangThai_TheoBoLocLoai_BoQuaCotChip()
    {
        _rig.SeedLevel(1, 0, 10m);
        _rig.SeedLevel(1, 0, 8m, active: false);
        _rig.SeedLevel(1, 1, 5m);
        _rig.SeedLevel(1, 1, 6m);
        _rig.SeedLevel(1, 1, 7m, active: false);

        var all = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Count(new())).Data!;
        var taxOnly = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Count(new TaxAndServiceChargeCountCommand { Type = [ETaxServiceChargeType.Tax], Status = true })).Data!;   // Status của chính chip bị bỏ qua

        all.Single(c => c.Status is null).Count.Should().Be(5);
        all.Where(c => c.Status is not null).Sum(c => c.Count).Should().Be(5, "Sử dụng + Ngừng = Tất cả");
        taxOnly.Single(c => c.Status is null).Count.Should().Be(2, "chỉ đếm Thuế (2 mức: 1 Sử dụng, 1 Ngừng) dù Status = true được gửi kèm");
    }
}
