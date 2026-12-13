using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Sửa theo review #24 đợt 3 (A-138): (1) kiểm MOD-07 <c>KHAI_BAO_CO_DU_LIEU</c> ở GATE-06 CHỈ cho Sửa ngày hệ thống — có hồ sơ khai báo mang ngày đến từ FromDate ⇒ chặn; lỗi thời / trước FromDate /
/// khách sạn 2 ⇒ đi qua; Mở lại ngày không áp; (2) module chưa đăng ký kiểm GATE-06 (vd Kho) ⇒ CẢNH BÁO kiểu NA-32, không chặn; (4) câu GATE_BLOCKED của Mở lại ngày khi xem trước lại không thấy chặn.
/// Giàn: ngày hệ thống 21/11/2026, đồng hồ 22/11/2026 02:00.
/// </summary>
public sealed class NightAuditSetDateGateTests : IDisposable
{
    private static readonly DateTime D = NightAuditCloseRig.Today;
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static SetDateCommand Cmd(DateTime newDate, string requestId = "set-g") => new() { NewDate = newDate, ExpectedDate = D, RequestId = requestId, Note = "nhập sai ngày bắt đầu" };

    private long SetDateRows() => _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE Action = 2");

    [Fact]
    public async Task CoHoSoKhaiBaoTuFromDate_ChanSuaNgay_KhongGhi()
    {
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddHours(14));
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddHours(15));
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddHours(16), obsolete: true);   // lỗi thời: KHÔNG vào tổng N
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddDays(-1).AddHours(23));   // trước FromDate: KHÔNG vào tổng N

        var preview = (await _rig.Request(declaration: true).Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;
        var result = await _rig.Request(declaration: true).Service.SetDate(Cmd(D.AddDays(1)));

        preview.CanSetDate.Should().BeFalse();
        var issue = preview.Issues.Should().ContainSingle(x => x.IssueCode == DeclarationSetDateCheck.IssueCode).Subject;
        issue.Level.Should().Be("BLOCK");
        issue.Message.Should().StartWith("Đã có 2 hồ sơ khai báo lưu trú mang ngày đến từ 21/11/2026; không sửa được ngày hệ thống. Đơn ");
        issue.Message.Should().EndWith(": 2 hồ sơ, ngày đến sớm nhất 21/11/2026.");
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        SetDateRows().Should().Be(0);
        _rig.BusinessDate().Should().Be(D);
    }

    [Theory]
    [InlineData(true, 0)]    // lỗi thời ⇒ không tính
    [InlineData(false, -1)]  // ngày đến trước FromDate
    public async Task HoSoKhongTinh_DiQua(bool obsolete, int dayOffset)
    {
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddDays(dayOffset).AddHours(14), obsolete);

        var result = await _rig.Request(declaration: true).Service.SetDate(Cmd(D.AddDays(1)));

        result.Status.Should().BeTrue(result.Message);
        SetDateRows().Should().Be(1);
    }

    [Fact]
    public async Task HoSoCuaKhachSan2_KhongAnhHuong()
    {
        var (other, _) = _rig.Folio.SeedOtherBooking(2, "KS2-001");
        _rig.SeedDeclaration(2, other, D.AddHours(14));

        var result = await _rig.Request(declaration: true).Service.SetDate(Cmd(D.AddDays(1)));

        result.Status.Should().BeTrue(result.Message);
    }

    [Fact]
    public async Task MoLaiNgay_KhongApKiemKhaiBao()
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-d"));
        closed.Status.Should().BeTrue(closed.Message);
        _rig.SeedDeclaration(1, _rig.Folio.Reservation, D.AddDays(1).AddHours(9));

        var preview = (await _rig.Request(declaration: true).Service.PreviewReopen(new NightAuditIssueQuery())).Data;

        preview.Issues.Should().NotContain(x => x.IssueCode == DeclarationSetDateCheck.IssueCode);
        preview.Checks.Single(x => x.CheckCode == DeclarationSetDateCheck.IssueCode).Status.Should().Be(NightAuditCheckOutcome.StatusPass);
    }

    [Fact]
    public async Task ModuleChuaDangKyKiemGate06_CanhBao_KhongChan()   // A-138 (2)
    {
        var preview = (await _rig.Request(declaration: true).Service.PreviewSetDate(new NightAuditSetDateQuery { NewDate = D.AddDays(1) })).Data;

        var warnings = preview.Issues.Where(x => x.CheckCode == NightAuditRules.CheckSetDateRegistration).ToList();
        warnings.Should().OnlyContain(x => x.Level == "WARN");
        warnings.Should().Contain(x => x.Message.StartsWith("Chưa kiểm dữ liệu của Kho từ ngày 21/11/2026", StringComparison.Ordinal));
        warnings.Should().NotContain(x => x.Message.Contains("Hoá đơn điện tử", StringComparison.Ordinal), "hoá đơn điện tử không liên quan đóng ngày");
        warnings.Should().NotContain(x => x.Message.Contains("Khai báo lưu trú", StringComparison.Ordinal) || x.Message.Contains("Folio", StringComparison.Ordinal) || x.Message.Contains("Đặt phòng", StringComparison.Ordinal));
        preview.CanSetDate.Should().BeTrue(preview.Message);
        preview.BlockCount.Should().Be(0);
        var result = await _rig.Request(declaration: true).Service.SetDate(Cmd(D.AddDays(1)));
        result.Status.Should().BeTrue(result.Message);
    }

    [Fact]
    public async Task MoLaiNgay_GateBlocked_XemTruocLaiKhongThayChan_CauTheoSoVuongChan()   // review đợt 3 (4)
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-r"));
        closed.Status.Should().BeTrue(closed.Message);
        INightAuditCheck[] onlyCommit =
        [
            new StubNightAuditCheck("TEST_CHAN_KHI_GHI", "MOD-08", NightAuditGate.Reopen,
                ctx => ctx.Mode == NightAuditCheckMode.Commit ? StubNightAuditCheck.One("GIAO_DICH_NGAY_MOI", NightAuditIssueLevel.Block)(ctx) : NightAuditCheckResult.Pass()),
        ];
        var preview = (await _rig.Request(extra: onlyCommit).Service.PreviewReopen(new NightAuditIssueQuery())).Data;

        var result = await _rig.Request(extra: onlyCommit).Service.ReopenDay(new ReopenDayCommand { ExpectedDate = preview.BusinessDate, ExpectedLogId = preview.ExpectedLogId, RequestId = "reopen-msg", Note = "nhập nhầm" });

        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Message.Should().Be("Không thể mở lại ngày 21/11/2026: còn 1 vướng.");
        result.Data.BlockCount.Should().Be(1);
    }
}
