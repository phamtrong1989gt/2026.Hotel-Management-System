using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.SchemaCheck;

/// <summary>Chốt «CSDL đã đủ script» lúc khởi động (A-237 · K5-5).</summary>
public sealed class SchemaScriptStartupCheckTests
{
    private readonly Mock<ILogger<SchemaScriptStartupCheck>> _logger = new();

    private SchemaScriptStartupCheck Check(string environment, IReadOnlyList<string>? recorded, string? mode = null, Exception? failure = null)
    {
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(x => x.EnvironmentName).Returns(environment);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Pms:SchemaCheck:Mode"] = mode }).Build();
        return new SchemaScriptStartupCheck(_logger.Object, configuration, host.Object, new Mock<IDbContextFactory<HotelLookupDbContext>>().Object)
        {
            ReadRecorded = _ => failure is null ? Task.FromResult(recorded) : Task.FromException<IReadOnlyList<string>?>(failure),
        };
    }

    private void Logged(LogLevel level, Times times)
        => _logger.Verify(x => x.Log(level, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);

    [Fact]
    public void BangKeNhung_GomDungScriptAppLoaiInstallVaSchema_CuaKho()
    {
        var expected = SchemaScriptRules.Parse(File.ReadAllText(Path.Combine(RepoPaths.Sql, "install-order.json")));

        SchemaScriptRules.RequiredScripts().Should().Equal(expected).And.HaveCountGreaterThan(10).And.Contain("2026-11-20_adm-tables-for-app-db.sql").And.NotContain(x => x.Contains("_sso-"));
    }

    [Fact]
    public void Parse_ChiLayDbApp_LoaiInstallHoacSchema()
    {
        const string json = """{"scripts":[{"file":"a","db":"app","use":"install"},{"file":"b","db":"app","use":"schema"},{"file":"c","db":"app","use":"dev"},{"file":"d","db":"sso","use":"schema"}]}""";

        SchemaScriptRules.Parse(json).Should().Equal("a", "b");
    }

    [Fact]
    public void Missing_KhongPhanBietHoaThuong_XepTheoTen()
        => SchemaScriptRules.Missing(["b.sql", "A.sql", "c.sql"], ["a.SQL"]).Should().Equal("b.sql", "c.sql");

    [Theory]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    [InlineData("", true, true)]
    [InlineData("warn", true, false)]
    [InlineData(" Block ", false, true)]
    [InlineData("la", true, true)]
    public void Blocks_KhoaCauHinhThang_KhongKhaiThiTheoMoiTruong(string? mode, bool production, bool expected)
        => SchemaScriptRules.Blocks(mode, production).Should().Be(expected);

    [Fact]
    public async Task Production_Thieu_NemLoi_NeuDuTenTep()
    {
        var all = SchemaScriptRules.RequiredScripts();
        var check = Check("Production", all.Skip(2).ToList());

        var error = (await check.Invoking(x => x.StartAsync(default)).Should().ThrowAsync<InvalidOperationException>()).Which;

        error.Message.Should().Contain(all[0]).And.Contain(all[1]).And.Contain("kiem-thieu-script.sql").And.NotContain(all[2]);
    }

    [Theory]
    [InlineData("Development", null)]
    [InlineData("Production", "Warn")]
    public async Task KhongChan_Thieu_GhiLoiMotDong_RoiChayTiep(string environment, string? mode)
    {
        await Check(environment, [], mode).StartAsync(default);

        Logged(LogLevel.Error, Times.Once());
    }

    [Fact]
    public async Task Production_ThieuBangSo_LaThieuScript_Chan()
        => await Check("Production", null).Invoking(x => x.StartAsync(default)).Should().ThrowAsync<InvalidOperationException>();

    [Fact]
    public async Task Production_KhongDocDuoc_ChiCanhBao()
    {
        await Check("Production", [], failure: new TimeoutException()).StartAsync(default);

        Logged(LogLevel.Warning, Times.Once());
        Logged(LogLevel.Error, Times.Never());
    }

    [Fact]
    public async Task Du_KhongGhiGi()
    {
        await Check("Production", SchemaScriptRules.RequiredScripts()).StartAsync(default);

        _logger.Invocations.Should().BeEmpty();
    }
}
