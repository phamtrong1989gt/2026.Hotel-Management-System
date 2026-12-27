using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Sao chép giá: trạng thái ô theo thứ tự, làm tròn, mã băm xem trước, ghi một giao dịch, một EV-22 (R-04-01-29…38, 45).</summary>
public sealed class TicketPriceForDayCopyTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private readonly int _source;
    private readonly int _target;
    private readonly int _room;
    private static readonly DateTime S0 = new(2026, 11, 1);

    public TicketPriceForDayCopyTests()
    {
        _source = _rig.SeedGroup("Khách lẻ");
        _target = _rig.SeedGroup("Công ty");
        _room = _rig.SeedRoomType("DLX");
    }

    public void Dispose() => _rig.Dispose();

    private T Fill<T>(T command, int days = 3, EDayPriceAdjustMode mode = EDayPriceAdjustMode.Keep, decimal? value = null,
        EDayPriceAdjustDirection direction = EDayPriceAdjustDirection.Add, EDayPriceOverwriteMode overwrite = EDayPriceOverwriteMode.SkipExisting)
        where T : CopyDayPriceCommand
    {
        command.SourcePartnerGroupId = _source;
        command.TargetPartnerGroupId = _target;
        command.SourceFromDate = S0;
        command.SourceToDate = S0.AddDays(days - 1);
        command.TargetFromDate = S0;
        command.RoomTypeIds = [_room];
        command.AdjustMode = mode;
        command.AdjustDirection = mode == EDayPriceAdjustMode.Keep ? null : direction;
        command.AdjustValue = value;
        command.OverwriteMode = overwrite;
        return command;
    }

    [Theory]
    [InlineData("100", EDayPriceAdjustMode.Percent, EDayPriceAdjustDirection.Add, "0.5", "101")]      // 100.5 → nửa lên
    [InlineData("100", EDayPriceAdjustMode.Percent, EDayPriceAdjustDirection.Add, "0.49", "100")]
    [InlineData("500000", EDayPriceAdjustMode.Percent, EDayPriceAdjustDirection.Add, "5", "525000")]
    [InlineData("333", EDayPriceAdjustMode.Percent, EDayPriceAdjustDirection.Subtract, "50", "167")]  // 166.5 → nửa lên
    [InlineData("100", EDayPriceAdjustMode.Amount, EDayPriceAdjustDirection.Subtract, "101", "-1")]
    [InlineData("100", EDayPriceAdjustMode.Amount, EDayPriceAdjustDirection.Add, "50", "150")]
    [InlineData("100", EDayPriceAdjustMode.Keep, EDayPriceAdjustDirection.Add, "999", "100")]
    public void TinhGiaMoi_LamTronNuaLen(string source, EDayPriceAdjustMode mode, EDayPriceAdjustDirection direction, string value, string expected)
        => DayPriceCopyPlanner.ComputePrice(D(source), mode, direction, D(value)).Should().Be(D(expected));

    [Fact]
    public async Task XemTruoc_TrangThaiTheoThuTu_KhongGhi_TongVaPhanTrang()
    {
        _rig.SeedPrice(_source, _room, S0, 100m);                 // ô 0: đích trống → TAO_MOI (nhưng trừ 200 → LOI_GIA_AM)
        _rig.SeedPrice(_source, _room, S0.AddDays(1), 100m);      // ô 1: đích đã có + Bỏ qua → BO_QUA_DICH_CO_GIA (không tính nên không lỗi)
        _rig.SeedPrice(_target, _room, S0.AddDays(1), 7m);
        _rig.SeedPrice(_target, _room, S0.AddDays(2), 9m);        // ô 2: nguồn trống thắng đích đã có → BO_QUA_NGUON_TRONG
        var before = _rig.Cells();

        var response = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), mode: EDayPriceAdjustMode.Amount, value: 200m, direction: EDayPriceAdjustDirection.Subtract));

        response.Status.Should().BeTrue(response.Message);
        var data = response.Data!;
        data.Items.Select(x => x.Status).Should().Equal(DayPriceCopyStatus.ErrorNegative, DayPriceCopyStatus.SkipTargetHasPrice, DayPriceCopyStatus.SkipSourceEmpty);
        data.Items.Select(x => x.NewPrice).Should().Equal(-100m, null, null);
        data.Items.Select(x => x.TargetDate).Should().Equal("2026-11-01", "2026-11-02", "2026-11-03");
        (data.NegativeCount, data.SkipTargetHasPriceCount, data.SkipSourceEmptyCount, data.CreateCount, data.TotalRows).Should().Be((1, 1, 1, 0, 3));
        data.TargetToDate.Should().Be("2026-11-03");
        data.PreviewDigest.Should().HaveLength(64);
        _rig.Cells().Should().Equal(before);
        _rig.LogActions().Should().BeEmpty();
    }

    [Fact]
    public async Task XemTruoc_GhiDe_KhongDoi_CapNhat_VuotTran()
    {
        _rig.SeedPrice(_source, _room, S0, 100m);
        _rig.SeedPrice(_target, _room, S0, 100m);                                // bằng giá + NET → BO_QUA_KHONG_DOI
        _rig.SeedPrice(_source, _room, S0.AddDays(1), 100m);
        _rig.SeedPrice(_target, _room, S0.AddDays(1), 100m, isNet: null);        // bằng giá nhưng NET trống → CAP_NHAT
        _rig.SeedPrice(_source, _room, S0.AddDays(2), 9999999999999m);

        var same = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), overwrite: EDayPriceOverwriteMode.Overwrite));
        var over = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), mode: EDayPriceAdjustMode.Percent, value: 1m, overwrite: EDayPriceOverwriteMode.Overwrite));

        same.Data!.Items.Select(x => x.Status).Should().Equal(DayPriceCopyStatus.SkipUnchanged, DayPriceCopyStatus.Update, DayPriceCopyStatus.Create);
        over.Data!.Items[2].Status.Should().Be(DayPriceCopyStatus.ErrorOverMax);
        over.Data.OverMaxCount.Should().Be(1);
    }

    [Theory]
    [InlineData(1, 0, 1, 50, 50)]    // mặc định 50
    [InlineData(2, 500, 101, 80, 100)]   // trần 100; trang 2 từ dòng 101
    public async Task XemTruoc_PhanTrang_MaBamTinhTrenToanBang(int page, int size, int firstNo, int count, int expectedSize)
    {
        var rooms = new List<int> { _room, _rig.SeedRoomType("STE") };
        var command = Fill(new CopyDayPricePreviewCommand { PageIndex = page, PageSize = size }, days: 90);
        command.RoomTypeIds = rooms;
        var first = Fill(new CopyDayPricePreviewCommand(), days: 90);
        first.RoomTypeIds = rooms;

        var response = await _rig.Request().Service.PreviewCopyAsync(command);
        var firstPage = await _rig.Request().Service.PreviewCopyAsync(first);

        response.Data!.PageSize.Should().Be(expectedSize);
        response.Data.TotalRows.Should().Be(180);
        response.Data.Items.Should().HaveCount(count);
        response.Data.Items[0].No.Should().Be(firstNo);
        response.Data.PreviewDigest.Should().Be(firstPage.Data!.PreviewDigest);
    }

    [Fact]
    public async Task ApDungSaoChep_GhiTaoMoiVaCapNhat_BoQuaNguonTrong_MotSuKienCaKhoangDich()
    {
        _rig.SeedPrice(_source, _room, S0, 500000m, isNet: false);
        _rig.SeedPrice(_source, _room, S0.AddDays(1), 600000m);
        _rig.SeedPrice(_target, _room, S0.AddDays(1), 1m);
        _rig.SeedPrice(_target, _room, S0.AddDays(2), 9m);   // nguồn trống: giữ nguyên
        var preview = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), mode: EDayPriceAdjustMode.Percent, value: 5m, overwrite: EDayPriceOverwriteMode.Overwrite));
        var request = _rig.Request();

        var apply = Fill(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }, mode: EDayPriceAdjustMode.Percent, value: 5m, overwrite: EDayPriceOverwriteMode.Overwrite);
        var response = await request.Service.ApplyCopyAsync(apply);

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        (response.Data!.CreatedCount, response.Data.UpdatedCount, response.Data.SkippedCount).Should().Be((1, 1, 1));
        _rig.Cells().Where(x => x.StartsWith($"1|{_target}|")).Should().Equal(
            $"1|{_target}|{_room}|2026-11-01|525000|1",
            $"1|{_target}|{_room}|2026-11-02|630000|1",
            $"1|{_target}|{_room}|2026-11-03|9|1");
        _rig.FieldLogActions().Should().HaveCount(3, "ô mới 2 trường, ô cập nhật chỉ Giá");
        var published = request.Events.Published.Should().ContainSingle().Subject;
        published.PartnerGroupId.Should().Be(_target);
        published.RoomTypeIds.Should().Equal(_room);
        published.FromDate.Should().Be(S0);
        published.ToDate.Should().Be(S0.AddDays(2));
    }

    [Theory]
    [InlineData("UPDATE TicketPriceForDay SET Price = '101.0' WHERE Id = {0}")]   // đổi giá NGUỒN
    [InlineData("UPDATE TicketPriceForDay SET Price = '8.0' WHERE Id = {1}")]     // đổi giá ĐÍCH — số ô theo trạng thái không đổi
    public async Task ApDungSaoChep_DuLieuDoiSauXemTruoc_TuChoi_KhongGhi(string change)
    {
        var sourceId = _rig.SeedPrice(_source, _room, S0, 100m);
        var targetId = _rig.SeedPrice(_target, _room, S0, 7m);
        var preview = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), overwrite: EDayPriceOverwriteMode.Overwrite));
        using (var command = _rig.Connection.CreateCommand())
        {
            command.CommandText = string.Format(CultureInfo.InvariantCulture, change, sourceId, targetId);
            command.ExecuteNonQuery();
        }

        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.ApplyCopyAsync(Fill(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }, overwrite: EDayPriceOverwriteMode.Overwrite));

        response.Message.Should().Be(DayPriceMessages.PreviewStale);
        _rig.Cells().Should().Equal(before);
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task ApDungSaoChep_NguoiKhacTaoOTruocKhiLuu_BaoXemTruocLai()
    {
        _rig.SeedPrice(_source, _room, S0, 100m);
        var preview = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand()));
        var race = new ConcurrentWriteInterceptor(
            $"INSERT INTO TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, \"Date\", Price, IsNET, CreatedDate, CreatedUser) VALUES (1, {_target}, {_room}, '2026-11-01 00:00:00', '5.0', 1, '2026-11-16 00:00:00', 0)");
        var request = _rig.Request(interceptors: race);

        var response = await request.Service.ApplyCopyAsync(Fill(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }));

        race.Fired.Should().Be(1);
        response.Message.Should().Be(DayPriceMessages.PreviewStale, request.Errors);
        _rig.Cells().Should().HaveCount(1);
    }

    [Fact]
    public async Task ApDungSaoChep_ConOLoi_HoacKhongOCanGhi_TuChoi()
    {
        _rig.SeedPrice(_source, _room, S0, 100m);
        _rig.SeedPrice(_source, _room, S0.AddDays(1), 500m);
        var errorPreview = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), mode: EDayPriceAdjustMode.Amount, value: 200m, direction: EDayPriceAdjustDirection.Subtract));

        var withError = await _rig.Request().Service.ApplyCopyAsync(Fill(new ApplyCopyDayPriceCommand { PreviewDigest = errorPreview.Data!.PreviewDigest },
            mode: EDayPriceAdjustMode.Amount, value: 200m, direction: EDayPriceAdjustDirection.Subtract));

        withError.Message.Should().Be("Còn 1 ô lỗi, hãy sửa giá trị điều chỉnh");
        _rig.Cells().Should().HaveCount(2);

        var room = _rig.SeedRoomType("TRONG");
        var emptyPreviewCommand = Fill(new CopyDayPricePreviewCommand());
        emptyPreviewCommand.RoomTypeIds = [room];
        var emptyPreview = await _rig.Request().Service.PreviewCopyAsync(emptyPreviewCommand);
        var emptyApply = Fill(new ApplyCopyDayPriceCommand { PreviewDigest = emptyPreview.Data!.PreviewDigest });
        emptyApply.RoomTypeIds = [room];

        var nothing = await _rig.Request().Service.ApplyCopyAsync(emptyApply);

        nothing.Message.Should().Be(DayPriceMessages.NoChange);
    }

    [Theory]
    [InlineData(1)]     // đích lệch sau
    [InlineData(-1)]    // đích lệch trước
    public async Task SaoChep_NgayDichKhacNgayNguon_TuChoi_KhongGhi(int shift)
    {
        _rig.SeedPrice(_source, _room, S0, 100m);
        var command = Fill(new ApplyCopyDayPriceCommand { PreviewDigest = "x" });
        command.TargetFromDate = S0.AddDays(shift);

        var response = await _rig.Request().Service.ApplyCopyAsync(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(DayPriceMessages.CopyDatesMustMatch);
        response.Field.Should().Be(nameof(command.TargetFromDate));
        _rig.Cells().Should().HaveCount(1);
    }

    [Theory]
    [InlineData("same", "Nguồn và đích trùng nhau")]
    [InlineData("range93", "Khoảng ngày tối đa 92 ngày")]
    [InlineData("reversed", "Ngày bắt đầu không thể lớn hơn ngày kết thúc")]
    [InlineData("noValue", "Bạn chưa nhập giá trị điều chỉnh")]
    [InlineData("percent1001", "Phần trăm điều chỉnh từ 0 đến 1000, tối đa hai chữ số thập phân")]
    [InlineData("percent3dp", "Phần trăm điều chỉnh từ 0 đến 1000, tối đa hai chữ số thập phân")]
    [InlineData("amountFraction", "Số tiền điều chỉnh phải là số nguyên đồng từ 0 đến 9.999.999.999.999")]
    [InlineData("noSource", "Bạn chưa chọn nhóm đối tác để chép từ")]
    [InlineData("noTargetFrom", "Bạn chưa chọn ngày bắt đầu khoảng đích")]
    [InlineData("noMode", "Lựa chọn điều chỉnh không hợp lệ")]
    [InlineData("noOverwrite", "Lựa chọn điều chỉnh không hợp lệ")]
    public async Task SaoChep_ThieuHoacSaiThamSo(string scenario, string message)
    {
        var command = Fill(new CopyDayPricePreviewCommand());
        switch (scenario)
        {
            case "same": command.TargetPartnerGroupId = _source; break;
            case "range93": command.SourceToDate = S0.AddDays(92); break;
            case "reversed": command.SourceToDate = S0.AddDays(-1); break;
            case "noValue": command.AdjustMode = EDayPriceAdjustMode.Percent; command.AdjustDirection = EDayPriceAdjustDirection.Add; break;
            case "percent1001": command.AdjustMode = EDayPriceAdjustMode.Percent; command.AdjustDirection = EDayPriceAdjustDirection.Add; command.AdjustValue = 1001m; break;
            case "percent3dp": command.AdjustMode = EDayPriceAdjustMode.Percent; command.AdjustDirection = EDayPriceAdjustDirection.Add; command.AdjustValue = 1.005m; break;
            case "amountFraction": command.AdjustMode = EDayPriceAdjustMode.Amount; command.AdjustDirection = EDayPriceAdjustDirection.Add; command.AdjustValue = 1.5m; break;
            case "noSource": command.SourcePartnerGroupId = null; break;
            case "noTargetFrom": command.TargetFromDate = null; break;
            case "noMode": command.AdjustMode = null; break;
            case "noOverwrite": command.OverwriteMode = null; break;
        }

        var response = await _rig.Request().Service.PreviewCopyAsync(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
        if (scenario == "same") response.Field.Should().Be(nameof(command.TargetPartnerGroupId), "giao diện đặt câu lỗi dưới ô nhóm đích");
    }

    [Fact]
    public async Task SaoChep_NhomNgungSuDung_TuChoi_NhomKhachSanKhac_403()
    {
        var inactive = _rig.SeedGroup("Ngừng", status: false);
        var foreign = _rig.SeedGroup("KS2", DayPriceRig.Dept2);
        var toInactive = Fill(new CopyDayPricePreviewCommand());
        toInactive.TargetPartnerGroupId = inactive;
        var fromForeign = Fill(new ApplyCopyDayPriceCommand { PreviewDigest = "x" });
        fromForeign.SourcePartnerGroupId = foreign;

        var refused = await _rig.Request().Service.PreviewCopyAsync(toInactive);
        var request = _rig.Request();
        var blocked = await request.Service.ApplyCopyAsync(fromForeign);

        refused.Message.Should().Be(DayPriceMessages.CopyGroupInactive);
        blocked.Status.Should().BeFalse();
        request.Hotel.Violation.Should().NotBeNull();
        _rig.Cells().Should().BeEmpty();
    }

    private static decimal D(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Fact]
    public async Task SaoChep_ODichTaoMoi_ChepCotGoiGia()
    {
        _rig.SeedPrice(_source, _room, S0, 100m);
        _rig.Rows("UPDATE TicketPriceForDay SET RatePlanId = 7");
        var preview = await _rig.Request().Service.PreviewCopyAsync(Fill(new CopyDayPricePreviewCommand(), days: 1));

        var response = await _rig.Request().Service.ApplyCopyAsync(Fill(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }, days: 1));

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows($"SELECT IFNULL(RatePlanId, '-') FROM TicketPriceForDay WHERE PartnerGroupId = {_target}").Should().Equal("7");
    }
}
