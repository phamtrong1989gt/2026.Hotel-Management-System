using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI Phiếu thanh toán Folio (F-08-07; ĐỢT 2 · A-111): chỉ đọc, chỉ giao dịch HIỆU LỰC, số cuối theo D89, thông tin khách riêng từng trang, in được mọi trạng thái Folio, một dòng nhật ký KHÔNG chứa dữ liệu cá nhân, cô lập khách sạn / đơn.
/// Mỗi nhánh có ĐỘT BIẾN (đổi công thức / bỏ lọc ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioReceiptTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedExample(int? folio = -1, int page = 1)
    {
        var room = folio == -1 ? _rig.Room : folio;
        _rig.SeedTransaction(_rig.Reservation, room, _rig.WaterService, 1_155_000m, page: page);
        _rig.SeedTransaction(_rig.Reservation, room, _rig.CardService, -600_000m, page: page, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(_rig.Reservation, room, _rig.CardService, -200_000m, page: page, nature: 1, paymentKind: 1);
        _rig.SeedTransaction(_rig.Reservation, room, _rig.CardService, 50_000m, page: page, nature: 1, paymentKind: 2);
        _rig.SeedTransaction(_rig.Reservation, room, _rig.CardService, -205_000m, page: page, nature: 1, paymentKind: 3);
    }

    [Fact]
    public void SoCuoiPhieu_DungViDuDacTa_DaThanhToanTruHoanTien_CongNoDongRieng_ConLaiKhopTong()
    {
        var totals = FolioRules.ReceiptTotals([(0, null, 1_155_000m), (1, (byte?)0, -600_000m), (1, (byte?)1, -200_000m), (1, (byte?)2, 50_000m), (1, (byte?)3, -205_000m)]);

        totals.Should().Be((1_155_000m, 750_000m, 205_000m, 200_000m));
        (totals.Service - totals.Paid - totals.Receivable).Should().Be(totals.Balance, "Còn lại = dịch vụ − đã thanh toán − công nợ");
        FolioRules.ReceiptTotals([(1, (byte?)0, -100_000m), (1, (byte?)2, 100_000m)]).Paid.Should().Be(0m, "hoàn hết số đã thanh toán");
    }

    [Fact]
    public async Task Phieu_ViDuDacTa_SoCuoiVaThanBang_ChiGiaoDichHieuLuc_KhongPhaiHoaDon()
    {
        var request = _rig.Request(FolioRig.Owner);
        SeedExample();
        var cancelled = await _rig.PostAsync(request, _rig.WaterService, 100m, "x");
        (await request.Service.CancelTransaction(_rig.Cancel("c", "Sai", cancelled))).Status.Should().BeTrue();   // cặp huỷ ở trang 100 KHÔNG in

        var response = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var body = response.Data.Body!;
        (body.ServiceTotal, body.PaidTotal, body.ReceivableTotal, body.Balance).Should().Be((1_155_000m, 750_000m, 205_000m, 200_000m));
        body.Title.Should().Be("PHIẾU THANH TOÁN FOLIO");
        body.Disclaimer.Should().Be("Phiếu này không có giá trị hoá đơn");
        body.Sections.Should().ContainSingle();
        var lines = body.Sections[0].Groups.SelectMany(x => x.Lines).ToList();
        lines.Should().HaveCount(5, "5 giao dịch hiệu lực; cặp giao dịch huỷ (trang 100) không in");
        lines.Where(x => x.Total < 0).Should().HaveCount(3, "thành tiền GIỮ dấu của Total");
        body.Sections[0].Groups.Select(x => x.ServiceTypeName).Should().Equal(["Dịch vụ", "Thanh toán"], "nhóm theo loại dịch vụ");
        body.Sections[0].Balance.Should().Be(200_000m);
        response.Data.Folios.Select(x => x.FolioKey).Should().Equal([0, _rig.Room], "MAIN luôn có, đứng đầu");
        response.Data.Folios.Single(x => x.FolioKey == _rig.Room).Pages.Should().Equal([1], "trang 100 không có trong danh sách trang");
    }

    [Fact]
    public async Task Phieu_TatCaTrang_MoiTrangMotPhanKemThongTinKhachRiengCuaTrang_ChonMotTrangChiPhanDo()
    {
        var request = _rig.Request(FolioRig.Owner);
        SeedExample(page: 1);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 10_000m, page: 2);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 999m, page: 1);   // giao dịch của MAIN KHÔNG được lọt vào phiếu của Folio phòng
        var saved = await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _rig.Reservation, FolioReservationRoomId = _rig.Room, Page = 1, ReceiverName = "Công ty Alpha", ReceiverTaxCode = "0101234567", RequestId = "pi" });
        saved.Status.Should().BeTrue(saved.Message + request.Errors);

        var all = (await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room })).Data.Body!;
        var onlyTwo = (await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 2 })).Data.Body!;

        all.Sections.Select(x => x.Page).Should().Equal([1, 2]);
        all.Sections[0].Info.Should().NotBeNull();
        all.Sections[0].Info!.ReceiverName.Should().Be("Công ty Alpha");
        all.Sections[1].Info.Should().BeNull("bill chưa nhập thông tin khách thì KHÔNG in phần này");
        all.Balance.Should().Be(210_000m, "tổng cộng các trang");
        onlyTwo.Sections.Should().ContainSingle().Which.Balance.Should().Be(10_000m);
        onlyTwo.Balance.Should().Be(10_000m);
    }

    [Fact]
    public async Task Phieu_FolioChuaCoGiaoDich_IsEmpty_TrangKhongCoGiaoDichHoacTrang100_BiTuChoi_FolioDaDongSoVanIn()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 5_000m);
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        (await request.Service.CancelTransaction(_rig.Cancel("c", "Sai", id))).Status.Should().BeTrue();

        var empty = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });
        var main = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = 0 });
        var badPage = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = closedRoom, Page = 4 });
        var cancelPage = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 100 });
        var closed = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = closedRoom });

        empty.Data.Body!.IsEmpty.Should().BeTrue("Folio chỉ còn cặp huỷ ⇒ chưa có giao dịch hiệu lực");
        empty.Data.Body.EmptyMessage.Should().Be("Folio này chưa có giao dịch");
        empty.Data.Body.Balance.Should().Be(0m);
        main.Data.Body!.IsEmpty.Should().BeTrue("MAIN luôn chọn được");
        badPage.Status.Should().BeFalse();
        badPage.Message.Should().Be("Trang không có giao dịch hiệu lực");
        cancelPage.Status.Should().BeFalse("trang 100 KHÔNG in");
        closed.Status.Should().BeTrue("Folio đã đóng sổ (phòng-đơn Checkout) VẪN in được (R-08-07-5)");
        closed.Data.Body!.Balance.Should().Be(5_000m);
    }

    [Fact]
    public async Task Phieu_ChiLietKeFolio_KhiChuaChon_DonKhachSanKhacHoacFolioDonKhac_KhongTtTrenDuLieu()
    {
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var (_, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var request = _rig.Request(FolioRig.Owner);
        SeedExample();

        var list = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation });
        var foreignReservation = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = foreignOrder, FolioKey = foreignRoom });
        var otherOrderFolio = await request.Service.ReceiptView(new FolioReceiptQuery { ReservationId = _rig.Reservation, FolioKey = otherRoom });

        list.Data.Body.Should().BeNull("chưa chọn Folio ⇒ chỉ danh sách (nút IN PHIẾU khoá)");
        list.Data.Folios.Should().HaveCount(2);
        foreignReservation.Status.Should().BeFalse();
        foreignReservation.Message.Should().Be("Dữ liệu không tồn tại");
        otherOrderFolio.Status.Should().BeFalse("Folio của đơn khác không phải Folio của đơn này");
    }

    [Fact]
    public async Task InPhieu_ChiGhiMotDongNhatKy_KhongNoiDungPhieuKhongDuLieuCaNhan_KhongGhiSoCai()
    {
        var request = _rig.Request(FolioRig.Owner);
        SeedExample();
        (await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _rig.Reservation, FolioReservationRoomId = _rig.Room, Page = 1, ReceiverName = "Công ty Alpha", ReceiverEmail = "a@b.vn", RequestId = "pi" })).Status.Should().BeTrue();
        var logsBefore = _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"");
        var rowsBefore = _rig.Transactions();
        var requestsBefore = _rig.Requests();

        var response = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1 });
        var allPages = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = _rig.Reservation, FolioKey = 0 });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Logged.Should().BeTrue();
        allPages.Status.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsBefore + 2, "MỘT dòng mỗi lần IN");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ReceiptPrint:%'").Should().Be(2);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ReceiptPrint:%' AND (Action LIKE '%Alpha%' OR Action LIKE '%a@b.vn%' OR Action LIKE '%1,155%' OR Action LIKE '%Khách%')").Should().Be(0, "KHÔNG ghi nội dung phiếu, dữ liệu cá nhân hay tên người đặt (R-08-07-15)");
        _rig.Base.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'ReceiptPrint:%' ORDER BY Id").Should().Equal([$"ReceiptPrint: đơn {_rig.Reservation}, Folio {_rig.Room}, trang 1", $"ReceiptPrint: đơn {_rig.Reservation}, Folio MAIN, trang tất cả"]);
        _rig.Transactions().Should().Be(rowsBefore, "chỉ đọc + nhật ký, không ghi sổ cái");
        _rig.Requests().Should().Be(requestsBefore, "lệnh nhẹ: không CommandRequest");
    }

    [Fact]
    public async Task InPhieu_DonHoacFolioKhacKhachSanHoacTrangKhongCo_BiTuChoi_KhongGhiNhatKy()
    {
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var (_, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var request = _rig.Request(FolioRig.Owner);
        SeedExample();
        var logsBefore = _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"");

        var foreignReservation = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = foreignOrder, FolioKey = foreignRoom });
        var otherOrderFolio = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = _rig.Reservation, FolioKey = otherRoom });
        var noPage = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 5 });
        var cancelPage = await request.Service.ReceiptPrint(new LogFolioReceiptPrintCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 100 });

        foreignReservation.Message.Should().Be("Dữ liệu không tồn tại");
        otherOrderFolio.Message.Should().Be("Dữ liệu không tồn tại");
        noPage.Message.Should().Be("Trang không có giao dịch hiệu lực");
        cancelPage.Status.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsBefore, "từ chối ⇒ KHÔNG ghi nhật ký");
    }
}
