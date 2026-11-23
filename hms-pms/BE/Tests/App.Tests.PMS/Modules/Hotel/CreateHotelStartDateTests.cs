using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// NGÀY HỆ THỐNG BẮT ĐẦU của K77 (R-02-01-27…29; review vòng hai F2): ba điều kiện + UTC+7, thử ĐÚNG ranh giới — hôm nay + 1 được, hôm nay + 2 chặn; lùi 31 ngày không cảnh báo, lùi 32 ngày cảnh báo mềm; 2000-01-01 không bị chặn, 1999-12-31 chặn
/// (kể cả khi đã xác nhận cảnh báo); giá trị có múi giờ / phần giờ lấy PHẦN NGÀY theo UTC+7 rồi mới so. Chạy <c>HotelService.CreateHotel</c> THẬT qua giàn thử (đồng hồ ứng dụng thật, ngày tính tương đối so với «hôm nay UTC+7»).
/// </summary>
public sealed class CreateHotelStartDateTests : IDisposable
{
    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static DateTime Today => HotelServiceRig.Today;

    private Task<APIResponse<HotelDTO>> CreateWith(DateTime? date, bool confirm = false)
    {
        if (_rig.Departments.Items.Count == 0) _rig.Departments.Add(21, "KS01", "Khach san 01");
        var command = HotelServiceRig.ValidCreate();
        command.InitialBusinessDate = date;
        command.ConfirmWarnings = confirm;
        return _rig.Service.CreateHotel(command);
    }

    private DateTime? PublishedDate() => (_rig.Events.Published.SingleOrDefault() as HotelCreatedEvent)?.InitialBusinessDate;

    [Fact]
    public async Task HomNayCongMot_DuocPhep_KhongCanhBao()
    {
        var response = await CreateWith(Today.AddDays(1));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        PublishedDate().Should().Be(Today.AddDays(1));
    }

    [Fact]
    public async Task HomNayCongHai_Chan_KhongGhiGi_KhongPhaiCanhBao()
    {
        var response = await CreateWith(Today.AddDays(2), confirm: true);

        response.Status.Should().BeFalse();
        response.Field.Should().Be("InitialBusinessDate", "CHẶN cứng — xác nhận cảnh báo cũng không vượt qua");
        response.Message.Should().Contain("lớn hơn ngày hiện tại cộng một ngày");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);
    }

    [Fact]
    public async Task LuiBaMuoiMotNgay_KhongCanhBao()
    {
        var response = await CreateWith(Today.AddDays(-31));

        response.Status.Should().BeTrue("lùi từ 31 ngày trở xuống thì không cảnh báo (R-02-01-29): " + response.Message + _rig.Errors);
        PublishedDate().Should().Be(Today.AddDays(-31));
    }

    [Fact]
    public async Task LuiBaMuoiHaiNgay_CanhBaoMemNeuSoNgayLech_XacNhanMoiGhi()
    {
        var rejected = await CreateWith(Today.AddDays(-32));

        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be("ConfirmWarnings");
        rejected.Message.Should().Contain("lùi 32 ngày");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);

        var accepted = await CreateWith(Today.AddDays(-32), confirm: true);
        accepted.Status.Should().BeTrue(accepted.Message + _rig.Errors);
        PublishedDate().Should().Be(Today.AddDays(-32));
    }

    [Fact]
    public async Task TruocNam2000_Chan_KhongHienCanhBaoLui_KeCaDaXacNhan()
    {
        var response = await CreateWith(new DateTime(1999, 12, 31), confirm: true);

        response.Status.Should().BeFalse();
        response.Field.Should().Be("InitialBusinessDate");
        response.Message.Should().Contain("trước 2000-01-01").And.NotContain("lùi");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);
    }

    [Fact]
    public async Task DungNgay2000Thang1_KhongBiChan_ChiCanhBaoLui()
    {
        var withoutConfirm = await CreateWith(new DateTime(2000, 1, 1));
        withoutConfirm.Field.Should().Be("ConfirmWarnings", "2000-01-01 không bị chặn; chỉ là cảnh báo lùi quá 31 ngày");

        var accepted = await CreateWith(new DateTime(2000, 1, 1), confirm: true);
        accepted.Status.Should().BeTrue(accepted.Message + _rig.Errors);
        PublishedDate().Should().Be(new DateTime(2000, 1, 1));
    }

    [Fact]
    public async Task ThieuNgay_BatBuoc_DuoiDungO()
    {
        var response = await CreateWith(null);

        response.Status.Should().BeFalse();
        response.Field.Should().Be("InitialBusinessDate");
        response.Message.Should().Be("Ngày hệ thống bắt đầu là bắt buộc");
    }

    [Fact]
    public async Task GiaTriUtc_LayPhanNgayTheoUtcCong7_CongMotNgayGioMuonBiChan()
    {
        // 20:00 UTC của «hôm nay + 1» = 03:00 UTC+7 của «hôm nay + 2» ⇒ CHẶN (so ngày thô theo UTC sẽ cho qua).
        var response = await CreateWith(DateTime.SpecifyKind(Today.AddDays(1).AddHours(20), DateTimeKind.Utc));

        response.Status.Should().BeFalse();
        response.Field.Should().Be("InitialBusinessDate");
        response.Message.Should().Contain("lớn hơn ngày hiện tại cộng một ngày");
    }

    [Fact]
    public async Task GiaTriUtc_GioMuonCuaNgayLui32_ThanhLui31_KhongCanhBao_NgayLuuLaNgayUtcCong7()
    {
        // 20:00 UTC của «hôm nay − 32» = 03:00 UTC+7 của «hôm nay − 31» ⇒ lùi đúng 31 ngày ⇒ KHÔNG cảnh báo; ngày chuyển cho EV-18 là ngày theo UTC+7.
        var response = await CreateWith(DateTime.SpecifyKind(Today.AddDays(-32).AddHours(20), DateTimeKind.Utc));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        PublishedDate().Should().Be(Today.AddDays(-31));
    }

    [Fact]
    public async Task CoPhanGioKhongRoMuiGio_LayPhanNgay_GioKhongLamLechNgay()
    {
        var response = await CreateWith(Today.AddDays(1).AddHours(23).AddMinutes(59));

        response.Status.Should().BeTrue("23:59 của hôm nay + 1 vẫn là ngày hôm nay + 1: " + response.Message + _rig.Errors);
        PublishedDate().Should().Be(Today.AddDays(1), "chỉ phần NGÀY (giờ = 00:00) đi vào EV-18");
    }
}
