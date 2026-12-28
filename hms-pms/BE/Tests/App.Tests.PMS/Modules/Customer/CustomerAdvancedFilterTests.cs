using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// A-243: danh sách khách đọc bằng POST, nhưng lõi CHỈ nhận «Bộ lọc nâng cao» ở lệnh GET ⇒ hai action GET riêng. Mọi ca đi qua ĐÚNG chốt chặn của lõi (<see cref="SearchFilterActionFilter"/>) như khi chạy thật —
/// gọi thẳng dịch vụ thì không thấy lỗi 400. Đột biến bắt được: bỏ hai action GET, bỏ chốt ô mang số giấy tờ, khai lại số giấy tờ làm trường của bộ lọc nâng cao.
/// </summary>
public sealed class CustomerAdvancedFilterTests : IDisposable
{
    private const string PhoneEmpty = """{"op":"and","items":[{"field":"phone","operator":"empty"}]}""";
    private const string Card = "079123456789";

    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Chạy một action của controller qua chốt chặn bộ lọc của lõi.</summary>
    /// <param name="verb">Động từ HTTP.</param>
    /// <param name="action">Tên action.</param>
    /// <param name="command">Lệnh tìm đã bind.</param>
    /// <param name="call">Lời gọi action.</param>
    /// <returns>Kết quả sau chốt chặn.</returns>
    private async Task<IActionResult?> RunAsync<T>(string verb, string action, CustomerSearchPagedCommand command, Func<CustomerController, Task<T>> call)
    {
        var controller = new CustomerController(_rig.Request(CustomerServiceRig.Dept1).Service, null!, null!);
        var context = new ActionContext(new DefaultHttpContext { Request = { Method = verb } }, new RouteData(), new ControllerActionDescriptor { ActionName = action });
        var executing = new ActionExecutingContext(context, [], new Dictionary<string, object?> { ["model"] = command }, controller);
        var executed = new ActionExecutedContext(context, [], controller);
        await new SearchFilterActionFilter().OnActionExecutionAsync(executing, async () =>
        {
            executed.Result = new OkObjectResult(await call(controller));
            return executed;
        });
        return executing.Result ?? executed.Result;
    }

    private async Task SeedAsync()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card, phone: "0901000111"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguoi Hai"));
    }

    [Fact]
    public async Task DuongGet_CoBoLocNangCao_TraDungDong_VaDungSoDem()
    {
        await SeedAsync();
        var search = new CustomerSearchPagedCommand { PageIndex = 1, Filter = PhoneEmpty, FilterMeta = true };
        var list = await RunAsync("GET", nameof(CustomerController.AdvancedSearchPaged), search, c => c.AdvancedSearchPaged(search, default));
        list.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<APIResponse<List<CustomerDTO>>>().Which.Data!.Select(x => x.FullName).Should().Equal("Nguoi Hai");

        var count = new CustomerCountCommand { Filter = PhoneEmpty };
        var chips = await RunAsync("GET", nameof(CustomerController.AdvancedCount), count, c => c.AdvancedCount(count, default));
        chips.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<APIResponse<List<CustomerGuestClassCountDTO>>>().Which.Data!.First().Count.Should().Be(1);
    }

    [Fact]
    public async Task DuongPost_CoBoLocNangCao_BiLoiTuChoi_NenGiaoDienPhaiDungDuongGet()
    {
        await SeedAsync();
        var search = new CustomerSearchPagedCommand { PageIndex = 1, Filter = PhoneEmpty };
        (await RunAsync("POST", nameof(CustomerController.SearchPaged), search, c => c.SearchPaged(search, default))).Should().BeOfType<BadRequestObjectResult>("lõi mở bộ lọc cho POST rồi thì gỡ hai action GET");

        var plain = new CustomerSearchPagedCommand { PageIndex = 1, FilterMeta = true, CardKeyword = Card };
        (await RunAsync("POST", nameof(CustomerController.SearchPaged), plain, c => c.SearchPaged(plain, default))).Should().BeOfType<OkObjectResult>("không có bộ lọc nâng cao thì POST chạy bình thường, kể cả lượt hỏi trường lọc");
    }

    [Theory]
    [InlineData(Card, null)]
    [InlineData(null, Card)]
    public async Task DuongGet_KemOMangSoGiayTo_TuChoi_KhongTraDong(string? card, string? keyword)
    {
        await SeedAsync();
        foreach (var filter in new[] { PhoneEmpty, null })
        {
            var controller = new CustomerController(_rig.Request(CustomerServiceRig.Dept1).Service, null!, null!);
            var list = await controller.AdvancedSearchPaged(new CustomerSearchPagedCommand { CardKeyword = card, Keyword = keyword, Filter = filter }, default);
            (list.Status, list.Message).Should().Be((false, CustomerListFilter.AdvancedWithCardMessage));
            list.Data.Should().BeNullOrEmpty();
            var count = await controller.AdvancedCount(new CustomerCountCommand { CardKeyword = card, Keyword = keyword, Filter = filter }, default);
            (count.Status, count.Message).Should().Be((false, CustomerListFilter.AdvancedWithCardMessage));
            count.Data.Should().BeNullOrEmpty();
        }
    }

    /// <summary>Bộ lọc nâng cao nằm trên địa chỉ và so được từng đoạn số ⇒ số giấy tờ không phải trường của nó (đóng cả đường dò số khi thiếu quyền Detail — A-237).</summary>
    [Fact]
    public async Task SoGiayTo_KhongPhaiTruongCuaBoLocNangCao_400()
    {
        await SeedAsync();
        var search = new CustomerSearchPagedCommand { PageIndex = 1, Filter = """{"op":"and","items":[{"field":"identificationCard","operator":"startsWith","value":"0791"}]}""" };
        (await RunAsync("GET", nameof(CustomerController.AdvancedSearchPaged), search, c => c.AdvancedSearchPaged(search, default))).Should().BeOfType<BadRequestObjectResult>();
        search.SearchState().Error.Should().NotBeNull();
    }
}
