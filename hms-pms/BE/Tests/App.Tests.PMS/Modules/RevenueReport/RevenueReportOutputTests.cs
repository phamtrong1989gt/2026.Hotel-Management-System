using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Xuất / In (LF-M15-02; R-15-01-37…40; OQ-M15-021): nhật ký lõi ghi TRƯỚC khi dựng tệp; không ghi được ⇒ không tệp; vượt trần ⇒ không tệp, không nhật ký; nhật ký chỉ có bộ lọc bằng MÃ + số dòng; In trả đầu báo cáo + mọi dòng.
/// </summary>
public sealed class RevenueReportOutputTests : IDisposable
{
    private readonly RevenueReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static RevenueReportOutputCommand Adr() => new() { Report = ERevenueReportKind.Adr, FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today };

    [Fact]
    public async Task Xuat_GhiNhatKyTruoc_RoiDungTep_MoiDongVaHangTong()
    {
        var request = _rig.Request();
        var before = _rig.Logs();

        var result = await request.Service.Export(Adr());

        result.Status.Should().BeTrue(result.Message);
        request.Journal.Should().Equal("log", "export");
        (_rig.Logs() - before).Should().Be(1);
        var call = request.Export.Invocations.Should().ContainSingle().Subject;
        call.Arguments[1].Should().Be("RevenueReport/Adr");
        ((IReadOnlyList<RevenueReportAdrRowDTO>)call.Arguments[0]!).Should().HaveCount(5, "4 ngày + hàng Tổng");
        var action = (string)request.Log.Invocations.Single().Arguments[2]!;
        action.Should().Contain("M15-F02-EXPORT").And.Contain("4 dòng").And.NotContain("Người đặt");
    }

    [Fact]
    public async Task Xuat_KhongGhiDuocNhatKy_KhongTaoTep()
    {
        var request = _rig.Request(failLog: true);

        var result = await request.Service.Export(Adr());

        result.Status.Should().BeFalse();
        result.Message.Should().Be(RevenueReportRules.MsgLogFailed);
        request.Export.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task Xuat_NightAudit_TrangTinhGiaoDich_KhongCotGhiChu()
    {
        var request = _rig.Request();
        var result = await request.Service.Export(new RevenueReportOutputCommand { Report = ERevenueReportKind.NightAudit, Date = RevenueReportRig.From.AddDays(2) });

        result.Status.Should().BeTrue(result.Message);
        var call = request.Export.Invocations.Single();
        call.Arguments[1].Should().Be("RevenueReport/NightAudit");
        ((IReadOnlyList<RevenueReportTransactionRowDTO>)call.Arguments[0]!).Should().HaveCount(6).And.OnlyContain(x => x.Note == null);
    }

    [Fact]
    public async Task In_TraDauBaoCao_VaMoiDong()
    {
        var before = _rig.Logs();
        var result = await _rig.Request().Service.Print(Adr());

        result.Status.Should().BeTrue(result.Message);
        result.Data.Header.ReportName.Should().Be("Báo cáo ADR");
        result.Data.Header.HotelName.Should().Be("Khách sạn 1");
        result.Data.Header.CompanyReportTitle1.Should().Be("Công ty 1");
        result.Data.Adr!.Rows.Should().HaveCount(4);
        result.Data.Occupancy.Should().BeNull();
        (_rig.Logs() - before).Should().Be(1);
    }

    [Fact]
    public async Task In_VuotTran2000Dong_KhongBanIn_KhongNhatKy()
    {
        // 2.001 đối tác mới, mỗi đối tác một đơn có doanh thu ngày D ⇒ Theo đối tác có 2.004 dòng đối tác > 2.000.
        _rig.Clone("Partner", _rig.PartnerCty, 2_001, ("Code", "'P' || i"), ("Name", "'Đối tác ' || i"));
        _rig.Clone("Reservation", _rig.R2, 2_001, ("BookingReference", "'BX-' || i"), ("PartnerId", "(SELECT p.Id FROM \"Partner\" p WHERE p.Code = 'P' || i)"));
        var txId = (int)_rig.Base.Count("SELECT MIN(Id) FROM \"Transaction\" WHERE HotelId = 1 AND DateSystem LIKE '2026-11-21%'");
        _rig.Clone("Transaction", txId, 2_001, ("ReservationId", "(SELECT r.Id FROM \"Reservation\" r WHERE r.BookingReference = 'BX-' || i)"));
        var before = _rig.Logs();
        var request = _rig.Request();

        var result = await request.Service.Print(new RevenueReportOutputCommand
        {
            Report = ERevenueReportKind.RevenueBySource, FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today, ViewMode = 1,
        });

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc");
        _rig.Logs().Should().Be(before, "vượt trần ⇒ KHÔNG ghi nhật ký");
        request.Log.Invocations.Should().BeEmpty();

        var view = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today, ViewMode = 1, PageSize = 100 });
        view.Data.TotalRows.Should().Be(2_004, "màn vẫn xem được, phân trang ở máy chủ");
        view.Data.Rows.Count(x => x.Level == 1).Should().Be(100);
    }
}
