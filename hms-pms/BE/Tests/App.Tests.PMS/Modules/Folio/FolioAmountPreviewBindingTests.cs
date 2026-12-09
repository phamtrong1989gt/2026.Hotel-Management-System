using System.Globalization;
using App.Modules.PMS.Application.Command;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Ràng buộc query GET AmountPreview (A-131 mục 1 «có test bind»): FE gửi dòng sản phẩm dạng chỉ số <c>products[0].productId</c> (folio.amount.util.ts → amountQueryParams) — đi QUA bộ ràng buộc MVC thật
/// (ModelBinderFactory của AddMvcCore, nguồn Query, văn hoá bất biến) để chắc máy chủ nhận đủ danh sách sản phẩm và số thập phân «1.5». Không có List&lt;int&gt; ⇒ không cần binder dấu phẩy.
/// </summary>
public sealed class FolioAmountPreviewBindingTests
{
    [Fact]
    public async Task QueryGet_SanPhamTheoChiSo_SoThapPhan_NhanDu()
    {
        var query = await BindAsync(new Dictionary<string, StringValues>
        {
            ["kind"] = "0", ["serviceId"] = "5", ["transactionId"] = "42", ["quantity"] = "1.5", ["discountRate"] = "12.5",
            ["products[0].productId"] = "7", ["products[0].quantity"] = "1.5", ["products[1].productId"] = "8", ["products[1].quantity"] = "2", ["products[1].price"] = "9000",
        });

        (query.Kind, query.ServiceId, query.TransactionId, query.Quantity, query.DiscountRate).Should().Be(((byte)0, 5, 42, 1.5m, 12.5m));
        query.Products.Should().HaveCount(2);
        (query.Products![0].ProductId, query.Products[0].Quantity, query.Products[0].Price).Should().Be((7, 1.5m, (decimal?)null));
        (query.Products[1].ProductId, query.Products[1].Quantity, query.Products[1].Price).Should().Be((8, 2m, 9000m));
    }

    [Fact]
    public async Task QueryGet_GiamPhanTram_KhongSanPham_DanhSachTrong()
    {
        var query = await BindAsync(new Dictionary<string, StringValues>
        {
            ["kind"] = "2", ["serviceId"] = "3", ["percent"] = "10", ["reservationId"] = "9", ["page"] = "2", ["bindingCode"] = "COMPENSATION",
        });

        (query.Kind, query.Percent, query.ReservationId, query.Page, query.FolioReservationRoomId, query.BindingCode).Should().Be(((byte)2, 10m, 9, 2, (int?)null, "COMPENSATION"));
        (query.Products ?? []).Should().BeEmpty();
    }

    private static async Task<FolioAmountPreviewQuery> BindAsync(Dictionary<string, StringValues> values)
    {
        var services = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();
        var metadata = services.GetRequiredService<IModelMetadataProvider>().GetMetadataForType(typeof(FolioAmountPreviewQuery));
        var bindingInfo = new BindingInfo { BindingSource = BindingSource.Query };
        var binder = services.GetRequiredService<IModelBinderFactory>().CreateBinder(new ModelBinderFactoryContext { Metadata = metadata, BindingInfo = bindingInfo });
        var action = new ActionContext(new DefaultHttpContext { RequestServices = services }, new RouteData(), new ActionDescriptor());
        var provider = new QueryStringValueProvider(BindingSource.Query, new QueryCollection(new Dictionary<string, StringValues>(values, StringComparer.OrdinalIgnoreCase)), CultureInfo.InvariantCulture);   // khoá query của yêu cầu thật không phân biệt hoa thường (FE gửi camelCase)
        var context = DefaultModelBindingContext.CreateBindingContext(action, provider, metadata, bindingInfo, string.Empty);

        await binder.BindModelAsync(context);

        context.Result.IsModelSet.Should().BeTrue();
        return (FolioAmountPreviewQuery)context.Result.Model!;
    }
}
