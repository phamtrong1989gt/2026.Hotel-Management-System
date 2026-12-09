using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Tests.PMS.Modules.Zone;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Ô lọc Đơn vị tính CHỌN NHIỀU của Sản phẩm (A-131 / A-140 C4, review danh mục đợt 2 — 2026-12-03): GET SearchPaged nhận «?unitIds=1,2» và khoá lặp qua đường bind THẬT của <see cref="ProductController"/>;
/// bỏ <c>[ModelBinder(CommaSeparatedIntListBinder)]</c> khỏi <c>ProductSearchPagedCommand.UnitIds</c> ⇒ ModelState lỗi ⇒ đỏ.
/// </summary>
public sealed class ProductQueryBindingTests
{
    /// <summary>«1,2» và khoá lặp đều thành [1, 2]; vắng khoá ⇒ [].</summary>
    /// <param name="query">Chuỗi truy vấn giao diện gửi.</param>
    [Theory]
    [InlineData("?unitIds=1,2&pageIndex=1&pageSize=20")]
    [InlineData("?unitIds=1&unitIds=2&pageIndex=1&pageSize=20")]
    public async Task SearchPaged_UnitIds_NhanDauPhayVaKhoaLap(string query)
    {
        var (model, state) = await QueryBinding.BindAsync<ProductController, ProductSearchPagedCommand>(nameof(ProductController.SearchPaged), query);
        state.IsValid.Should().BeTrue("«1,2» là danh sách — binder mặc định đọc thành một giá trị sai ⇒ 400");
        model!.UnitIds.Should().Equal(1, 2);

        var (absent, state2) = await QueryBinding.BindAsync<ProductController, ProductSearchPagedCommand>(nameof(ProductController.SearchPaged), "?pageIndex=1");
        state2.IsValid.Should().BeTrue();
        absent!.UnitIds.Should().BeEmpty();
    }
}
