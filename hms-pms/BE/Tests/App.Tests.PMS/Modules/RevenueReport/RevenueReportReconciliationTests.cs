using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using FluentAssertions;
using OfficeOpenXml;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// F-15-11 Đối chiếu doanh thu và hoá đơn trên dữ liệu của <see cref="RevenueReportRig"/> (D = 21/11/2026; kỳ 18…21). Mọi giao dịch Revenue của khách sạn 1 mang thuế suất 0 — ngoại trừ dòng test tự gieo.
/// Bill đủ điều kiện dựng thêm: đơn đã trả phòng ngày 20 có giao dịch doanh thu.
/// </summary>
public sealed class RevenueReportReconciliationTests : IDisposable
{
    private readonly RevenueReportRig _rig = new();

    static RevenueReportReconciliationTests() => ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");

    public void Dispose() => _rig.Dispose();

    private static RevenueReportReconciliationQuery Period(int pageSize = 50, int pageIndex = 1)
        => new() { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today, PageIndex = pageIndex, PageSize = pageSize };

    private async Task<RevenueReportReconciliationDTO> ReportAsync(RevenueReportReconciliationQuery? query = null)
    {
        var request = _rig.Request();
        var response = await request.Service.GetReconciliation(query ?? Period());
        response.Status.Should().BeTrue(response.Message + " " + string.Join(" | ", request.ServerLog.Entries.Select(x => x.Exception?.ToString() ?? x.Message)));
        return response.Data!;
    }

    private int Order(string reference, int status, params (int Status, DateTime? StatusDate)[] rooms)
    {
        var id = _rig.Base.SeedRaw("Reservation", ("HotelId", 1), ("BookingReference", reference), ("Status", status), ("PartnerId", _rig.PartnerCty), ("PartnerGroupId", _rig.GroupCty));
        foreach (var (roomStatus, date) in rooms)
            _rig.Base.SeedRaw("ReservationRoom", ("ReservationId", id), ("HotelId", 1), ("RoomTypeId", _rig.TypeA), ("RoomId", roomStatus == 3 ? null : _rig.Room101), ("Status", roomStatus),
                ("CheckInTime", RevenueReportRig.Text(RevenueReportRig.From)), ("CheckOutTime", RevenueReportRig.Text(RevenueReportRig.Today)),
                ("StatusDateSystem", date?.ToString("yyyy-MM-dd")));
        return id;
    }

    private int Revenue(int reservationId, decimal total, int page = 1, int? folio = null, decimal taxRate = 0m, decimal tax = 0m, DateTime? day = null)
        => _rig.Base.SeedRaw("Transaction", ("HotelId", 1), ("ReservationId", reservationId), ("FolioReservationRoomId", folio), ("ServiceId", _rig.SvcRoom), ("ServiceName", "DV"), ("Nature", 0), ("Price", "0.0"), ("Quantity", "1.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"),
            ("Page", page), ("TaxRate", taxRate.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)), ("TotalFirstTax", (total - tax).ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)),
            ("TotalService", "0.0"), ("TotalTax", tax.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)), ("Total", total.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)),
            ("DateSystem", RevenueReportRig.Text((day ?? RevenueReportRig.From.AddDays(2)).Date)));

    private int Invoice(EInvoiceStatus status, DateTime legalDate, int hotelId = 1)
        => _rig.Base.SeedRaw("EInvoice", ("HotelId", hotelId), ("Status", (int)status), ("LegalInvoiceDate", legalDate.ToString("yyyy-MM-dd")), ("InvoiceDate", RevenueReportRig.Text(legalDate)),
            ("TotalAmountBeforeTax", "0.0"), ("TotalTaxAmount", "0.0"), ("TotalAmount", "0.0"), ("CreatedDate", RevenueReportRig.Text(legalDate)));

    private void TaxLine(int invoiceId, ETaxRateType type, decimal beforeTax, decimal tax, int hotelId = 1)
        => _rig.Base.SeedRaw("EInvoiceTaxSummary", ("EInvoiceId", invoiceId), ("HotelId", hotelId), ("TaxRateType", (int)type),
            ("TotalAmountBeforeTax", beforeTax.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)), ("TotalTaxAmount", tax.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public async Task ChuaCoHoaDonDaPhatHanh_PhiaHoaDonVaChenhLechDeTrong_KhongPhaiSoKhong()
    {
        Invoice(EInvoiceStatus.Draft, RevenueReportRig.From.AddDays(1));

        var report = await ReportAsync();

        report.HasInvoices.Should().BeFalse();
        report.Rows.Select(x => x.Label).Should().Equal("0%", "5%", "8%", "10%", "Khác");
        report.Rows.Append(report.Total).Should().OnlyContain(x => x.InvoiceTotal == null && x.InvoiceBeforeTax == null && x.DiffTotal == null);
        report.Total.LedgerTotal.Should().Be(report.Rows.Sum(x => x.LedgerTotal));
        report.Total.LedgerTotal.Should().BeGreaterThan(0m);
    }

    [Fact]
    public async Task SoCaiTheoThueSuatDaChep_HoaDonTheoLoaiThue_ChenhLechBangHieu()
    {
        var order = Order("BK-T", 4, (4, RevenueReportRig.From.AddDays(2)));
        Revenue(order, 1_100_000m, taxRate: 10m, tax: 100_000m);
        Revenue(order, 540_000m, taxRate: 8m, tax: 40_000m);
        Revenue(order, 70_000m, taxRate: 3.5m, tax: 2_000m);   // mức lạ ⇒ Khác
        var counted = Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(2));
        TaxLine(counted, ETaxRateType.Percent10, 900_000m, 90_000m);
        TaxLine(counted, ETaxRateType.KCT_KhongChiuThue, 5_000m, 0m);
        TaxLine(counted, ETaxRateType.KKKNT_KhongKeKhai, 7_000m, 0m);
        var adjusted = Invoice(EInvoiceStatus.Adjusted, RevenueReportRig.From);
        TaxLine(adjusted, ETaxRateType.Percent10, -100_000m, -10_000m);
        foreach (var ignored in new[] { EInvoiceStatus.Draft, EInvoiceStatus.Signed, EInvoiceStatus.Cancelled, EInvoiceStatus.Replaced })
            TaxLine(Invoice(ignored, RevenueReportRig.From.AddDays(2)), ETaxRateType.Percent10, 999_999m, 99_999m);
        TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(-1)), ETaxRateType.Percent10, 888_888m, 88_888m);   // ngoài kỳ
        TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(1), hotelId: 2), ETaxRateType.Percent10, 777_777m, 77_777m, hotelId: 2);   // khách sạn khác

        var report = await ReportAsync();

        var ten = report.Rows[3];
        (ten.LedgerBeforeTax, ten.LedgerTax, ten.LedgerTotal).Should().Be((1_000_000m, 100_000m, 1_100_000m));
        (ten.InvoiceBeforeTax, ten.InvoiceTax, ten.InvoiceTotal).Should().Be((800_000m, 80_000m, 880_000m));
        (ten.DiffBeforeTax, ten.DiffTax, ten.DiffTotal).Should().Be((200_000m, 20_000m, 220_000m));
        report.Rows[2].LedgerTotal.Should().Be(540_000m);
        report.Rows[4].LedgerTotal.Should().Be(70_000m);
        report.Rows[0].InvoiceTotal.Should().Be(12_000m);
        report.Total.InvoiceTotal.Should().Be(892_000m);
        report.Total.DiffTotal.Should().Be(report.Total.LedgerTotal - 892_000m);
    }

    [Fact]
    public async Task TongCongKhacTruocThueCongThue_VanHienSo_GhiSoTienLech()
    {
        var report = await ReportAsync();

        // Dòng minibar của giàn lệch 1 đồng: 27.000 + 2.999 ≠ 30.000.
        report.Rows[0].Mismatch.Should().Be(1m);
        report.Total.Mismatch.Should().Be(1m);
    }

    [Fact]
    public async Task Bill_ChiDonHoanTatTrongKy_CoDoanhThu_ChuaNamTrongHoaDonConHieuLuc()
    {
        var done = Order("BK-A", 4, (4, RevenueReportRig.From.AddDays(1)), (2, RevenueReportRig.From.AddDays(2)));
        Revenue(done, 300_000m);
        Revenue(done, 100_000m);
        Revenue(done, 50_000m, page: 100);      // giao dịch đã huỷ
        Revenue(done, 200_000m, page: 2);       // trang đã nằm trong hoá đơn còn hiệu lực
        Revenue(done, 0m, page: 3);             // tổng 0
        var locked = Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(2));
        _rig.Base.SeedRaw("EInvoiceReservation", ("EInvoiceId", locked), ("ReservationId", done), ("HotelId", 1), ("Page", 2), ("IsLocked", 1));
        var draft = Invoice(EInvoiceStatus.Draft, RevenueReportRig.From.AddDays(2));
        _rig.Base.SeedRaw("EInvoiceReservation", ("EInvoiceId", draft), ("ReservationId", done), ("HotelId", 1), ("Page", 1), ("IsLocked", 0));   // nháp ⇒ vẫn hiện
        Revenue(Order("BK-B", 4, (4, RevenueReportRig.From), (3, RevenueReportRig.From)), 400_000m);   // còn phòng đang ở
        Revenue(Order("BK-C", 4, (4, RevenueReportRig.From.AddDays(-5))), 500_000m);                  // hoàn tất trước kỳ
        Revenue(Order("BK-D", 1, (1, RevenueReportRig.From)), 600_000m);                              // chưa hoàn tất

        var report = await ReportAsync();

        var mine = report.Bills.Where(x => x.BookingReference.StartsWith("BK-", StringComparison.Ordinal) && x.BookingReference.Length == 4 && char.IsLetter(x.BookingReference[3])).ToList();
        mine.Should().ContainSingle();
        var bill = mine[0];
        (bill.BookingReference, bill.Page, bill.TransactionCount, bill.RevenueTotal, bill.FolioName, bill.PartnerName)
            .Should().Be(("BK-A", 1, 2, 400_000m, "Sổ quỹ chung", "Công ty ABC"));
        bill.CompletedDate.Should().Be(RevenueReportRig.From.AddDays(2));
        report.BillRevenueTotal.Should().Be(report.Bills.Sum(x => x.RevenueTotal));
    }

    [Fact]
    public async Task Bill_PhanTrangOMayChu_TongTinhTrenCaDanhSach_ThuTuCoDinh()
    {
        for (var i = 1; i <= 25; i++)
            Revenue(Order($"ZZ-{i:00}", 4, (4, RevenueReportRig.From.AddDays(3))), 1_000m);

        var first = await ReportAsync(Period(pageSize: 20));
        var second = await ReportAsync(Period(pageSize: 20, pageIndex: 2));

        first.Bills.Should().HaveCount(20);
        second.Bills.Should().HaveCount(first.BillCount - 20);
        second.BillRevenueTotal.Should().Be(first.BillRevenueTotal);
        second.Bills[^1].BookingReference.Should().Be("ZZ-25");
        first.Bills.Select(x => x.CompletedDate).Should().BeInAscendingOrder();
    }

    [Theory]
    [InlineData(17, 22, "Đối chiếu chỉ tính tới ngày hệ thống.")]
    [InlineData(20, 19, "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày")]
    public async Task KyKhongHopLe_TuChoiDungCau_KhongCoSo(int fromDay, int toDay, string message)
    {
        var response = await _rig.Request().Service.GetReconciliation(new RevenueReportReconciliationQuery { FromDate = new DateTime(2026, 11, fromDay), ToDate = new DateTime(2026, 11, toDay) });

        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
        response.Data.Should().BeNull();
    }

    [Fact]
    public async Task CoTrangLa_TuChoi()
    {
        var response = await _rig.Request().Service.GetReconciliation(Period(pageSize: 30));

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Tham số không hợp lệ");
    }

    [Fact]
    public async Task Xuat_GhiNhatKyTruoc_TepHaiTrangTinh_DuMoiBill()
    {
        for (var i = 1; i <= 25; i++)
            Revenue(Order($"ZZ-{i:00}", 4, (4, RevenueReportRig.From.AddDays(3))), 1_000m);
        var expected = (await ReportAsync()).BillCount;

        var response = await _rig.Request().Service.ExportReconciliation(new RevenueReportReconciliationExportCommand { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today });

        response.Status.Should().BeTrue(response.Message);
        _rig.Logs().Should().Be(1);
        response.Data!.FileName.Should().Be("DoiChieuDoanhThu_20261118_20261121.xlsx");
        using var package = new ExcelPackage(new MemoryStream(response.Data.Content));
        package.Workbook.Worksheets.Select(x => x.Name).Should().Equal("Đối chiếu", "Bill chưa có hoá đơn");
        var bills = package.Workbook.Worksheets[1];
        var texts = bills.Cells[bills.Dimension.Address].Select(x => x.Text).ToList();
        texts.Count(x => x.StartsWith("ZZ-", StringComparison.Ordinal)).Should().Be(25);
        texts.Should().Contain($"Tổng: {expected} bill").And.Contain("Từ 18/11/2026 đến 21/11/2026");
        package.Workbook.Worksheets[0].Cells[package.Workbook.Worksheets[0].Dimension.Address].Select(x => x.Text)
            .Should().Contain("Chưa có hoá đơn đã phát hành trong kỳ").And.Contain("-");
    }

    [Fact]
    public async Task Xuat_KhongGhiDuocNhatKy_KhongCoTep()
    {
        var response = await _rig.Request(failLog: true).Service.ExportReconciliation(new RevenueReportReconciliationExportCommand { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today });

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không ghi được nhật ký thao tác, vui lòng thử lại.");
        response.Data.Should().BeNull();
    }

    private static RevenueReportReconciliationExportCommand PrintPeriod() => new() { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today };

    [Fact]
    public async Task BanIn_DuMoiBill_GhiMotDongNhatKyIn_CungSoVoiMan()
    {
        for (var i = 1; i <= 25; i++)
            Revenue(Order($"ZZ-{i:00}", 4, (4, RevenueReportRig.From.AddDays(3))), 1_000m);
        var screen = await ReportAsync(Period(pageSize: 20));
        var before = _rig.Logs();

        var request = _rig.Request();
        var response = await request.Service.PrintReconciliation(PrintPeriod());

        response.Status.Should().BeTrue(response.Message);
        ((string)request.Log.Invocations.Single().Arguments[2]!).Should().Contain("M15-F11-PRINT").And.EndWith($"; {screen.BillCount} dòng");
        response.Data!.Bills.Should().HaveCount(screen.BillCount, "bản in lấy mọi bill, không phải một trang");
        response.Data.Total.Should().BeEquivalentTo(screen.Total);
        _rig.Logs().Should().Be(before + 1);
    }

    [Fact]
    public async Task BanIn_DungHaiNghinBill_Qua_ThemMotBill_TuChoi_KhongGhiNhatKy()
    {
        var order = Order("BK-M", 4, (4, RevenueReportRig.From.AddDays(1)));
        var existing = (await ReportAsync()).BillCount;
        for (var page = 101; page <= 2_100 - existing; page++)
            Revenue(order, 1_000m, page: page);
        (await _rig.Request().Service.PrintReconciliation(PrintPeriod())).Data!.Bills.Should().HaveCount(2_000, "đúng trần vẫn xem được");

        Revenue(order, 1_000m, page: 3_000);
        var before = _rig.Logs();

        var response = await _rig.Request().Service.PrintReconciliation(PrintPeriod());

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Kết quả vượt 2.000 dòng, hãy thu hẹp bộ lọc");
        response.Data.Should().BeNull();
        _rig.Logs().Should().Be(before);
    }

    [Fact]
    public async Task BanIn_KhongGhiDuocNhatKy_KhongCoSo()
    {
        var response = await _rig.Request(failLog: true).Service.PrintReconciliation(PrintPeriod());

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không ghi được nhật ký thao tác, vui lòng thử lại.");
        response.Data.Should().BeNull();
    }

    [Fact]
    public async Task ChungTu_CoHoaDon_HaiBang_DuCotHoaDonVaChenhLech_SoKhopManHinh()
    {
        var order = Order("BK-T", 4, (4, RevenueReportRig.From.AddDays(2)));
        Revenue(order, 1_100_000m, page: 3, taxRate: 10m, tax: 100_000m);
        TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(2)), ETaxRateType.Percent10, 800_000m, 80_000m);
        var report = (await _rig.Request().Service.PrintReconciliation(PrintPeriod())).Data!;

        var document = PmsReportDocuments.Reconciliation(report);

        document.Title.Should().Be("ĐỐI CHIẾU DOANH THU VÀ HOÁ ĐƠN");
        document.Tables.Select(x => x.Title).Should().Equal("Đối chiếu theo nhóm thuế suất", "Bill chưa có hoá đơn");
        var (groups, bills) = (document.Tables[0], document.Tables[1]);
        groups.Rows.Select(x => x.Cells[0]).Should().Equal("0%", "5%", "8%", "10%", "Khác", "Tổng");
        groups.Columns.Select(x => x.Title).Should().Equal("Nhóm thuế suất", "Ghi sổ: trước thuế", "Ghi sổ: thuế", "Ghi sổ: tổng cộng", "Hoá đơn: trước thuế", "Hoá đơn: thuế", "Hoá đơn: tổng cộng",
            "Chênh lệch: trước thuế", "Chênh lệch: thuế", "Chênh lệch: tổng cộng");
        groups.Rows[3].Cells.Should().Equal("10%", "1.000.000", "100.000", "1.100.000", "800.000", "80.000", "880.000", "200.000", "20.000", "220.000");
        groups.Rows[^1].Bold.Should().BeTrue();
        bills.Columns.Select(x => x.Title).Should().Equal("STT", "Mã đặt phòng", "Đối tác", "Ngày hoàn tất đơn", "Folio", "Trang", "Số giao dịch hiệu lực", "Tổng Revenue");
        var (row, source) = (bills.Rows.Single(x => x.Cells.Contains("BK-T")), report.Bills.Single(x => x.BookingReference == "BK-T"));
        source.PartnerName.Should().NotBeNullOrEmpty();
        source.FolioName.Should().NotBeNullOrEmpty();
        row.Cells.Skip(1).Should().Equal("BK-T", source.PartnerName, "20/11/2026", source.FolioName, "3", "1", "1.100.000");
        bills.Rows[0].Cells[0].Should().Be("1", "số thứ tự bắt đầu từ 1");
        bills.Rows[^1].Cells.Should().Contain($"Tổng: {report.BillCount} bill").And.NotContain((report.BillCount + 1).ToString(), "dòng tổng không mang số thứ tự");
        report.BillRevenueTotal.Should().BeGreaterThan(1_100_000m, "còn bill khác ngoài BK-T");
        bills.Rows[^1].Cells[^1].Should().Be(ReportValueText.Of(report.BillRevenueTotal));
        document.Notes.Should().ContainSingle("đã có hoá đơn nên chỉ còn ghi chú lệch dữ liệu gốc").Which.Should().Be("Tổng cộng khác trước thuế cộng thuế ở 1 nhóm: 0% lệch 1 đồng.");
    }

    [Fact]
    public async Task ChungTu_ChuaCoHoaDon_BoCotHoaDonVaChenhLech_CoGhiChu_KhongInSoKhong()
    {
        var document = PmsReportDocuments.Reconciliation((await _rig.Request().Service.PrintReconciliation(PrintPeriod())).Data!);

        document.Tables[0].Columns.Select(x => x.Title).Should().Equal("Nhóm thuế suất", "Ghi sổ: trước thuế", "Ghi sổ: thuế", "Ghi sổ: tổng cộng");
        document.Notes[0].Should().Be("Chưa có hoá đơn đã phát hành trong kỳ.");
    }

    [Fact]
    public async Task ChungTu_KyTrong_VanDungDuoc_TongBangKhong()
    {
        var empty = new DateTime(2026, 1, 1);
        var report = (await _rig.Request().Service.PrintReconciliation(new RevenueReportReconciliationExportCommand { FromDate = empty, ToDate = empty })).Data!;

        var document = PmsReportDocuments.Reconciliation(report);

        document.Tables[1].Rows.Should().ContainSingle().Which.Cells.Should().Equal("Tổng: 0 bill", "0");
        document.Tables.Should().OnlyContain(table => table.Rows.All(row => row.Cells.Count == table.Columns.Count));
    }

    private void IssuedInvoices(int count)
    {
        for (var i = 0; i < count; i++)
            TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(1)), ETaxRateType.Percent10, 1_000m, 100m);
    }

    [Fact]
    public async Task HoaDonNhieuHonMotTrangVW12_CongDuMoiHoaDonMotLan()
    {
        IssuedInvoices(150);

        (await ReportAsync()).Total.InvoiceTotal.Should().Be(150 * 1_100m);
    }

    [Fact]
    public async Task HoaDonPhatHanhThemGiuaHaiTrang_DocLaiTuDau_KhongCongDoi()
    {
        IssuedInvoices(150);
        var added = 0;
        var request = _rig.Request(invoiceView: inner => new ChangingInvoiceView(inner, page =>
        {
            // Ngày lập mới nhất ⇒ đứng đầu danh sách, đẩy hoá đơn cuối trang 1 sang trang 2.
            if (page == 2 && added == 0)
            {
                TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.Today), ETaxRateType.Percent10, 7_000m, 700m);
                added++;
            }
        }));

        var response = await request.Service.GetReconciliation(Period());

        response.Status.Should().BeTrue(response.Message);
        added.Should().Be(1);
        response.Data!.Total.InvoiceTotal.Should().Be(150 * 1_100m + 7_700m);
    }

    [Fact]
    public async Task HoaDonDoiLienTuc_BaoLoiTinhBaoCao_KhongTraSoLech()
    {
        IssuedInvoices(150);
        var request = _rig.Request(invoiceView: inner => new ChangingInvoiceView(inner, page =>
        {
            if (page == 2)
                TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.Today), ETaxRateType.Percent10, 1_000m, 100m);
        }));

        var response = await request.Service.GetReconciliation(Period());

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Lỗi tính báo cáo, vui lòng thử lại.");
        response.Data.Should().BeNull();
    }

    [Fact]
    public async Task Bill_DongGiaoDichVuotTran_BaoThuHepKy_KhongTraNuaVoi()
    {
        var order = Order("BK-L", 4, (4, RevenueReportRig.From.AddDays(1)));
        for (var i = 0; i < 120; i++)
            Revenue(order, 1_000m, day: RevenueReportRig.From.AddDays(-10));   // ngoài kỳ: chỉ bảng bill đọc tới
        var request = _rig.Request();
        request.Service.ScanLimitTransactions = 100;

        var response = await request.Service.GetReconciliation(Period());

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Kỳ quá dài, dữ liệu vượt giới hạn tính một lần — hãy thu hẹp khoảng ngày");
        response.Data.Should().BeNull();
    }

    [Fact]
    public async Task Bill_CotFolio_LaMaPhong_HoacChuaGanPhong_KhongLoMaNoiBo()
    {
        var stayed = Order("BK-R", 4, (4, RevenueReportRig.From.AddDays(1)));
        var cancelled = Order("BK-N", 2, (2, RevenueReportRig.From.AddDays(1)));
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET \"RoomId\" = NULL WHERE \"ReservationId\" = {cancelled}");
        Revenue(stayed, 100_000m, folio: RoomOrderOf(stayed));
        Revenue(cancelled, 100_000m, folio: RoomOrderOf(cancelled));

        var bills = (await ReportAsync()).Bills;

        bills.Single(x => x.BookingReference == "BK-R").FolioName.Should().Be("101");
        bills.Single(x => x.BookingReference == "BK-N").FolioName.Should().Be("Chưa gán phòng");
    }

    private int RoomOrderOf(int reservationId) => (int)_rig.Base.Count($"SELECT \"Id\" FROM \"ReservationRoom\" WHERE \"ReservationId\" = {reservationId}");

    [Fact]
    public async Task Xuat_ChuoiMoDauBangKyTuCongThuc_DanhDauChuoiThuan()
    {
        Revenue(Order("=1+1", 4, (4, RevenueReportRig.From.AddDays(1))), 1_000m);

        var response = await _rig.Request().Service.ExportReconciliation(new RevenueReportReconciliationExportCommand { FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today });

        response.Status.Should().BeTrue(response.Message);
        using var package = new ExcelPackage(new MemoryStream(response.Data!.Content));
        var sheet = package.Workbook.Worksheets[1];
        var cell = sheet.Cells[sheet.Dimension.Address].First(x => x.Text == "=1+1");
        (cell.Formula, cell.Style.QuotePrefix).Should().Be((string.Empty, true));
    }

    [Fact]
    public async Task KyKhongCoDuLieu_NamNhomBangKhong_KhongCoBill()
    {
        var empty = new DateTime(2026, 1, 1);

        var report = await ReportAsync(new RevenueReportReconciliationQuery { FromDate = empty, ToDate = empty, PageIndex = 1, PageSize = 50 });

        report.Rows.Should().HaveCount(5).And.OnlyContain(x => x.LedgerTotal == 0m);
        report.Bills.Should().BeEmpty();
        (report.BillCount, report.BillRevenueTotal).Should().Be((0, 0m));
    }

    [Fact]
    public async Task VaiTroKhachSanKhac_KhongThayBillVaHoaDonCuaKhachSanMinhKhongCoQuyen()
    {
        Revenue(Order("BK-A", 4, (4, RevenueReportRig.From.AddDays(1))), 300_000m);
        TaxLine(Invoice(EInvoiceStatus.Issued, RevenueReportRig.From.AddDays(1)), ETaxRateType.Percent10, 1_000m, 100m);

        var response = await _rig.Request(RevenueReportRig.Dept2).Service.GetReconciliation(Period());

        response.Status.Should().BeTrue(response.Message);
        response.Data!.HasInvoices.Should().BeFalse();
        response.Data.Bills.Should().NotContain(x => x.BookingReference == "BK-A");
        response.Data.Total.LedgerTotal.Should().Be(999_999m);
    }

    /// <summary>VW-12 thật, chạy thêm <paramref name="beforePage"/> trước mỗi trang đọc đủ cỡ — giả cảnh người khác phát hành hoá đơn giữa hai trang.</summary>
    private sealed class ChangingInvoiceView(IEInvoiceReportView inner, Action<int> beforePage) : IEInvoiceReportView
    {
        public Task<EInvoiceReportPage> GetPageAsync(EInvoiceReportQuery query, CancellationToken ct = default)
        {
            if (query.PageSize > 1)
                beforePage(query.PageIndex);
            return inner.GetPageAsync(query, ct);
        }
    }
}
