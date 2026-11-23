using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// NGỪNG SỬ DỤNG khách sạn (R-02-01-36…38, 53; PRD 5.5 bước 5, 9.8, 9.9; review vòng hai F2) — chạy <c>HotelService.Edit</c> THẬT với bộ đếm DC-12 giả: chặn khi kết nối kênh bán đang bật · còn tham chiếu mà thiếu <c>ConfirmDeactivate</c> ⇒ TỪ CHỐI kèm số theo bảng ·
/// bộ đếm ném <see cref="HotelReferenceCountException"/> ⇒ KHÔNG ghi + báo «không đếm được» (fail-closed) · không tham chiếu ⇒ ghi thẳng · bật lại không cần đếm.
/// </summary>
public sealed class EditHotelDeactivateTests : IDisposable
{
    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditHotelCommand Deactivate(int id, bool confirm = false)
    {
        var command = HotelServiceRig.UnchangedEdit(id);
        command.Status = false;
        command.ConfirmDeactivate = confirm;
        return command;
    }

    private string HotelStatus() => _rig.Rows("SELECT Status FROM Hotel").Single();

    [Fact]
    public async Task KenhBanDangBat_Chan_KhongDemKhongGhi_DuoiODungTrangThai()
    {
        var id = await _rig.CreateAsync();
        (await _rig.Service.ChannelSync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật" })).Status.Should().BeTrue();
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.Service.Edit(Deactivate(id, confirm: true));

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn");
        response.Field.Should().Be("Status");
        HotelStatus().Should().Be("1", "không ghi");
        _rig.References.Calls.Should().Be(0, "chặn cứng TRƯỚC khi đếm tham chiếu (R-02-01-38)");
        _rig.LogActions().Count.Should().Be(logsBefore);
    }

    [Fact]
    public async Task ConThamChieu_ThieuConfirmDeactivate_TuChoiKemSoTheoBang_XacNhanMoiGhi()
    {
        var id = await _rig.CreateAsync();
        _rig.References.Result.AddRange([new HotelReferenceCount("Reservation", 12), new HotelReferenceCount("Room", 3)]);
        var logsBefore = _rig.LogActions().Count;

        var rejected = await _rig.Service.Edit(Deactivate(id));

        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be("ConfirmDeactivate");
        rejected.Message.Should().Contain("Reservation — 12").And.Contain("Room — 3");
        HotelStatus().Should().Be("1");
        _rig.LogActions().Count.Should().Be(logsBefore);

        var accepted = await _rig.Service.Edit(Deactivate(id, confirm: true));

        accepted.Status.Should().BeTrue(accepted.Message + _rig.Errors);
        HotelStatus().Should().Be("0");
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Trạng thái: Sử dụng → Ngừng sử dụng");
        _rig.Events.Published.Should().HaveCount(1, "Ngừng sử dụng KHÔNG phát sự kiện — chỉ có EV-18 của K77 lúc tạo (R-02-01-36)");
    }

    [Fact]
    public async Task BoDemNemLoi_KhongGhi_BaoKhongDemDuoc_KhongBaoLoiChung()
    {
        var id = await _rig.CreateAsync();
        _rig.References.Fail = new HotelReferenceCountException(id, new InvalidOperationException("Invalid object name 'dbo.Zone'."));
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.Service.Edit(Deactivate(id, confirm: true));

        response.Status.Should().BeFalse();
        response.Message.Should().Contain("Không đếm được số bản ghi tham chiếu", "fail-closed + nêu rõ lý do (không phải câu lỗi chung)");
        HotelStatus().Should().Be("1", "KHÔNG ghi khi không đếm được — kể cả khi đã xác nhận");
        _rig.LogActions().Count.Should().Be(logsBefore);
    }

    [Fact]
    public async Task KhongConThamChieu_NgungThang_KhongCanXacNhan()
    {
        var id = await _rig.CreateAsync();

        var response = await _rig.Service.Edit(Deactivate(id));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        HotelStatus().Should().Be("0");
        _rig.References.Calls.Should().Be(1);
    }

    [Fact]
    public async Task BatLaiKhachSanNgung_KhongDem_KhongDieuKien()
    {
        var id = await _rig.CreateAsync();
        (await _rig.Service.Edit(Deactivate(id))).Status.Should().BeTrue();
        _rig.References.Result.Add(new HotelReferenceCount("Reservation", 5));   // có tham chiếu cũng không cản bật lại
        var calls = _rig.References.Calls;

        var response = await _rig.Service.Edit(HotelServiceRig.UnchangedEdit(id));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        HotelStatus().Should().Be("1");
        _rig.References.Calls.Should().Be(calls, "bật lại không đếm");
    }

    [Fact]
    public async Task NgungSuDung_KhachSanKhongConLai_DuLieuKhongTonTai()
    {
        var response = await _rig.Service.Edit(Deactivate(999));

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Dữ liệu không tồn tại");
    }
}
