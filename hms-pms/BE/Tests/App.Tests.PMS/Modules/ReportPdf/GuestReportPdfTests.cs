using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.GuestReport;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Sáu báo cáo khách ra PDF.</summary>
public sealed class GuestReportPdfTests : IDisposable
{
    private readonly GuestReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static GuestReportOutputCommand Command(EGuestReportKind kind) => new() { Report = kind, FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today };

    [Theory]
    [InlineData(EGuestReportKind.GuestsByNationality)]
    [InlineData(EGuestReportKind.CancelNoShow)]
    [InlineData(EGuestReportKind.StayLength)]
    [InlineData(EGuestReportKind.ServiceUsage)]
    [InlineData(EGuestReportKind.GuestPayments)]
    [InlineData(EGuestReportKind.Orders)]
    public async Task DungDuocChungTu_DungHinh(EGuestReportKind kind)
    {
        var command = Command(kind);
        var print = await _rig.Request().Service.Print(command);
        print.Status.Should().BeTrue(print.Message);

        var document = PmsReportDocuments.Guest(print.Data, command.ViewMode, ReportPdfFields.Load);

        ReportPdfFields.AssertWellFormed(document);
        document.Tables[0].Rows.Should().NotBeEmpty();
        document.Title.Should().Be(print.Data.Header.ReportName.ToUpperInvariant());
    }

    [Fact]
    public async Task ThanhToan_BaBang_HangTongInDam_KhongLapGhiChuThanhDong()
    {
        var command = Command(EGuestReportKind.GuestPayments);
        var print = await _rig.Request().Service.Print(command);

        var document = PmsReportDocuments.Guest(print.Data, command.ViewMode, ReportPdfFields.Load);

        document.Tables.Select(x => x.Title).Should().Equal("Theo hình thức thanh toán", "Tiền mặt theo ca", "Giao dịch");
        document.Tables[0].Rows[^1].Bold.Should().BeTrue();
        document.Tables[1].Rows[^1].Bold.Should().BeTrue();
        document.Tables[2].Rows.Should().HaveCount(4).And.OnlyContain(x => !x.Bold);
        document.Tables.SelectMany(t => t.Rows).SelectMany(r => r.Cells).Should().NotContain(print.Data.Header.Notes);
        document.Notes.Should().Equal(print.Data.Header.Notes);
    }

    [Fact]
    public async Task DichVu_GiuDongSanPhamCon()
    {
        var command = Command(EGuestReportKind.ServiceUsage);
        var print = await _rig.Request().Service.Print(command);

        var document = PmsReportDocuments.Guest(print.Data, command.ViewMode, ReportPdfFields.Load);

        var cells = document.Tables[0].Rows.SelectMany(r => r.Cells).ToList();
        cells.Should().Contain("  · Coca").And.Contain("  · Nước suối");
        document.Tables[0].Rows[^1].Bold.Should().BeTrue();
    }

    [Fact]
    public async Task DichVu_DongSanPhamCon_KhongInSo0Thua()
    {
        var command = Command(EGuestReportKind.ServiceUsage);
        var print = await _rig.Request().Service.Print(command);

        var document = PmsReportDocuments.Guest(print.Data, command.ViewMode, ReportPdfFields.Load);

        var children = document.Tables[0].Rows.Where(r => r.Cells.Any(c => c.StartsWith("  · "))).ToList();
        children.Should().HaveCount(2);
        children.SelectMany(r => r.Cells).Should().NotContain("0", "dòng sản phẩm chỉ có tên, số lượng, đơn giá, thành tiền; các ô tiền khác để trống");
    }

    [Fact]
    public async Task KhachTheoQuocTich_CoBangTongHop()
    {
        var command = Command(EGuestReportKind.GuestsByNationality);
        var print = await _rig.Request().Service.Print(command);

        var document = PmsReportDocuments.Guest(print.Data, command.ViewMode, ReportPdfFields.Load);

        document.Tables.Should().HaveCount(2);
        document.Tables[1].Title.Should().Be("Tổng hợp");
        document.Tables[1].Rows.Select(r => r.Cells[0]).Should().Contain(["Khách trong nước", "Khách nước ngoài", "Tổng số khách"]);
    }
}
