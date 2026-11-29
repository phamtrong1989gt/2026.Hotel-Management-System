using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Thiết lập: mặc định khi chưa có dòng, một dòng mỗi khách sạn, miền từng ô, nhật ký, <c>RequestId</c> (R-09-04-27…33, -36).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceSettingTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static EditEInvoiceSettingCommand Command(string requestId) => new()
    {
        MaxLinesPerInvoice = 100, MaxOrdersPerInvoice = 20, LateInvoiceWarnDays = 3, MaxIssueAttempts = 5, RetentionYears = 10, SendBuyerIdToProvider = false, RequestId = requestId,
    };

    [Fact]
    public async Task ChuaCoDong_MacDinh_KhongTuTaoDong()
    {
        var response = await _rig.Request().Service.GetSettingAsync();

        response.Data.IsDefault.Should().BeTrue();
        response.Data.Should().BeEquivalentTo(new { MaxLinesPerInvoice = 100, MaxOrdersPerInvoice = 20, LateInvoiceWarnDays = (int?)3, MaxIssueAttempts = 5, RetentionYears = 10, SendBuyerIdToProvider = false });
        _rig.Rows("EInvoiceSetting").Should().Be(0);
    }

    [Fact]
    public async Task LuuHaiLan_MotDong_NhatKyThaoTacVaODoi_ODeTrongDuocLuuNull()
    {
        var first = await _rig.Request().Service.EditSetting(Command("s1"));
        first.Status.Should().BeTrue(first.Message);
        _rig.Rows("EInvoiceSetting").Should().Be(1);
        _rig.LogLines().Should().Equal("Lưu thiết lập hoá đơn điện tử");

        var command = Command("s2");
        command.LateInvoiceWarnDays = null;
        command.MaxLinesPerInvoice = 500;
        command.SendBuyerIdToProvider = true;
        var second = await _rig.Request().Service.EditSetting(command);

        second.Data.Item!.LateInvoiceWarnDays.Should().BeNull();
        second.Data.Item.IsDefault.Should().BeFalse();
        _rig.Rows("EInvoiceSetting").Should().Be(1);
        _rig.Base.Rows("SELECT HotelId, MaxLinesPerInvoice, COALESCE(LateInvoiceWarnDays, -1), SendBuyerIdToProvider, UpdatedUser FROM \"EInvoiceSetting\"")
            .Should().Equal($"1|500|-1|1|{EInvoiceRig.ActorId}");
        _rig.LogLines().Skip(1).Should().Equal("Lưu thiết lập hoá đơn điện tử", "Số dòng tối đa mỗi hoá đơn: 100 → 500", "Số ngày cảnh báo lập chậm: 3 → (trống)", "Gửi số giấy tờ người mua: Không → Có");
        _rig.Base.Rows("SELECT DISTINCT Object, DepartmentId FROM \"Log\"").Should().Equal($"EInvoiceSetting|{EInvoiceRig.Dept1}");
    }

    [Theory]
    [InlineData(nameof(EditEInvoiceSettingCommand.MaxLinesPerInvoice), 0)]
    [InlineData(nameof(EditEInvoiceSettingCommand.MaxLinesPerInvoice), 501)]
    [InlineData(nameof(EditEInvoiceSettingCommand.MaxOrdersPerInvoice), 101)]
    [InlineData(nameof(EditEInvoiceSettingCommand.LateInvoiceWarnDays), 0)]
    [InlineData(nameof(EditEInvoiceSettingCommand.LateInvoiceWarnDays), 366)]
    [InlineData(nameof(EditEInvoiceSettingCommand.MaxIssueAttempts), 11)]
    [InlineData(nameof(EditEInvoiceSettingCommand.RetentionYears), 0)]
    [InlineData(nameof(EditEInvoiceSettingCommand.RetentionYears), 51)]
    public async Task NgoaiMien_KhongLuu(string field, int value)
    {
        var command = Command("s1");
        typeof(EditEInvoiceSettingCommand).GetProperty(field)!.SetValue(command, (int?)value);

        var response = await _rig.Request().Service.EditSetting(command);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("OUT_OF_RANGE");
        response.Field.Should().Be(field);
        _rig.Rows("EInvoiceSetting").Should().Be(0);
        _rig.Rows("CommandRequest").Should().Be(0);
    }

    [Fact]
    public async Task BienDuoiVaTren_Luu_GuiLaiErrDup_KhachSanKhacRieng()
    {
        var low = Command("s1");
        low.MaxLinesPerInvoice = 1; low.MaxOrdersPerInvoice = 1; low.LateInvoiceWarnDays = 1; low.MaxIssueAttempts = 1; low.RetentionYears = 1;
        (await _rig.Request().Service.EditSetting(low)).Status.Should().BeTrue();
        var high = Command("s2");
        high.MaxLinesPerInvoice = 500; high.MaxOrdersPerInvoice = 100; high.LateInvoiceWarnDays = 365; high.MaxIssueAttempts = 10; high.RetentionYears = 50;
        (await _rig.Request().Service.EditSetting(high)).Status.Should().BeTrue();

        var again = await _rig.Request().Service.EditSetting(high);
        again.Data.ResultCode.Should().Be("ERR-DUP");

        (await _rig.Request(EInvoiceRig.Dept2).Service.GetSettingAsync()).Data.IsDefault.Should().BeTrue("khách sạn khác không thấy thiết lập");
        (await _rig.Request(EInvoiceRig.Dept2).Service.EditSetting(Command("s1"))).Status.Should().BeTrue();
        _rig.Rows("EInvoiceSetting").Should().Be(2);
        _rig.Base.Rows("SELECT MaxLinesPerInvoice FROM \"EInvoiceSetting\" WHERE HotelId = 1").Should().Equal("500");
    }
}
