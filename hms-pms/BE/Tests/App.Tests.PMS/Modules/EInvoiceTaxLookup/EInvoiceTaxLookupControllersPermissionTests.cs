using System.Reflection;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.EInvoiceTaxLookup;

/// <summary>Bảng quyền của <c>EInvoiceTaxLookupController</c> (#41): quyền cấu hình RIÊNG (Index / Create / Edit / Delete / Test). Tra cứu khi lập hoá đơn nằm ở bảng của <c>EInvoiceController</c> (CreateDraft).</summary>
public sealed class EInvoiceTaxLookupControllersPermissionTests
{
    [Fact]
    public void BangQuyen_EInvoiceTaxLookup() => ControllerPermissionMap.AssertMatches(typeof(EInvoiceTaxLookupController), new()
    {
        ["GetList"] = "Index",
        ["GetById"] = "Index",
        ["Create"] = "Create",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["Test"] = "Test",
    });

    /// <summary>Gọi thử là cuộc gọi RA NGOÀI do người dùng khởi động ⇒ chính sách khung <c>send-test</c> (10 lần / phút / IP). Gỡ thuộc tính ⇒ test đỏ.</summary>
    [Fact]
    public void GoiThu_GanChinhSachGioiHanKhung_SendTest()
        => Assert.Equal("send-test", typeof(EInvoiceTaxLookupController).GetMethod("Test")!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);

    /// <summary>Mọi endpoint còn lại của cấu hình KHÔNG ép thêm chính sách riêng (chỉ Test gọi ra ngoài).</summary>
    [Fact]
    public void ChiGoiThuCoGioiHanRieng_CacEndpointCauHinhKhacKhong()
        => Assert.All(typeof(EInvoiceTaxLookupController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => x.Name != "Test"),
            x => Assert.Null(x.GetCustomAttribute<EnableRateLimitingAttribute>()));
}
