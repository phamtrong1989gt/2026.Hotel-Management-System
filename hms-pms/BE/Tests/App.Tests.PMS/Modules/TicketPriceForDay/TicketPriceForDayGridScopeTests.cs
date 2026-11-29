using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>
/// Lệnh ghi chỉ chạm đúng tập hàng của lưới — loại phòng ĐANG SỬ DỤNG của ngữ cảnh (R-04-01-3, 19, 27; gửi loại đã ngừng ⇒ từ chối cả lệnh, ca ở <see cref="TicketPriceForDayStoppedRoomTypeTests"/>); kiểm tham chiếu trong giao dịch ghi; MỘT dòng nhật ký thao tác cho mỗi lệnh (R-04-01-47); giá lúc Tìm kiếm hợp lệ (R-04-01-8).
/// </summary>
public sealed class TicketPriceForDayGridScopeTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private readonly int _group;
    private readonly int _active;
    private readonly int _stopped;
    private static readonly DateTime Mon = DayPriceRig.Monday;
    private static readonly DateTime Tue = Mon.AddDays(1);

    public TicketPriceForDayGridScopeTests()
    {
        _group = _rig.SeedGroup("Khách lẻ");
        _active = _rig.SeedRoomType("DLX");
        _stopped = _rig.SeedRoomType("OFF", status: false);   // ngừng sau khi màn nạp ô chọn, trước Tìm kiếm ⇒ lưới ẩn
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_TheoHangLuoi_GiaCuaLoaiPhongNgungConNguyen()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.SeedPrice(_group, _stopped, Mon, 900000m);
        var request = _rig.Request();
        var grid = await request.Service.GetGridAsync(new DayPriceContextCommand { PartnerGroupId = _group, RoomTypeIds = [_active, _stopped], FromDate = Mon, ToDate = Tue });

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, grid.Data!.Rows.Select(x => x.RoomTypeId), Mon, Tue, DayOfWeek.Monday));

        grid.Data!.Rows.Select(x => x.RoomTypeId).Should().Equal(_active);
        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        response.Data!.DeletedCount.Should().Be(1, "đúng số ô lưới đang hiện");
        _rig.Cells().Should().Equal($"1|{_group}|{_stopped}|2026-11-16|900000|1");
        request.Events.Published.Should().ContainSingle().Subject.RoomTypeIds.Should().Equal(_active);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApDungVaXoa_KiemLoaiPhongVaNhomTrongGiaoDichGhi(bool delete)
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        var probe = new TransactionProbeInterceptor();
        var request = _rig.Request(interceptors: probe);

        var response = delete
            ? await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_active], Mon, Tue, DayOfWeek.Monday))
            : await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_active], Mon, Tue, (_active, Mon, 500000m, 1m)));

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        probe.Reads.Select(x => x.Table).Distinct().Should().BeEquivalentTo("RoomType", "PartnerGroup");
        probe.Reads.Should().OnlyContain(x => x.InTransaction);
    }

    [Fact]
    public async Task ApDung_MotDongNhatKyThaoTacTongMoiLenh()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);

        await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_active], Mon, Tue, (_active, Mon, 500000m, 700000m), (_active, Tue, null, 700000m)));

        Summaries().Should().Equal($"0|{DayPriceRig.Dept1}|Áp dụng giá theo ngày: tạo mới 1 ô, cập nhật 1 ô (nhóm 'Khách lẻ', ngày 16/11/2026 - 17/11/2026)");
    }

    [Fact]
    public async Task Xoa_MotDongNhatKyThaoTacTongMoiLenh()
    {
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        _rig.SeedPrice(_group, _active, Tue, 500000m);

        await _rig.Request().Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_active], Mon, Tue, DayOfWeek.Monday, DayOfWeek.Tuesday));

        Summaries().Should().Equal($"0|{DayPriceRig.Dept1}|Xoá giá theo ngày: xoá 2 ô (nhóm 'Khách lẻ', ngày 16/11/2026 - 17/11/2026)");
    }

    [Fact]
    public async Task SaoChep_MotDongNhatKyThaoTacTongMoiLenh()
    {
        var target = _rig.SeedGroup("Công ty");
        _rig.SeedPrice(_group, _active, Mon, 500000m);
        CopyDayPriceCommand Fill(CopyDayPriceCommand command)
        {
            command.SourcePartnerGroupId = _group;
            command.TargetPartnerGroupId = target;
            command.SourceFromDate = Mon;
            command.SourceToDate = Tue;
            command.TargetFromDate = Mon.AddDays(30);
            command.RoomTypeIds = [_active];
            command.AdjustMode = EDayPriceAdjustMode.Keep;
            command.OverwriteMode = EDayPriceOverwriteMode.SkipExisting;
            return command;
        }

        var preview = await _rig.Request().Service.PreviewCopyAsync((CopyDayPricePreviewCommand)Fill(new CopyDayPricePreviewCommand()));
        Summaries().Should().BeEmpty("Xem trước không ghi gì");
        await _rig.Request().Service.ApplyCopyAsync((ApplyCopyDayPriceCommand)Fill(new ApplyCopyDayPriceCommand { PreviewDigest = preview.Data!.PreviewDigest }));

        Summaries().Should().Equal($"0|{DayPriceRig.Dept1}|Sao chép giá theo ngày: tạo mới 1 ô, cập nhật 0 ô, bỏ qua 1 ô (từ nhóm 'Khách lẻ' sang nhóm 'Công ty', ngày đích 16/12/2026 - 17/12/2026)");
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("10000000000000")]
    public async Task ApDung_GiaLucTimKiemSaiMien_BaoGiaKhongHopLe(string oldPrice)
    {
        var old = decimal.Parse(oldPrice, System.Globalization.CultureInfo.InvariantCulture);

        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_active], Mon, Tue, (_active, Mon, old, 1m)));

        response.Message.Should().Be(DayPriceMessages.PriceInvalid);
        _rig.Cells().Should().BeEmpty();
    }

    /// <summary>Các dòng nhật ký THAO TÁC (ObjectId 0): «ObjectId|đơn vị|nội dung».</summary>
    private List<string> Summaries() => _rig.Rows("SELECT ObjectId, DepartmentId, Action FROM \"Log\" WHERE ObjectId = '0' ORDER BY rowid");
}
