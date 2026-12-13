using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>
/// R-04-01-51 (dev chốt 2026-11-28): Áp dụng, Xoá giá, Xem trước và Áp dụng sao chép từ chối CẢ lệnh khi một loại phòng được gửi không còn đang Sử dụng —
/// không ghi, không xoá, không EV-22, không nhật ký; câu báo nêu mã loại phòng và việc cần làm, gắn trường <c>RoomTypeIds</c> để giao diện nạp lại ô chọn.
/// </summary>
public sealed class TicketPriceForDayStoppedRoomTypeTests : IDisposable
{
    private const string GridRefusal = "Loại phòng OFF đã ngừng sử dụng nên không thực hiện được, chưa có giá nào thay đổi. Hãy chọn lại loại phòng rồi tìm kiếm lại";
    private const string CopyRefusal = "Loại phòng OFF đã ngừng sử dụng nên không thực hiện được, chưa có giá nào thay đổi. Hãy chọn lại loại phòng rồi xem trước lại";

    private readonly DayPriceRig _rig = new();
    private readonly int _group;
    private readonly int _target;
    private readonly int _active;
    private readonly int _other;
    private static readonly DateTime Mon = DayPriceRig.Monday;
    private static readonly DateTime Tue = Mon.AddDays(1);
    private static readonly DateTime TargetFrom = Mon;   // đích trùng ngày nguồn (R-04-01-30)

    public TicketPriceForDayStoppedRoomTypeTests()
    {
        _group = _rig.SeedGroup("Khách lẻ");
        _target = _rig.SeedGroup("Công ty");
        _active = _rig.SeedRoomType("DLX");
        _other = _rig.SeedRoomType("OFF");
    }

    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData(true)]    // lệnh có ô của loại vừa ngừng
    [InlineData(false)]   // loại vừa ngừng chỉ nằm trong danh sách được gửi, không có ô nào
    public async Task ApDung_NgungSauTimKiem_TuChoiCaLenh_KhongGhiKhongSuKienKhongNhatKy(bool hasCellOfStopped)
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        var grid = await _rig.Request().Service.GetGridAsync(new DayPriceContextCommand { PartnerGroupId = _group, RoomTypeIds = [_active, _other], FromDate = Mon, ToDate = Tue });
        grid.Data!.Rows.Should().HaveCount(2);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.ApplyAsync(hasCellOfStopped
            ? DayPriceRig.Apply(_group, [_active, _other], Mon, Tue, (_active, Mon, 500000m, 700000m), (_other, Mon, null, 2m))
            : DayPriceRig.Apply(_group, [_active, _other], Mon, Tue, (_active, Mon, 500000m, 700000m)));

        ShouldRefuse(response, GridRefusal);
        ShouldHaveNoEffect(request, before);
    }

    [Fact]
    public async Task Xoa_NgungSauTimKiem_TuChoiCaLenh_KhongXoaONao()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.SeedPrice(_group, _other, Mon, 900000m);
        var grid = await _rig.Request().Service.GetGridAsync(new DayPriceContextCommand { PartnerGroupId = _group, RoomTypeIds = [_active, _other], FromDate = Mon, ToDate = Tue });
        grid.Data!.Rows.Should().HaveCount(2);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var counter = new FakeReferenceCounter();
        var request = _rig.Request(counter: counter);

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_active, _other], Mon, Tue, DayOfWeek.Monday));

        ShouldRefuse(response, GridRefusal);
        ShouldHaveNoEffect(request, before);
    }

    [Fact]
    public async Task Xoa_LoaiDaNgungKhongCoGiaTrongKhoang_VanTuChoi()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_other, _active], Mon, Tue, DayOfWeek.Monday));

        ShouldRefuse(response, GridRefusal);
        ShouldHaveNoEffect(request, before);
    }

    [Fact]
    public async Task XemTruocSaoChep_GuiThangLoaiDaNgung_TuChoi_KhongTraBang()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.PreviewCopyAsync(Copy(new CopyDayPricePreviewCommand(), _active, _other));

        ShouldRefuse(response, CopyRefusal);
        response.Data.Should().BeNull();
        ShouldHaveNoEffect(request, before);
    }

    [Theory]
    [InlineData(true)]    // giá nguồn của loại vừa ngừng có ô để chép
    [InlineData(false)]   // loại vừa ngừng không có ô nguồn nào
    public async Task ApDungSaoChep_NgungGiuaXemTruocVaXacNhan_TuChoiCaLenh(bool stoppedHasSource)
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        if (stoppedHasSource) _rig.SeedPrice(_group, _other, Mon, 900000m);
        var preview = await _rig.Request().Service.PreviewCopyAsync(Copy(new CopyDayPricePreviewCommand(), _active, _other));
        preview.Status.Should().BeTrue(preview.Message);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.ApplyCopyAsync(Copy(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }, _active, _other));

        ShouldRefuse(response, CopyRefusal);
        ShouldHaveNoEffect(request, before);
    }

    [Fact]
    public async Task ApDungSaoChep_GuiThangLoaiDaNgungVoiMaBamSai_BaoLoaiNgung_KhongBaoXemTruocLai()
    {
        _rig.SeedPrice(_group, _other, Mon, 900000m);
        _rig.StopRoomType(_other);
        var before = _rig.Cells();
        var request = _rig.Request();

        var response = await request.Service.ApplyCopyAsync(Copy(new ApplyCopyDayPriceCommand { PreviewDigest = "sai" }, _other));

        ShouldRefuse(response, CopyRefusal);
        ShouldHaveNoEffect(request, before);
    }

    [Fact]
    public async Task CauBao_NeuMoiMaDaNgung_TheoThuTuMa()
    {
        var second = _rig.SeedRoomType("AAA", status: false);
        _rig.StopRoomType(_other);

        var response = await _rig.Request().Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_other, _active, second], Mon, Tue, DayOfWeek.Monday));

        response.Message.Should().StartWith("Loại phòng AAA, OFF đã ngừng sử dụng");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LenhKhongGuiLoaiDaNgung_VanChay_GiaCuaLoaiNgungConNguyen(bool delete)
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.SeedPrice(_group, _other, Mon, 900000m);
        _rig.StopRoomType(_other);
        var request = _rig.Request();

        var response = delete
            ? await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_active], Mon, Tue, DayOfWeek.Monday))
            : await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_active], Mon, Tue, (_active, Mon, 500000m, 700000m)));

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        _rig.Cells().Should().Contain($"1|{_group}|{_other}|2026-11-16|900000|1");
        request.Events.Published.Should().ContainSingle().Subject.RoomTypeIds.Should().Equal(_active);
    }

    private CopyDayPricePreviewCommand Copy(CopyDayPricePreviewCommand command, params int[] roomTypeIds) => Fill(command, roomTypeIds);

    private ApplyCopyDayPriceCommand Copy(ApplyCopyDayPriceCommand command, params int[] roomTypeIds) => Fill(command, roomTypeIds);

    private T Fill<T>(T command, int[] roomTypeIds)
        where T : CopyDayPriceCommand
    {
        command.SourcePartnerGroupId = _group;
        command.TargetPartnerGroupId = _target;
        command.SourceFromDate = Mon;
        command.SourceToDate = Tue;
        command.TargetFromDate = TargetFrom;
        command.RoomTypeIds = roomTypeIds.ToList();
        command.AdjustMode = EDayPriceAdjustMode.Keep;
        command.OverwriteMode = EDayPriceOverwriteMode.SkipExisting;
        return command;
    }

    private static void ShouldRefuse<T>(APIResponse<T> response, string message)
    {
        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
        response.Field.Should().Be("RoomTypeIds");
    }

    private void ShouldHaveNoEffect(DayPriceRequest request, List<string> cellsBefore)
    {
        _rig.Cells().Should().Equal(cellsBefore);
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }
}
