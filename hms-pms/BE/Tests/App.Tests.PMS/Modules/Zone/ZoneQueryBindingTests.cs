using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Ô lọc Loại CHỌN NHIỀU của Khu vực (R87, A-140 C4): GET SearchPaged / Count nhận «?type=0,1» (dạng FE gửi) và khoá lặp «?type=0&amp;type=1» qua đường bind THẬT của <see cref="ZoneController"/>;
/// bỏ <c>[ModelBinder(CommaSeparatedEnumListBinder)]</c> khỏi <c>ZoneSearchPagedCommand.Type</c> ⇒ ModelState lỗi ⇒ đỏ. Rồi lọc thật trên CSDL thử: chỉ khu vực Loại 0 / 1.
/// </summary>
public sealed class ZoneQueryBindingTests
{
    /// <summary>SearchPaged: «0,1» và khoá lặp đều thành [Hotel, Kitchen]; vắng khoá ⇒ [] (không lọc).</summary>
    [Theory]
    [InlineData("?type=0,1&pageIndex=1&pageSize=20")]
    [InlineData("?type=0&type=1&pageIndex=1&pageSize=20")]
    public async Task SearchPaged_Type_NhanDauPhayVaKhoaLap(string query)
    {
        var (model, state) = await QueryBinding.BindAsync<ZoneController, ZoneSearchPagedCommand>(nameof(ZoneController.SearchPaged), query);
        state.IsValid.Should().BeTrue("«0,1» là danh sách — binder mặc định đọc thành một giá trị sai ⇒ 400");
        model!.Type.Should().Equal(EZoneType.Hotel, EZoneType.Kitchen);

        var (absent, state2) = await QueryBinding.BindAsync<ZoneController, ZoneSearchPagedCommand>(nameof(ZoneController.SearchPaged), "?pageIndex=1");
        state2.IsValid.Should().BeTrue();
        absent!.Type.Should().BeEmpty();
    }

    /// <summary>Count (thẻ đếm) dùng CÙNG bộ lọc: «?type=0,1» buộc được và đếm đúng số khu vực Loại 0 / 1 trên CSDL thử.</summary>
    [Fact]
    public async Task Count_Type_DauPhay_BuocVaDemDung()
    {
        var (model, state) = await QueryBinding.BindAsync<ZoneController, ZoneCountCommand>(nameof(ZoneController.Count), "?type=0,1");
        state.IsValid.Should().BeTrue();
        model!.Type.Should().Equal(EZoneType.Hotel, EZoneType.Kitchen);

        using var rig = new ZoneServiceRig();
        await rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", type: EZoneType.Hotel);
        await rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", type: EZoneType.Kitchen);
        await rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV03", type: EZoneType.SPA);

        var counts = await rig.Request(ZoneServiceRig.Dept1).Service.Count(model);
        counts.Data!.Single(x => x.Status == null).Count.Should().Be(2, "chip «Tất cả» chỉ đếm khu vực Loại 0 / 1 (KV03 là SPA)");

        var (search, _) = await QueryBinding.BindAsync<ZoneController, ZoneSearchPagedCommand>(nameof(ZoneController.SearchPaged), "?type=0,1&pageIndex=1&pageSize=20");
        var page = await rig.Request(ZoneServiceRig.Dept1).Service.SearchPagedAsync(search!);
        page.Data!.Select(x => x.Code).Should().BeEquivalentTo(["KV01", "KV02"]);
    }
}
