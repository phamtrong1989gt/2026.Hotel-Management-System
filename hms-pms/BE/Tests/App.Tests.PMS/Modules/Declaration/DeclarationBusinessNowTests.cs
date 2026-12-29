using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Hạn khai báo lưu trú so với GIỜ NGHIỆP VỤ của ngày hệ thống (R-07-04-9, 16, 18, 21, 23; dev chốt mặc định 2026-12-23, lessons #34): mốc <c>DeadlineBasisAt</c> = <c>ActualCheckInTime ?? CheckInTime</c> là mốc THEO NGÀY HỆ THỐNG,
/// nên «bây giờ» để so cũng theo ngày hệ thống (<see cref="ReservationActualTimeRules.ActualNow"/>), KHÔNG phải đồng hồ máy. Ba ca của mỗi màn: ngày hệ thống trễ 1 ngày so với đồng hồ (đỏ trước khi sửa) ·
/// đồng hồ bằng ngày hệ thống (cách tính cũ giữ nguyên) · đồng hồ chưa tới ngày hệ thống (đóng ngày sớm: giờ đồng hồ thật — khác <c>BusinessNow</c> thuần). Đột biến chạy trên bản sao ngoài cây git (lessons #3).
/// Giàn: ngày hệ thống 20/11/2026; một phòng-đơn nhận 14:00 ngày 20/11 có một khách Việt Nam (hạn 23:00 cùng ngày) và một khách nước ngoài (hạn 02:00 ngày 21/11).
/// </summary>
[Collection("AppClockGlobal")]
public sealed class DeclarationBusinessNowTests : IDisposable
{
    private readonly DeclarationRig _rig = new();
    private readonly AppClockScope _clock = new(DateTimeKind.Local);

    /// <inheritdoc />
    public void Dispose()
    {
        _clock.Dispose();
        _rig.Dispose();
    }

    private static void SetNow(DateTime now) => AppClock.SetInstance(new FixedClock(now));

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
        public DateTime UtcNow => now.ToUniversalTime();
        public DateTimeKind Kind => DateTimeKind.Local;
    }

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) };

    /// <summary>Một phòng-đơn nhận 14:00 ngày 20/11, hai hồ sơ đã làm mới: khách Việt Nam (quốc tịch 1) và khách nước ngoài (quốc tịch 2). Trả về mã hồ sơ.</summary>
    private async Task<(int Vietnam, int Foreign)> SeedAsync()
    {
        SetNow(new DateTime(2026, 11, 20, 14, 5, 0));
        var (_, stay) = _rig.SeedStay(1, "101");
        var vn = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var foreign = _rig.SeedCustomer(1, "John Smith", nationalityId: 2, card: "098765432109");
        _rig.SeedGuest(1, stay, vn);
        _rig.SeedGuest(1, stay, foreign);
        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();
        return (_rig.DeclarationId(stay, vn), _rig.DeclarationId(stay, foreign));
    }

    // ── Ca 1: ngày hệ thống trễ 1 ngày so với đồng hồ (đồng hồ 21/11 10:00, ngày hệ thống 20/11) ──

    [Fact]
    public async Task NgayHeThongTre1Ngay_DanhSachQuaHan_KhachNuocNgoaiChuaQuaHan()
    {
        var (vn, foreign) = await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));

        var overdue = (await _rig.Request().Service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!;
        var within = (await _rig.Request().Service.SearchOverdueAsync(new DeclarationOverdueSearchCommand { DeadlineState = 1 })).Data!;

        overdue.Select(x => x.Id).Should().Equal([vn]);   // cuối ngày hệ thống 20/11 (23:59) đã quá hạn 23:00 của khách Việt Nam; hạn 02:00 ngày 21/11 của khách nước ngoài chưa tới theo ngày hệ thống
        within.Select(x => x.Id).Should().Equal(foreign);
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_ManHinhHopNhat_QuaHanVaChipDemCungTap()
    {
        var (vn, _) = await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));
        var service = _rig.Request().Service;

        var overdue = await service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true });
        var counts = await service.CountAsync(new DeclarationSearchCommand { OverdueOnly = true });

        overdue.Data!.Select(x => x.Id).Should().Equal(vn);
        counts.Data!.Single(x => x.Status == EStayDeclarationStatus.Ready).Count.Should().Be(1, "chip đếm cùng tập với danh sách");
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_BonTheDem_KhongBaoQuaHanSom()
    {
        await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));

        var counts = (await _rig.Request().Service.GetOverdueCountsAsync()).Data!;

        counts.OverdueVietnam.Should().Be(1);
        counts.OverdueForeign.Should().Be(0, "theo đồng hồ máy khách nước ngoài đã quá hạn 02:00 từ lâu, nhưng ngày hệ thống vẫn là 20/11");
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_ChiTiet_ConHanKhiChuaToiHan_MinutesOverdueAm()
    {
        var (vn, foreign) = await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));
        var service = _rig.Request().Service;

        var foreignItem = (await service.GetByIdAsync(foreign)).Data!;
        var vnItem = (await service.GetByIdAsync(vn)).Data!;

        foreignItem.IsOverdue.Should().BeFalse();
        foreignItem.DeadlineState.Should().Be(1);
        foreignItem.MinutesOverdue.Should().BeLessThan(0, "02:00 ngày 21/11 so với cuối ngày 20/11: còn gần 2 giờ");
        vnItem.IsOverdue.Should().BeTrue();
        vnItem.MinutesOverdue.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_XuatTatCaDangBatQuaHan_ChiXuatHoSoQuaHan()
    {
        var (vn, foreign) = await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));

        var all = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { SelectAllByFilter = true, OverdueOnly = true, RequestId = "bn-1" });

        all.Data!.Batches.Single().RowCount.Should().Be(1);
        _rig.Column(vn, "Status").Should().Be("2", "Đã xuất");
        _rig.Column(foreign, "Status").Should().Be("1", "Sẵn sàng — chưa quá hạn theo ngày hệ thống");
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_DanhSachKhachLuuTru_ChiGhiQuaHanChoKhachVietNam()
    {
        await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));

        var rows = (await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), PageIndex = 1 })).Data!;

        rows.Single(x => x.FullName.Contains("Nguyễn", StringComparison.Ordinal)).DeclarationStatusText.Should().Contain("(quá hạn)");
        rows.Single(x => x.FullName.Contains("John", StringComparison.Ordinal)).DeclarationStatusText.Should().NotContain("(quá hạn)");
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_NA05_DemTheoGioNghiepVuCuaNgayD()
    {
        await SeedAsync();
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));

        var result = await _rig.Request().Overdue.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 20) }, CancellationToken.None);

        result.Issues.Single().Message.Should().Be("Còn 1 hồ sơ khai báo lưu trú quá hạn (1 khách Việt Nam, 0 khách nước ngoài, 0 chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày.");
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_PhongMoiCheckIn23h50_ChuaTinhThieuHoSo_NA31VaTheDem()
    {
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));
        _rig.SeedStay(1, "103", checkIn: new DateTime(2026, 11, 20, 23, 50, 0));   // nhận 23:50 ngày hệ thống 20/11 — chưa tròn 15 phút theo giờ nghiệp vụ (cuối ngày 23:59)
        var service = _rig.Request().Service;

        var na31 = await _rig.Request().Missing.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 20) }, CancellationToken.None);
        var counts = (await service.GetOverdueCountsAsync()).Data!;

        na31.Issues.Should().BeEmpty("giờ nghiệp vụ 23:59:59 trừ 15 phút = 23:44 < 23:50; theo đồng hồ máy (21/11 10:00) phòng đã «thiếu hồ sơ» từ lâu");
        counts.RoomsWithoutRecord.Should().Be(0);
    }

    [Fact]
    public async Task NgayHeThongTre1Ngay_PhongCheckIn14h_DaQua15Phut_NA31VaTheDemBaoThieuHoSo()
    {
        SetNow(new DateTime(2026, 11, 21, 10, 0, 0));
        _rig.SeedStay(1, "104");   // nhận 14:00 ngày 20/11
        var service = _rig.Request().Service;

        var na31 = await _rig.Request().Missing.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 20) }, CancellationToken.None);
        var counts = (await service.GetOverdueCountsAsync()).Data!;

        na31.Issues.Single().Message.Should().StartWith("Còn 1 phòng đang ở (chưa nhập khách) chưa có hồ sơ khai báo lưu trú.");
        counts.RoomsWithoutRecord.Should().Be(1);
    }

    /// <summary>Khách sạn chưa có ngày hệ thống: thẻ đếm so với giờ đồng hồ (NA-31 không chạy vì chưa có ngày để đóng).</summary>
    [Fact]
    public async Task ChuaCoNgayHeThong_TheDemPhongThieuHoSo_SoVoiGioDongHo()
    {
        _rig.SeedStay(1, "106");   // nhận 14:00 ngày 20/11
        _rig.SystemDate = null;

        SetNow(new DateTime(2026, 11, 20, 14, 14, 0));
        (await _rig.Request().Service.GetOverdueCountsAsync()).Data!.RoomsWithoutRecord.Should().Be(0);
        SetNow(new DateTime(2026, 11, 20, 14, 15, 0));
        (await _rig.Request().Service.GetOverdueCountsAsync()).Data!.RoomsWithoutRecord.Should().Be(1);
    }

    // ── Ca 2: đồng hồ bằng ngày hệ thống — cách tính cũ giữ nguyên ──

    [Fact]
    public async Task DongHoBangNgayHeThong_QuaHanTheoGioDongHo()
    {
        var (vn, foreign) = await SeedAsync();
        var service = _rig.Request().Service;

        SetNow(new DateTime(2026, 11, 20, 15, 0, 0));
        (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!.Should().BeEmpty("15:00 chưa tới hạn 23:00");

        SetNow(new DateTime(2026, 11, 20, 23, 30, 0));
        (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!.Select(x => x.Id).Should().Equal(vn);
        (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand { DeadlineState = 1 })).Data!.Select(x => x.Id).Should().Equal(foreign);
    }

    // ── Ca 3: đồng hồ chưa tới ngày hệ thống (đóng ngày sớm): mốc thực tế là giờ đồng hồ thật ⇒ so bằng giờ đồng hồ ──

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_SoBangGioDongHo_KhongCongThemMotNgay()
    {
        var (vn, _) = await SeedAsync();
        _rig.SystemDate = new DateTime(2026, 11, 21);   // đã Đóng ngày 20/11 từ trước nửa đêm
        SetNow(new DateTime(2026, 11, 20, 20, 0, 0));

        var overdue = (await _rig.Request().Service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!;

        overdue.Should().BeEmpty("20:00 ngày 20/11 chưa tới hạn 23:00; cộng cả ngày hệ thống (21/11 20:00) sẽ báo quá hạn sớm một ngày");
        (await _rig.Request().Service.GetByIdAsync(vn)).Data!.IsOverdue.Should().BeFalse();
    }

    // ── Ca 3 mở rộng: đồng hồ CHƯA tới ngày hệ thống ở mọi nơi so «bây giờ» (đổi ActualNow thành BusinessNow trần ⇒ các test dưới đỏ) ──

    /// <summary>Ngày hệ thống 21/11 (đã Đóng ngày 20/11 sớm) mà đồng hồ mới 20/11 23:30: khách Việt Nam (hạn 23:00 ngày 20/11) đã quá hạn, khách nước ngoài (hạn 02:00 ngày 21/11) CHƯA. Cộng cả ngày (BusinessNow trần) thì cả hai quá hạn.</summary>
    private async Task<(int Vietnam, int Foreign)> SeedClockBehindAsync()
    {
        var ids = await SeedAsync();
        _rig.SystemDate = new DateTime(2026, 11, 21);
        SetNow(new DateTime(2026, 11, 20, 23, 30, 0));
        return ids;
    }

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_Count_ChiDemHoSoQuaHanTheoGioDongHo()
    {
        await SeedClockBehindAsync();

        var counts = await _rig.Request().Service.CountAsync(new DeclarationSearchCommand { OverdueOnly = true });

        counts.Data!.Where(x => x.Status == EStayDeclarationStatus.Ready).Sum(x => x.Count).Should().Be(1, "chỉ khách Việt Nam quá hạn 23:00; khách nước ngoài còn tới 02:00 ngày 21/11 theo giờ đồng hồ");
    }

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_XuatTatCaDangBatQuaHan_ChiXuatHoSoQuaHanTheoGioDongHo()
    {
        var (vn, foreign) = await SeedClockBehindAsync();

        var all = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { SelectAllByFilter = true, OverdueOnly = true, RequestId = "bn-cb-1" });

        all.Data!.Batches.Single().RowCount.Should().Be(1);
        _rig.Column(vn, "Status").Should().Be("2", "Đã xuất");
        _rig.Column(foreign, "Status").Should().Be("1", "Sẵn sàng — chưa quá hạn theo giờ đồng hồ");
    }

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_DanhSachKhachLuuTru_ChiGhiQuaHanChoKhachVietNam()
    {
        await SeedClockBehindAsync();

        var rows = (await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), PageIndex = 1 })).Data!;

        rows.Single(x => x.FullName.Contains("Nguyễn", StringComparison.Ordinal)).DeclarationStatusText.Should().Contain("(quá hạn)");
        rows.Single(x => x.FullName.Contains("John", StringComparison.Ordinal)).DeclarationStatusText.Should().NotContain("(quá hạn)");
    }

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_NA05_DemTheoGioDongHo()
    {
        await SeedClockBehindAsync();

        var result = await _rig.Request().Overdue.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 21) }, CancellationToken.None);

        result.Issues.Single().Message.Should().Be("Còn 1 hồ sơ khai báo lưu trú quá hạn (1 khách Việt Nam, 0 khách nước ngoài, 0 chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày.");
    }

    [Fact]
    public async Task DongHoChuaToiNgayHeThong_NA31VaTheDem_MocTruMuoiLamPhutTinhTuGioDongHo()
    {
        await SeedClockBehindAsync();
        _rig.SeedStay(1, "105", checkIn: new DateTime(2026, 11, 20, 23, 20, 0));   // nhận 23:20 ngày 20/11: giờ đồng hồ 23:30 trừ 15 phút = 23:15 < 23:20 ⇒ chưa tính «thiếu hồ sơ»; cộng cả ngày thì 21/11 23:15 ≥ 20/11 23:20 ⇒ báo oan

        var na31 = await _rig.Request().Missing.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 21) }, CancellationToken.None);
        var counts = (await _rig.Request().Service.GetOverdueCountsAsync()).Data!;

        na31.Issues.Should().BeEmpty();
        counts.RoomsWithoutRecord.Should().Be(0);
    }

    // ── Hạn file xuất là GIỜ THẬT (R-07-02-22), không phải giờ nghiệp vụ của hồ sơ (review F6) ──

    [Fact]
    public async Task NgayHeThongTre_ChiTiet_LastExportCanDownload_TheoGioThatCuaHanFile()
    {
        var (vn, _) = await SeedAsync();
        var service = _rig.Request().Service;
        SetNow(new DateTime(2026, 11, 21, 1, 0, 0));   // ngày hệ thống vẫn 20/11
        (await service.ExportAsync(new DeclarationExportCommand { Ids = [vn], RequestId = "bn-f6" })).Status.Should().BeTrue();   // file giữ 4 giờ ⇒ hết hạn 05:00

        SetNow(new DateTime(2026, 11, 21, 3, 0, 0));
        (await service.GetByIdAsync(vn)).Data!.LastExport!.CanDownload.Should().BeTrue("03:00 chưa tới 05:00");

        SetNow(new DateTime(2026, 11, 21, 9, 0, 0));
        (await service.GetByIdAsync(vn)).Data!.LastExport!.CanDownload.Should().BeFalse("đã quá 05:00 giờ thật; so theo giờ nghiệp vụ (cuối ngày hệ thống 20/11) thì nút Tải hiện nhưng bấm báo hết hạn");
    }

    // ── NA-05 / NA-31 KHÔNG chạy ở Rà soát dữ liệu (chốt hiện trạng: cột «Rà soát» = Không) ──

    [Fact]
    public void NA05VaNA31_KhongThuocRaSoat_KhongChayVoiNgayQuaKhu()
    {
        NightAuditScanCatalog.KindOf("NA-05").Should().Be(NightAuditScanKind.None);
        NightAuditScanCatalog.KindOf("NA-31").Should().Be(NightAuditScanKind.None);
        ((INightAuditCheck)_rig.Request().Overdue).SupportsScan.Should().BeFalse("nếu sau này bật Rà soát cho NA-05, ngữ cảnh Scan mang BusinessDate quá khứ và Now thật: phải chốt «đếm tại cuối ngày D» hay «đếm tại giờ chạy» TRƯỚC (nay công thức = cuối ngày D) và thêm test");
        ((INightAuditCheck)_rig.Request().Missing).SupportsScan.Should().BeFalse();
    }
}
