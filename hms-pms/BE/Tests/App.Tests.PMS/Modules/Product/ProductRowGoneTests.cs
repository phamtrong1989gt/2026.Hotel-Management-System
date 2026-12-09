using App.Modules.PMS.Application.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Review lại đợt 2 — Lô 1 (dev chốt theo đề xuất reviewer 2026-12-03, A-143): sản phẩm bị người khác XOÁ chen vào đầu giao dịch ghi của Sửa / Đổi giá / Xoá ⇒ bản nạp lại TRONG giao dịch không thấy hàng
/// ⇒ «Dữ liệu không tồn tại» (không ERR-STATE, không lỗi hệ thống, không ghi gì).
/// </summary>
public sealed class ProductRowGoneTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Sửa / Đổi giá / Xoá: DELETE chen vào đầu giao dịch ⇒ NotFound; không còn dòng nào của sản phẩm (kể cả liên kết dịch vụ không bị ghi lại), không có log mức Lỗi.</summary>
    /// <param name="action">0 = Sửa, 1 = Đổi giá, 2 = Xoá.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task HangBiXoaChen_KhongTonTai(int action)
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var opened = (await _rig.Request(ProductServiceRig.Dept1).Service.GetById(product.Id)).Data!;
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"Product\" WHERE Id = {product.Id}");

        var request = _rig.Request(ProductServiceRig.Dept1);
        APIResponse<ProductDTO> response;
        switch (action)
        {
            case 0:
                var edit = ProductServiceRig.EditOf(opened);
                edit.Name = "Bia moi";
                response = await request.Service.Edit(edit);
                break;
            case 1:
                response = await request.Service.EditPricing(ProductServiceRig.PricingOf(opened, 30000, 20000, false));
                break;
            default:
                response = await request.Service.Delete(product.Id);
                break;
        }

        (response.Status, response.Message).Should().Be((false, ResponseMessages.NotFound), request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"Product\"").Should().Be(0);
        request.ServiceLog.Entries.Should().NotContain(e => e.Level >= LogLevel.Error, "hàng mất là xung đột đồng thời, không phải lỗi hệ thống");
    }
}
