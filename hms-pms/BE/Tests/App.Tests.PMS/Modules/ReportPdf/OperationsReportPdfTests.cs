using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.OperationsReport;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Sáu báo cáo vận hành có nút In ra PDF.</summary>
public sealed class OperationsReportPdfTests : IDisposable
{
    private readonly OperationsReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static OperationsReportOutputCommand Command(EOperationsReportKind kind, bool groupByReservation = false) => new()
    {
        Report = kind, GroupByReservation = groupByReservation,
        FromDate = new DateTime(2026, 11, 1), ToDate = OperationsReportRig.Today,
        Date = kind == EOperationsReportKind.DailyFlash ? OperationsReportRig.Yesterday : null,
    };

    [Theory]
    [InlineData(EOperationsReportKind.GuestLedger, false)]
    [InlineData(EOperationsReportKind.CityLedger, false)]
    [InlineData(EOperationsReportKind.Deposit, false)]
    [InlineData(EOperationsReportKind.ArrivalDeparture, false)]
    [InlineData(EOperationsReportKind.ArrivalDeparture, true)]
    [InlineData(EOperationsReportKind.DailyFlash, false)]
    [InlineData(EOperationsReportKind.Stock, false)]
    public async Task DungDuocChungTu_DungHinh(EOperationsReportKind kind, bool groupByReservation)
    {
        var command = Command(kind, groupByReservation);
        var print = await _rig.Request().Service.Print(command);
        print.Status.Should().BeTrue(print.Message);

        var document = PmsReportDocuments.Operations(print.Data, command, ReportPdfFields.Load);

        ReportPdfFields.AssertWellFormed(document);
        document.Tables.SelectMany(t => t.Rows).Should().NotBeEmpty();
        document.Title.Should().Be(print.Data.Header.ReportName.ToUpperInvariant());
    }

    [Fact]
    public async Task BaoCaoNhanh_MotBang_KhoiLaDongDam_DuDongNhuExcel()
    {
        var command = Command(EOperationsReportKind.DailyFlash);
        var print = await _rig.Request().Service.Print(command);
        var lines = OperationsReportService.FlashLines(print.Data.DailyFlash!);
        lines.Should().Contain(x => x.Block == "Doanh thu" && x.Label == "Tiền DV", "D12 (review UX 2026-12-24): một dòng Tiền DV như màn");
        lines.Should().NotContain(x => x.Label.StartsWith("Trong đó: ", StringComparison.Ordinal) || x.Label == "Tổng doanh thu");

        var document = PmsReportDocuments.Operations(print.Data, command, ReportPdfFields.Load);

        var table = document.Tables.Should().ContainSingle().Subject;
        table.Rows.Where(x => x.Bold).Select(x => x.Cells[0]).Should().Equal(lines.Select(x => x.Block).Distinct().Where(x => x != "Cảnh báo"));
        table.Rows.Count(x => !x.Bold).Should().Be(lines.Count);
        document.FontSize.Should().Be(9, "R-15-07-26: in vừa một trang khổ dọc");
    }
}
