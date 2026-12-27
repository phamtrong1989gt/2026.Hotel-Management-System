using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Hành vi F-10-06 «Tham số kiểm soát ca» (R-10-06-3…22): mặc định không tạo dòng, kiểm sáu giá trị, ExpectedUpdatedDate chống ghi đè, y nguyên không nhật ký, RequestId.</summary>
public sealed class ShiftSettingTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static SaveShiftSettingCommand Save(DateTime? expected = null, string requestId = "s1", decimal? threshold = 100_000m, int? recount = 2, bool shared = false, int? hours = 12) => new()
    {
        DifferenceThreshold = threshold, MaxRecountCount = recount, SharedCashDrawer = shared, MaxShiftHours = hours, ExpectedUpdatedDate = expected, RequestId = requestId,
    };

    [Fact]
    public async Task Doc_ChuaCoDong_MacDinh_KhongTaoDong()
    {
        var response = await _rig.Request().Service.GetSetting();

        response.Data.HasRow.Should().BeFalse();
        (response.Data.DifferenceThreshold, response.Data.PayoutApprovalLimit, response.Data.MaxRecountCount, response.Data.MaxShiftHours).Should().Be((null, null, null, null));
        (response.Data.SharedCashDrawer, response.Data.UpdatedDate).Should().Be((true, null), "chưa có dòng ⇒ két chung MẶC ĐỊNH BẬT (decisions #49)");
        _rig.Settings().Should().Be(0);
    }

    [Fact]
    public async Task Luu_LanDau_TaoDongUpdatedDateBangCreatedDate_NhatKyMotDongMoiTruong()
    {
        var request = _rig.Request();

        var response = await request.Service.SaveSetting(Save());

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Changed.Should().BeTrue();
        response.Data.Setting!.UpdatedDate.Should().NotBeNull();
        _rig.Base.Rows("SELECT HotelId, CAST(DifferenceThreshold AS REAL), MaxRecountCount, SharedCashDrawer, MaxShiftHours, CreatedDate = UpdatedDate, UpdatedUser IS NULL FROM \"ShiftSetting\"")
            .Should().Equal("1|100000|2|0|12|1|1");
        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().BeEquivalentTo(
            "Ngưỡng chênh lệch: (trống) → 100.000", "Số lần đếm lại tối đa: (trống) → 2", "Dùng chung két: Bật → Tắt", "Số giờ tối đa của ca: (trống) → 12");
    }

    [Fact]
    public async Task Luu_LanDau_GiuKetChungMacDinh_KhongSinhDongKetChung()
    {
        (await _rig.Request().Service.SaveSetting(Save(shared: true))).Status.Should().BeTrue();

        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().BeEquivalentTo(
            new[] { "Ngưỡng chênh lệch: (trống) → 100.000", "Số lần đếm lại tối đa: (trống) → 2", "Số giờ tối đa của ca: (trống) → 12" }, "không đổi công tắc két chung thì không ghi dòng két chung");
    }

    [Fact]
    public async Task Luu_LanDau_GiuNguyenMacDinh_MotDongTaoCauHinh()
    {
        (await _rig.Request().Service.SaveSetting(Save(threshold: null, recount: null, hours: null, shared: true))).Status.Should().BeTrue();

        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().Equal(ShiftChangeLog.CreatedWithDefaults);
    }

    [Fact]
    public async Task Luu_YNguyen_ThanhCong_KhongNhatKy_KhongDoiUpdatedDate()
    {
        var first = await _rig.Request().Service.SaveSetting(Save());
        var logs = _rig.Logs();

        var same = await _rig.Request().Service.SaveSetting(Save(first.Data.Setting!.UpdatedDate, "s2"));

        same.Status.Should().BeTrue();
        same.Data.Changed.Should().BeFalse();
        _rig.Logs().Should().Be(logs);
        _rig.Base.Rows("SELECT UpdatedUser IS NULL FROM \"ShiftSetting\"").Should().Equal("1");
    }

    [Fact]
    public async Task Luu_DoiGiaTri_GhiMotDongMoiTruongDoi_VaDoiUpdatedDateUpdatedUser()
    {
        var first = await _rig.Request().Service.SaveSetting(Save());

        var changed = await _rig.Request(ShiftRig.Manager).Service.SaveSetting(Save(first.Data.Setting!.UpdatedDate, "s2", threshold: 200_000m, shared: true));

        changed.Data.Changed.Should().BeTrue();
        _rig.Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id DESC LIMIT 2").Should().BeEquivalentTo("Ngưỡng chênh lệch: 100.000 → 200.000", "Dùng chung két: Tắt → Bật");
        _rig.Base.Rows("SELECT UpdatedUser FROM \"ShiftSetting\"").Should().Equal(ShiftRig.Manager.ToString());
        changed.Data.Setting!.UpdatedDate.Should().BeAfter(first.Data.Setting!.UpdatedDate!.Value);
    }

    [Fact]
    public async Task Luu_NguoiKhacDaDoi_ErrState_KhongGhi_ChuaCoDongLucMoNhungNayDaCo_CungErrState()
    {
        var first = await _rig.Request().Service.SaveSetting(Save());

        var stale = await _rig.Request().Service.SaveSetting(Save(first.Data.Setting!.UpdatedDate!.Value.AddSeconds(-5), "s2", threshold: 5m));
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        stale.Message.Should().Be("Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại.");
        _rig.Base.Rows("SELECT CAST(DifferenceThreshold AS REAL) FROM \"ShiftSetting\"").Should().Equal("100000");
        _rig.Base.Rows("SELECT ResultCode, ReasonCode FROM \"CommandRequest\" WHERE RequestId = 's2'").Should().Equal("ERR-STATE|SETTING_CHANGED");

        var noRowAtOpen = await _rig.Request().Service.SaveSetting(Save(null, "s3", threshold: 5m));
        noRowAtOpen.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Settings().Should().Be(1, "không tạo dòng thứ hai (R-10-06-13)");
    }

    [Theory]
    [InlineData("DifferenceThreshold", -1, "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên.")]
    [InlineData("DifferenceThreshold", 10.5, "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên.")]
    [InlineData("PayoutApprovalLimit", -5, "Hạn mức chi phải là số nguyên từ 0 trở lên.")]
    [InlineData("MaxRecountCount", 100, "Số lần đếm lại tối đa phải là số nguyên từ 0 đến 99.")]
    [InlineData("MaxShiftHours", 0, "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168.")]
    [InlineData("MaxShiftHours", 169, "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168.")]
    public async Task Luu_GiaTriSai_LoiTheoO_KhongGhi_KhongLuuRequestId(string field, double value, string message)
    {
        var command = Save(threshold: null, recount: null, hours: null);
        switch (field)
        {
            case "DifferenceThreshold": command.DifferenceThreshold = (decimal)value; break;
            case "PayoutApprovalLimit": command.PayoutApprovalLimit = (decimal)value; break;
            case "MaxRecountCount": command.MaxRecountCount = (int)value; break;
            default: command.MaxShiftHours = (int)value; break;
        }

        var response = await _rig.Request().Service.SaveSetting(command);

        response.Status.Should().BeFalse();
        response.Field.Should().Be(field);
        response.Message.Should().Be(message);
        _rig.Settings().Should().Be(0);
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task Luu_GuiLaiCungRequestId_ErrDup_MotBoNhatKy()
    {
        await _rig.Request().Service.SaveSetting(Save(null, "same"));
        var logs = _rig.Logs();

        var again = await _rig.Request().Service.SaveSetting(Save(null, "same"));

        again.Data.IsDuplicate.Should().BeTrue();
        _rig.Logs().Should().Be(logs);
        _rig.Settings().Should().Be(1);
    }

    [Fact]
    public async Task KhachSanKhac_MoiKhachSanMotBoRieng()
    {
        await _rig.Request().Service.SaveSetting(Save());

        var other = await _rig.Request(ShiftRig.Owner, ShiftRig.Dept2).Service.GetSetting();

        other.Data.HasRow.Should().BeFalse("tham số khách sạn 1 không thấy ở khách sạn 2 (R-10-06-2)");
    }
}
