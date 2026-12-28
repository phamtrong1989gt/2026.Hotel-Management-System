using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.OperationsReport;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Bảy báo cáo vận hành ra được PDF (sáu báo cáo có nút In; Kiểm soát nội bộ xem ở màn «Báo cáo»).</summary>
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
    [InlineData(EOperationsReportKind.InternalControl, false)]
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
    public async Task KiemSoatNoiBo_HaiBangNhuHaiPhanCuaMan_MoiBangMotDongTong_CoGhiChuNghiaCuaDau()
    {
        var command = Command(EOperationsReportKind.InternalControl);
        command.FromDate = new DateTime(2026, 10, 1);
        var print = await _rig.Request().Service.Print(command);
        var data = print.Data.InternalControl!;
        var stock = data.StockRows[0];
        (stock.DecreaseCount, stock.DecreaseValue, stock.IncreaseCount, stock.IncreaseValue) = (2, 30_000m, 4, 50_000m);   // bốn số khác nhau để tráo cột là lộ

        var document = PmsReportDocuments.Operations(print.Data, command, ReportPdfFields.Load);

        document.Tables.Select(x => x.Title).Should().Equal("Đền bù và điều chỉnh", "Điều chỉnh kiểm kê");
        document.Tables[0].Rows.Where(x => !x.Bold).Select(x => x.Cells[0]).Should().Equal(data.Rows.Select(x => x.Label));
        document.Tables[1].Rows.Where(x => !x.Bold).Should().HaveCount(data.StockRows.Count).And.NotBeEmpty();
        foreach (var table in document.Tables) table.Rows.Should().ContainSingle(x => x.Bold).Which.Cells[0].Should().Be("Tổng");
        var total = data.Total;
        document.Tables[0].Rows[^1].Cells.Skip(1).Should().Equal(new object?[]
        {
            total.CompensationCount, total.CompensationTotal, total.CompensationNet, total.AdjustmentCount, total.AdjustmentTotal, total.AdjustmentNet, total.Deduction, total.RoomRevenue, total.Percent,
        }.Select(x => ReportValueText.Of(x)), "đúng cột, đúng thứ tự của tệp Xuất");
        document.Tables[1].Columns.Select(x => x.Title).Should().Equal("Người lập phiếu", "Người duyệt", "Tuần từ", "Số dòng giảm tồn", "Giá trị giảm tồn", "Số dòng tăng tồn", "Giá trị tăng tồn");
        document.Tables[1].Rows[0].Cells.Should().Equal(
            stock.Label, stock.ResolvedUserName, stock.WeekStart!.Value.ToString("dd/MM/yyyy"), "2", "30.000", "4", "50.000");
        document.Notes.Should().Equal(OperationsReportRules.MsgInternalControlNote, "Cột điều chỉnh: số dương là giảm doanh thu, số âm là tăng doanh thu.");
        document.Landscape.Should().BeTrue("mười cột cần khổ ngang");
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
