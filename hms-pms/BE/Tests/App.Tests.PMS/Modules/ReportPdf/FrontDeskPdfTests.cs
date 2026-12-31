using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Tests.PMS.Modules.Declaration;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Shift;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PTCore.Domain.Core;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Ba bản in ở quầy ra PDF (phiếu thanh toán Folio · bàn giao ca · danh sách khách giao công an): cùng dữ liệu, cùng luật chặn và nhật ký với đường cũ.</summary>
public sealed class FrontDeskPdfTests
{
    private readonly Mock<IPmsReportPrinter> _printer = new(MockBehavior.Strict);
    private ReportDocument? _built;
    private string? _fileName;
    private string? _slot;

    private IPmsReportPrinter Printer()
    {
        _printer.Setup(x => x.RenderAsync(It.IsAny<Func<ReportDocument>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<Func<ReportDocument>, string, CancellationToken>((build, name, _) => (_built, _fileName) = (build(), name))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.pdf", Content = [37, 80] }));
        _printer.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<Func<ReportDocument>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Func<ReportDocument>, string, CancellationToken>((slot, build, name, _) => (_slot, _built, _fileName) = (slot, build(), name))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.pdf", Content = [37, 80] }));
        return _printer.Object;
    }

    private static T Http<T>(T controller) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controller;
    }

    /// <summary>Khối không có dòng là hợp lệ (mẫu chung in «Không có dữ liệu»), chỉ cần mỗi dòng đủ ô.</summary>
    private static void AssertCells(ReportDocument document)
        => document.Tables.Should().NotBeEmpty().And.OnlyContain(table => table.Rows.All(row => row.Cells.Count == table.Columns.Count));

    private static IEnumerable<string> Titles(ReportDocument document) => document.Tables.Select(x => x.Title ?? string.Empty);

    [Fact]
    public async Task PhieuFolio_CoNoiDungVaGhiMotLanIn()
    {
        using var rig = new FolioRig();
        rig.SeedTransaction(rig.Reservation, rig.Room, rig.WaterService, 1_155_000m);
        var request = rig.Request(FolioRig.Owner);
        var controller = Http(new FolioController(request.Service));

        var result = await controller.ReceiptPdf(new LogFolioReceiptPrintCommand { ReservationId = rig.Reservation, FolioKey = rig.Room }, Printer(), default);

        result.Status.Should().BeTrue(result.Message + request.Errors);
        _fileName.Should().Be("PhieuThanhToan");
        _slot.Should().Be(PmsReportPrintSlots.ReceiptSlot, "nút in phiếu đi qua vị trí in để khách sạn có bản riêng thì in bản đó");
        controller.Response.Headers.CacheControl.ToString().Should().Be("no-store");
        ReportPdfFields.AssertWellFormed(_built!);
        _built!.Title.Should().Be("PHIẾU THANH TOÁN");
        _built.Subtitle.Should().MatchRegex(@"^Phiếu này không có giá trị hoá đơn · In lúc \d{2}/\d{2}/\d{4} \d{2}:\d{2}$", "giờ in nằm ở dòng phụ");
        _built.Totals.Select(x => x.Label).Should().Equal(["Tiền dịch vụ", "Phải thanh toán", "Còn phải trả"]);
        _built.Totals[^1].Value.Should().Be("1.155.000");
        _built.Tables[0].Rows.Where(x => !x.Bold).Select(x => x.Cells.Last()).Should().Contain("1.155.000");
    }

    [Fact]
    public async Task PhieuFolio_KhongCoGiaoDich_TuChoi_KhongDungTep_KhongGhiIn()
    {
        using var rig = new FolioRig();
        var request = rig.Request(FolioRig.Owner);

        var result = await Http(new FolioController(request.Service))
            .ReceiptPdf(new LogFolioReceiptPrintCommand { ReservationId = rig.Reservation, FolioKey = rig.Room }, _printer.Object, default);

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull();
        _printer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BanGiaoCa_ChuCaCuaCaChuaDong_KhongLoSoKyVong_QuanLyThayDuKhoiVaPhuLuc()
    {
        using var rig = new ShiftRig();
        var shiftId = await rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        rig.Transaction(shiftId, -300_000m);

        var owner = await Http(new ShiftController(rig.Request(ShiftRig.Owner).Service))
            .ReportPdf(new ShiftReportPdfCommand { Id = shiftId, WithAppendix = true }, Printer(), default);

        owner.Status.Should().BeTrue(owner.Message);
        _fileName.Should().Be($"BaoCaoBanGiaoCa_{shiftId}");
        AssertCells(_built!);
        Titles(_built!).Should().Equal(["Tiền mặt"], "số bị ẩn thì không có khối 3, 4, 5 và phụ lục, kể cả khi xin in kèm");
        _built!.Tables[0].Rows.Single(x => x.Cells[0] == "Kỳ vọng").Cells[1].Should().Be("ẩn tới khi đóng ca");
        _built.Tables[0].Rows.SelectMany(x => x.Cells).Should().NotContain("1.300.000");
        _built.Subtitle.Should().Be("Bản tạm, ca chưa đóng");
        _built.Title.Should().Be("BÁO CÁO BÀN GIAO CA", "tiêu đề không mang số ca (A-226)");
        _built.Info.Should().Contain(x => x.Label == "Mã ca" && x.Value == shiftId.ToString(), "mã ca vẫn in, có nhãn, ở dòng thông tin (R-10-05-10)");

        var manager = await Http(new ShiftController(rig.Request(ShiftRig.Manager).Service))
            .ReportPdf(new ShiftReportPdfCommand { Id = shiftId, WithAppendix = true }, Printer(), default);

        manager.Status.Should().BeTrue(manager.Message);
        AssertCells(_built!);
        Titles(_built!).Should().Contain(["Theo phương thức thanh toán", "Theo ngày kinh doanh", "Nộp quỹ", "Chi tiền mặt", "Sửa tiền đầu ca", "Danh sách giao dịch của ca"]);
        _built!.Tables[0].Rows.Single(x => x.Cells[0] == "Kỳ vọng").Cells[1].Should().Be("1.300.000");
        _built.Signatures.Should().Equal(["Người giao ca", "Người nhận ca", "Quản lý"]);
    }

    [Fact]
    public async Task BanGiaoCa_PhuLucNhieuTrang_NapHet_KhongXinThiKhongCo()
    {
        using var rig = new ShiftRig();
        var shiftId = await rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        for (var i = 0; i < 51; i++) rig.Transaction(shiftId, -1_000m);
        var controller = Http(new ShiftController(rig.Request(ShiftRig.Manager).Service));

        await controller.ReportPdf(new ShiftReportPdfCommand { Id = shiftId, WithAppendix = true }, Printer(), default);
        _built!.Tables.Single(x => x.Title == "Danh sách giao dịch của ca").Rows.Should().HaveCount(51);

        await controller.ReportPdf(new ShiftReportPdfCommand { Id = shiftId }, Printer(), default);
        Titles(_built!).Should().NotContain("Danh sách giao dịch của ca");
    }

    [Fact]
    public async Task BanGiaoCa_CaCuaKhachSanKhac_TuChoi_KhongDungTep()
    {
        using var rig = new ShiftRig();
        var shiftId = await rig.OpenAsync(ShiftRig.Owner, 1_000_000m);

        var result = await Http(new ShiftController(rig.Request(ShiftRig.Manager, ShiftRig.Dept2).Service))
            .ReportPdf(new ShiftReportPdfCommand { Id = shiftId }, _printer.Object, default);

        result.Status.Should().BeFalse();
        _printer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DanhSachKhach_DuCotVaNguoiLap_GhiNhatKyIn()
    {
        using var rig = new DeclarationRig();
        var (_, stay) = rig.SeedStay(1, "101");
        rig.SeedGuest(1, stay, rig.SeedCustomer(1, "Nguyễn Văn An"));
        (await rig.Request().Service.RefreshAsync(new DeclarationRefreshCommand { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) })).Status.Should().BeTrue();

        var result = await Http(new DeclarationController(rig.Request().Service))
            .PrintGuestListPdf(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20) }, Printer(), default);

        result.Status.Should().BeTrue(result.Message);
        _fileName.Should().Be("DanhSachKhachLuuTru");
        ReportPdfFields.AssertWellFormed(_built!);
        _built!.Landscape.Should().BeTrue();
        _built.Subtitle.Should().EndWith("Người lập: Lễ tân Một");
        _built.Tables[0].Columns.Should().HaveCount(11);
        _built.Tables[0].Rows.Should().ContainSingle().Which.Cells.Should().Contain("Nguyễn Văn An");
        _built.Totals.Should().ContainSingle().Which.Value.Should().Be("1");
        rig.LogLines().Should().Contain(x => x.Contains("GuestList"), "đường in có nhật ký như cũ");
    }
}
