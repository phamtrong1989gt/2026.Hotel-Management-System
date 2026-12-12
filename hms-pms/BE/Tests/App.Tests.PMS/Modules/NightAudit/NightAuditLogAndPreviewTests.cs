using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// F-11-04 Nhật ký (lọc, sắp, đếm chip, IDOR khách sạn khác, <c>HighWarningCount</c> tính từ <c>CheckSummary</c>) và bản lưu tạm xem trước 60 phút (R-11-02-7: đổi trang đọc bản tạm; mã lượt hết hạn / lạ ⇒ chạy lại, <c>Restarted</c>).
/// </summary>
public sealed class NightAuditLogAndPreviewTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedLog(int hotelId, string date, int action, string? summary = null, int? checkCount = null, string? note = "lý do")
        => _rig.Base.SeedRaw("NightAuditLog", ("HotelId", hotelId), ("Date", date + " 00:00:00"), ("Action", action), ("UserId", 501), ("CreatedDate", date + " 23:00:00"), ("Note", note),
            ("CheckCount", checkCount), ("WarningCount", checkCount is null ? null : 3), ("CheckSummary", summary));

    [Fact]
    public async Task DanhSach_LocNgayVaLoai_SapIdGiam_HighWarningTuSummary()
    {
        SeedLog(1, "2026-11-18", 0, "NA-34:H:2::;NA-04:W:1:u7=1:", 35);
        SeedLog(1, "2026-11-18", 1);
        SeedLog(1, "2026-11-19", 0, null, null);   // Close cũ chưa có dữ liệu kiểm
        SeedLog(2, "2026-11-19", 0, "NA-34:H:9::", 35);   // khách sạn khác — không thấy
        var service = _rig.Request().Service;

        var all = await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand());
        var closeOnly = await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand { ActionFilter = 0, FromDate = new DateTime(2026, 11, 18), ToDate = new DateTime(2026, 11, 18) });
        var counts = await service.CountByAction(new NightAuditLogSearchPagedCommand { ActionFilter = 1 });

        all.Data.Should().HaveCount(3);
        all.Data.Select(x => x.Id).Should().BeInDescendingOrder();
        closeOnly.Data.Should().ContainSingle();
        closeOnly.Data[0].HighWarningCount.Should().Be(2);
        closeOnly.Data[0].HasCheckData.Should().BeTrue();
        all.Data.Single(x => x.Date == new DateTime(2026, 11, 19)).HasCheckData.Should().BeFalse();
        counts.Data.All.Should().Be(3);
        counts.Data.Close.Should().Be(2);
        counts.Data.Reopen.Should().Be(1);
    }

    [Fact]
    public async Task DanhSach_BoLocSai_TuChoi_KhongDoc()
    {
        var service = _rig.Request().Service;

        var range = await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand { FromDate = new DateTime(2026, 11, 20), ToDate = new DateTime(2026, 11, 19) });
        var action = await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand { ActionFilter = 3 });
        var empty = await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand());

        range.Status.Should().BeFalse();
        range.Message.Should().Be("Từ ngày không được lớn hơn Đến ngày.");
        action.Message.Should().Be("Bộ lọc không hợp lệ.");
        empty.Message.Should().Be("Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào.");
    }

    [Fact]
    public async Task XemMotDong_TachTomTat_KhachSanKhacBiChan()
    {
        SeedLog(1, "2026-11-18", 0, "NA-12:R:3:u7=2,khac=1:lý do: có dấu hai chấm;BADPART", 35);
        SeedLog(2, "2026-11-18", 0, "NA-34:H:1::", 35);
        var service = _rig.Request().Service;
        var mine = (await service.SearchPagedAsync(new NightAuditLogSearchPagedCommand())).Data.Single();
        var otherId = (int)_rig.Count("SELECT MAX(Id) FROM \"NightAuditLog\" WHERE HotelId = 2");

        var detail = await service.GetById(mine.Id);
        var other = await service.GetById(otherId);

        detail.Data.SummaryLines.Should().HaveCount(2);
        detail.Data.SummaryLines[0].Reason.Should().Be("lý do: có dấu hai chấm");
        detail.Data.SummaryLines[0].ByUser.Select(x => (x.Key, x.Count)).Should().Equal(("u7", 2), ("khac", 1));
        detail.Data.SummaryLines[1].Parsed.Should().BeFalse();
        detail.Data.SummaryLines[1].Raw.Should().Be("BADPART");
        other.Status.Should().BeFalse();   // H1: Id khách sạn khác ⇒ 403 (bộ lọc ghi vi phạm), không trả dữ liệu
        other.Data.Should().BeNull();
    }

    [Fact]
    public async Task XemTruoc_MotKiemTraXenNhieuMaVuong_XepLienTheoMa_GiuThuTuTrongMa()
    {
        var mixed = new[] { "B", "A", "B", "A" }.Select((code, i) => new NightAuditIssue(code, "v" + i, NightAuditIssueLevel.Block)).ToList();
        var check = new StubNightAuditCheck("NA-97", "MOD-97", result: _ => NightAuditCheckResult.From(mixed));

        var preview = await _rig.Request(extra: [check]).Service.PreviewClose(new NightAuditIssueQuery { PageSize = 50 });

        preview.Data.Issues.Where(x => x.CheckCode == "NA-97").Select(x => x.Message).Should().Equal("v1", "v3", "v0", "v2");
    }

    [Fact]
    public async Task XemTruoc_DoiTrangDocBanTam_MaLuotHetHan_ChayLai()
    {
        var many = Enumerable.Range(1, 250).Select(i => new NightAuditIssue("NHAC", "nhắc " + i, NightAuditIssueLevel.Warning, "G" + i)).ToList();
        var check = new StubNightAuditCheck("NA-97", "MOD-97", result: _ => NightAuditCheckResult.From(many));
        var request = _rig.Request(extra: [check]);

        var first = await request.Service.PreviewClose(new NightAuditIssueQuery { PageSize = 50 });
        var page3 = await request.Service.CloseIssues(new NightAuditIssueQuery { PreviewRunId = first.Data.PreviewRunId, PageIndex = 4, PageSize = 50, Module = "MOD-97" });
        var expired = await request.Service.CloseIssues(new NightAuditIssueQuery { PreviewRunId = "khong-con", PageIndex = 2 });

        first.Data.Issues.Should().HaveCount(50);
        first.Data.Issues[0].CheckTotal.Should().Be(250);
        first.Data.Issues[0].CheckDetailCount.Should().Be(NightAuditCheckResult.MaxDetailRows);
        page3.Data.Restarted.Should().BeFalse();
        page3.Data.Total.Should().Be(NightAuditCheckResult.MaxDetailRows);
        page3.Data.Items.Should().HaveCount(50);
        check.Seen.Should().HaveCount(2);   // PreviewClose + lần chạy lại vì mã lượt lạ — đổi trang KHÔNG chạy lại
        expired.Data.Restarted.Should().BeTrue();
        expired.Data.PreviewRunId.Should().NotBe(first.Data.PreviewRunId);
    }

    [Fact]
    public async Task XemTruoc_BanTamTheoNguoiDung_NguoiKhacKhongDocDuoc()
    {
        var first = await _rig.Request(userId: 501).Service.PreviewClose(new NightAuditIssueQuery());

        var other = await _rig.Request(userId: 502).Service.CloseIssues(new NightAuditIssueQuery { PreviewRunId = first.Data.PreviewRunId });

        other.Data.Restarted.Should().BeTrue();
    }

    [Fact]
    public async Task XemTruoc_KhachSanChuaCoNgayHeThong_KhoaDongNgay()
    {
        var result = await _rig.Request(departmentId: RoomServiceRig.Dept2).Service.PreviewClose(new NightAuditIssueQuery());

        result.Data.HasBusinessDate.Should().BeFalse();
        result.Data.CanClose.Should().BeFalse();
        result.Data.Message.Should().Be("Khách sạn chưa có ngày hệ thống");
    }

    [Fact]
    public void ENightAuditAction_GiaTriCoDinh()
    {
        ((byte)ENightAuditAction.Close).Should().Be(0);
        ((byte)ENightAuditAction.Reopen).Should().Be(1);
        ((byte)ENightAuditAction.SetDate).Should().Be(2);
    }
}
