using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using FluentAssertions;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// Đọc của F-08-11: M1 (chip còn nợ / hết nợ, kể cả Ngừng sử dụng; lọc Mã / Tên; sắp công nợ giảm dần; chỉ khách sạn đã chọn; số đếm chip; xuất Excel), M2 (KPI, CanReceive), M3 (dịch vụ chọn được), M6, VW-20 (R-08-11-43…46).
/// </summary>
public sealed class PartnerReceiptReadTests : IDisposable
{
    private readonly PartnerReceiptRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSach_ChiDoiTacConNo_KeCaNgung_SapCongNoGiam_LocMa()
    {
        var stopped = _rig.SeedPartner("C0500", "Công ty Ngừng", active: false);
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today.AddDays(-3));
        _rig.SeedReceivable(_rig.SeedOrder(stopped, "S1"), 400m, PartnerReceiptRig.Today.AddDays(-100));
        var paid = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerB, "B1"), 50m, PartnerReceiptRig.Today);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerB, 50m, "pb", null, null, (paid, 50m)))).Status.Should().BeTrue();
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerOther, "H2", hotelId: 2), 999m, PartnerReceiptRig.Today, hotelId: 2);

        var owing = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand { DebtState = EPartnerDebtState.Owing });
        var settled = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand { DebtState = EPartnerDebtState.Settled });
        var all = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand());
        var filtered = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand { Code = "C012" });   // hoa / thường theo collation CSDL (SQLite của test phân biệt)

        owing.Data.Select(x => (x.Id, x.Debt)).Should().Equal((stopped, 400m), (_rig.PartnerA, 80m));   // B hết nợ không ở chip «Còn nợ»; khách sạn 2 không hiện
        owing.Total.Should().Be(2);
        owing.Data[0].Status.Should().BeFalse("Ngừng sử dụng mà còn nợ vẫn hiện (R-08-11-5)");
        owing.Data[0].AgeOver90.Should().Be(400m);
        settled.Data.Select(x => (x.Id, x.Debt)).Should().Equal((_rig.PartnerB, 0m));   // đã thu hết vẫn mở lại được để xem phiếu / đảo phiếu
        all.Data.Select(x => x.Id).Should().Equal(stopped, _rig.PartnerA, _rig.PartnerB);
        filtered.Data.Select(x => x.Id).Should().Equal(_rig.PartnerA);
    }

    [Fact]
    public async Task DanhSach_LocTrangThai_VaBoLocNangCao_DiQuaBoDungChung()
    {
        var stopped = _rig.SeedPartner("C0500", "Công ty Ngừng", active: false);
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);
        _rig.SeedReceivable(_rig.SeedOrder(stopped, "S1"), 400m, PartnerReceiptRig.Today);

        var inactive = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand { Status = false });
        var command = new PartnerDebtSearchPagedCommand { Filter = """{"op":"and","items":[{"field":"code","operator":"eq","value":"C0123"}]}""", FilterMeta = true };
        var advanced = await _rig.Request().Service.SearchPagedAsync(command);

        inactive.Data.Select(x => x.Id).Should().Equal(stopped);
        advanced.Data.Select(x => x.Id).Should().Equal(_rig.PartnerA);
        command.SearchState().Applied.Should().BeTrue("thiếu cờ này tầng web từ chối bộ lọc");
        command.SearchState().Error.Should().BeNull();
        command.SearchState().Fields!.Select(x => x.Name).Should().BeEquivalentTo("code", "name", "status");
    }

    [Fact]
    public async Task SoDemChip_TheoBoLocCuaDanhSach_BoQuaChipDangChon()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);
        var paid = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerB, "B1"), 50m, PartnerReceiptRig.Today);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerB, 50m, "cnt", null, null, (paid, 50m)))).Status.Should().BeTrue();

        var all = await _rig.Request().Service.Count(new PartnerDebtSearchPagedCommand { DebtState = EPartnerDebtState.Settled });
        var byCode = await _rig.Request().Service.Count(new PartnerDebtSearchPagedCommand { Code = "C0123" });

        all.Data.Select(x => (x.Status, x.Count)).Should().Equal((null, 2), (EPartnerDebtState.Owing, 1), (EPartnerDebtState.Settled, 1));
        byCode.Data.Select(x => (x.Status, x.Count)).Should().Equal((null, 1), (EPartnerDebtState.Owing, 1), (EPartnerDebtState.Settled, 0));
    }

    [Fact]
    public async Task XuatExcel_DanhSachTheoBoLoc_VaKhoanCongNoKemKhoanDaTra()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);
        var paid = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerB, "B1"), 50m, PartnerReceiptRig.Today);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerB, 50m, "xl", null, null, (paid, 50m)))).Status.Should().BeTrue();

        var list = _rig.Request();
        var listFile = await list.Service.Export(new ExportRequest<PartnerDebtSearchPagedCommand> { Search = new() { DebtState = EPartnerDebtState.Settled } });
        var whole = _rig.Request();
        await whole.Service.Export(new ExportRequest<PartnerDebtSearchPagedCommand> { Search = new() { PageSize = 1 } });
        var lines = _rig.Request();
        var linesFile = await lines.Service.ExportReceivables(new ExportRequest<PartnerReceivableSearchPagedCommand> { Search = new() { PartnerId = _rig.PartnerB, OnlyOutstanding = false } });
        var open = _rig.Request();
        await open.Service.ExportReceivables(new ExportRequest<PartnerReceivableSearchPagedCommand> { Search = new() { PartnerId = _rig.PartnerB } });

        listFile.Status.Should().BeTrue(list.Errors);
        var listCall = list.Export.Invocations.Single().Arguments;
        listCall[0].Should().BeAssignableTo<IReadOnlyList<PartnerDebtItemDTO>>().Which.Select(x => x.Id).Should().Equal(_rig.PartnerB);
        listCall[1].Should().Be("PartnerReceipt");
        whole.Export.Invocations.Single().Arguments[0].Should().BeAssignableTo<IReadOnlyList<PartnerDebtItemDTO>>().Which.Select(x => x.Id).Should().Equal([_rig.PartnerA, _rig.PartnerB], "xuất mọi trang, công nợ giảm dần");
        linesFile.Status.Should().BeTrue(lines.Errors);
        var linesCall = lines.Export.Invocations.Single().Arguments;
        var row = linesCall[0].Should().BeAssignableTo<IReadOnlyList<PartnerReceivableExportRowDTO>>().Which.Should().ContainSingle().Subject;
        (row.PartnerCode, row.BookingReference, row.AllocatedAmount, row.Outstanding).Should().Be(("C0099", "B1", 50m, 0m));
        linesCall[1].Should().Be("PartnerReceipt/Receivables");
        open.Export.Invocations.Single().Arguments[0].Should().BeAssignableTo<IReadOnlyList<PartnerReceivableExportRowDTO>>().Which.Should().BeEmpty("mặc định chỉ khoản còn nợ, đúng như bảng ở hộp");
    }

    [Fact]
    public async Task XuatExcel_KemDongChon_HoacDoiTacKhachSanKhac_KhongSinhTep()
    {
        var request = _rig.Request();
        var selected = await request.Service.Export(new ExportRequest<PartnerDebtSearchPagedCommand> { SelectedIds = [_rig.PartnerA] });
        var other = await request.Service.ExportReceivables(new ExportRequest<PartnerReceivableSearchPagedCommand> { Search = new() { PartnerId = _rig.PartnerOther } });

        selected.Status.Should().BeFalse();
        other.Status.Should().BeFalse();
        request.Export.Invocations.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Export/PartnerReceipt/export.json", typeof(PartnerDebtItemDTO))]
    [InlineData("Export/PartnerReceipt/Receivables/export.json", typeof(PartnerReceivableExportRowDTO))]
    public void CauHinhCot_DuocChepRaThuMucChay_MoiCotCoThuocTinhTrenDong(string path, Type row)
    {
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, path)));

        var names = json.RootElement.GetProperty("Columns").EnumerateArray().Select(x => x.GetProperty("PropertyName").GetString()!).ToList();

        names.Should().NotBeEmpty().And.OnlyContain(x => row.GetProperty(x) != null);
    }

    [Fact]
    public async Task HopCongNo_CanReceive_TheoKhachLeVaCongNo_DoiTacKhachSanKhac_TuChoi()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);

        var a = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA);
        var b = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerB);
        var other = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerOther);

        a.Data.CanReceive.Should().BeTrue();
        a.Data.SystemDate.Should().Be(PartnerReceiptRig.Today);
        b.Data.CanReceive.Should().BeFalse("công nợ 0 ⇒ nút Thu công nợ khoá (R-08-11-41)");
        other.Status.Should().BeFalse();
    }

    [Fact]
    public async Task NguCanhLapPhieu_ChiDichVuPaymentKhongTienMat_DangDung()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);

        var context = await _rig.Request().Service.GetCreateContext(_rig.PartnerA);

        context.Data.Services.Select(x => x.Id).Should().BeEquivalentTo([_rig.TransferService, _rig.RefService]);   // không Tiền mặt, không Đặt cọc / Công nợ (R-08-11-15)
        context.Data.Services.Single(x => x.Id == _rig.RefService).RequirePaymentRef.Should().BeTrue();
        context.Data.Receivables.Should().ContainSingle().Which.Outstanding.Should().Be(80m);
        context.Data.SystemDate.Should().Be(PartnerReceiptRig.Today);
    }

    [Fact]
    public async Task ChiTietPhieu_DongPhanBo_DuChuaPhanBo()
    {
        var tx = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "BK-77"), 100m, PartnerReceiptRig.Today.AddDays(-2));
        var created = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 90m, "d1", null, null, (tx, 70m)));

        var detail = await _rig.Request().Service.GetById(created.Data.ReceiptId);

        detail.Data.Allocations.Should().ContainSingle().Which.BookingReference.Should().Be("BK-77");
        detail.Data.AllocatedAmount.Should().Be(70m);
        detail.Data.Unallocated.Should().Be(20m);
        detail.Data.PartnerCode.Should().Be("C0123");
    }

    [Fact]
    public async Task Vw20_KiemThamSo_AsOfDate_LocDon()
    {
        var order1 = _rig.SeedOrder(_rig.PartnerA, "A1");
        var order2 = _rig.SeedOrder(_rig.PartnerA, "A2");
        _rig.SeedReceivable(order1, 100m, PartnerReceiptRig.Today.AddDays(-10));
        _rig.SeedReceivable(order2, 50m, PartnerReceiptRig.Today);
        var view = _rig.Request().DebtView;

        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, ReservationIds: []))).ErrorMessage.Should().Be("Danh sách đơn không được rỗng");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, ReservationIds: Enumerable.Range(1, 101).ToList()))).ErrorMessage.Should().Be("Danh sách đơn tối đa 100 mã");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, FromDate: PartnerReceiptRig.Today, ToDate: PartnerReceiptRig.Today.AddDays(-1)))).ErrorMessage.Should().Be("Từ ngày không được lớn hơn đến ngày");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, FromDate: PartnerReceiptRig.Today.AddDays(-366), ToDate: PartnerReceiptRig.Today))).ErrorMessage.Should().Be("Khoảng ngày tối đa là 366 ngày, hai đầu tính cả");

        var past = await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, AsOfDate: PartnerReceiptRig.Today.AddDays(-1)));
        var future = await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, AsOfDate: PartnerReceiptRig.Today.AddDays(30), ReservationIds: [order2, order2]));

        past.Ledger!.Debt.Should().Be(100m);
        future.Ledger!.Debt.Should().Be(150m, "AsOfDate sau ngày hệ thống ⇒ ngày hệ thống (R-08-11-44)");
        future.Lines.Select(x => x.ReservationId).Should().Equal(order2);   // lọc đơn chỉ thu hẹp dòng, không đổi công nợ (R-08-11-45)
    }
}
