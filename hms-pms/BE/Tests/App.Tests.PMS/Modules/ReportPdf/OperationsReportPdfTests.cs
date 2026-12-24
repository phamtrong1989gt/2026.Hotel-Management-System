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

}
