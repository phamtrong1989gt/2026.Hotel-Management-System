using App.Modules.PMS.Application.Command;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PTCore.Host.Composition;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>
/// Thân lệnh mang khoá đi qua ĐÚNG cấu hình JSON của MVC ở host (<c>AddAppMvc</c> — Newtonsoft + bộ phân giải của lõi): chuỗi rỗng («Xoá giá trị») phải đến dịch vụ KHÁC <c>null</c> («giữ»), cho cả <c>apiSecret</c> và <c>keys[].value</c> (R-09-04-9).
/// </summary>
public sealed class EInvoiceCommandJsonTests
{
    private static readonly JsonSerializerSettings Settings = new ServiceCollection()
        .AddLogging()
        .AddAppMvc(isDevelopment: false, projectParts: [])
        .BuildServiceProvider()
        .GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.MvcNewtonsoftJsonOptions>>().Value.SerializerSettings;

    private const string Keys = """[{"keyName":"A","value":""},{"keyName":"B","value":null},{"keyName":"C"},{"keyName":"D","value":"x"}]""";

    private static T Read<T>(string json) => JsonConvert.DeserializeObject<T>(json, Settings)!;

    [Fact]
    public void LenhThem_ChuoiRongKhacNull()
    {
        var cleared = Read<CreateEInvoiceProviderCommand>($$"""{"requestId":"r","apiSecret":"","keys":{{Keys}}}""");
        var kept = Read<CreateEInvoiceProviderCommand>("""{"requestId":"r","apiSecret":null,"keys":[]}""");
        var absent = Read<CreateEInvoiceProviderCommand>("""{"requestId":"r"}""");

        cleared.ApiSecret.Should().NotBeNull().And.BeEmpty();
        cleared.Keys!.Select(x => x!.KeyName).Should().Equal("A", "B", "C", "D");
        cleared.Keys!.Select(x => x!.Value).Should().Equal("", null, null, "x");
        kept.ApiSecret.Should().BeNull();
        absent.ApiSecret.Should().BeNull();
    }

    [Fact]
    public void LenhSua_ChuoiRongKhacNull()
    {
        var cleared = Read<EditEInvoiceProviderCommand>($$"""{"id":3,"requestId":"r","apiSecret":"","expectedEffectiveTo":null,"keys":{{Keys}}}""");
        var kept = Read<EditEInvoiceProviderCommand>("""{"id":3,"requestId":"r","apiSecret":null}""");

        cleared.Id.Should().Be(3);
        cleared.ApiSecret.Should().NotBeNull().And.BeEmpty();
        cleared.Keys!.Select(x => x!.Value).Should().Equal("", null, null, "x");
        kept.ApiSecret.Should().BeNull();
    }
}
