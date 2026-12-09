using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Zone;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Ô lọc Bản chất CHỌN NHIỀU của Loại dịch vụ (R87, A-140 C4 — review lô 4 M3 «bỏ binder Nature SỐNG»): GET SearchPaged / Count nhận «?nature=0,1» và khoá lặp qua đường bind THẬT của <see cref="ServiceTypeController"/>;
/// bỏ <c>[ModelBinder(CommaSeparatedEnumListBinder)]</c> khỏi <c>ServiceTypeSearchPagedCommand.Nature</c> ⇒ ModelState lỗi ⇒ đỏ. Rồi lọc thật trên CSDL thử.
/// </summary>
public sealed class ServiceTypeQueryBindingTests
{
    /// <summary>SearchPaged: «0,1» và khoá lặp đều thành [Revenue, Payment]; «?nature=1» chỉ Payment; vắng khoá ⇒ [].</summary>
    [Theory]
    [InlineData("?nature=0,1&pageIndex=1&pageSize=20")]
    [InlineData("?nature=0&nature=1&pageIndex=1&pageSize=20")]
    public async Task SearchPaged_Nature_NhanDauPhayVaKhoaLap(string query)
    {
        var (model, state) = await QueryBinding.BindAsync<ServiceTypeController, ServiceTypeSearchPagedCommand>(nameof(ServiceTypeController.SearchPaged), query);
        state.IsValid.Should().BeTrue("«0,1» là danh sách — binder mặc định đọc thành một giá trị sai ⇒ 400");
        model!.Nature.Should().Equal(EServiceTypeNature.Revenue, EServiceTypeNature.Payment);

        var (absent, state2) = await QueryBinding.BindAsync<ServiceTypeController, ServiceTypeSearchPagedCommand>(nameof(ServiceTypeController.SearchPaged), "?pageIndex=1");
        state2.IsValid.Should().BeTrue();
        absent!.Nature.Should().BeEmpty();
    }

    /// <summary>Count dùng CÙNG bộ lọc: «?nature=0,1» buộc được và đếm cả hai bản chất; «?nature=1» buộc được và chỉ đếm Thanh toán; SearchPaged lọc đúng.</summary>
    [Fact]
    public async Task Count_Nature_DauPhay_BuocVaDemDung()
    {
        var (both, state) = await QueryBinding.BindAsync<ServiceTypeController, ServiceTypeCountCommand>(nameof(ServiceTypeController.Count), "?nature=0,1");
        state.IsValid.Should().BeTrue();
        both!.Nature.Should().Equal(EServiceTypeNature.Revenue, EServiceTypeNature.Payment);
        var (paymentOnly, state2) = await QueryBinding.BindAsync<ServiceTypeController, ServiceTypeCountCommand>(nameof(ServiceTypeController.Count), "?nature=1");
        state2.IsValid.Should().BeTrue();

        using var rig = new ServiceTypeRig();
        using (var setup = rig.As(ServiceTypeRig.Dept1))
        {
            await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu 1"));
            await setup.CreateAsync(ServiceTypeRequest.Payment("TT01", "Thanh toan 1"));
        }

        using var read = rig.As(ServiceTypeRig.Dept1);
        (await read.Service.Count(both)).Data!.Single(x => x.Status == null).Count.Should().Be(2);
        (await read.Service.Count(paymentOnly!)).Data!.Single(x => x.Status == null).Count.Should().Be(1);

        var (search, _) = await QueryBinding.BindAsync<ServiceTypeController, ServiceTypeSearchPagedCommand>(nameof(ServiceTypeController.SearchPaged), "?nature=1&pageIndex=1&pageSize=20");
        (await read.Service.SearchPagedAsync(search!)).Data!.Select(x => x.Code).Should().Equal("TT01");
    }
}
