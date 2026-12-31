using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI đọc (F-08-01; R-08-01-4…14): số dư Folio / đơn tính ra từ giao dịch (kể cả trang 100), MAIN đứng đầu, ba bộ đếm công tắc, lọc, bảng giao dịch có dòng nhóm tính trên MỌI giao dịch khớp + phân trang 50, ô «Tổng giảm giá toàn đơn»,
/// cờ <c>SourceShiftClosed</c> (R-08-04-18; vòng sửa #31 minor 7) KHÔNG lộ số của ca. Đột biến đã chạy: đảo dấu số dư · bỏ trang 100 khỏi số dư · bỏ lọc trang · nhóm chỉ trên trang đang xem · SourceShiftClosed luôn false.
/// </summary>
public sealed class FolioReadTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GetFolio_SoDuTungFolio_MainDungDau_DemCongTac_KeCaTrang100TuTrietTieu()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var cancelled = await _rig.PostAsync(request, _rig.WaterService, 1m, "a");                 // 20,000 rồi huỷ
        await _rig.PostAsync(request, _rig.WaterService, 2m, "b");                                   // 40,000 phòng chính
        await _rig.PostAsync(request, _rig.WaterService, 3m, "c", folioRoom: null);                 // 60,000 MAIN
        (await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", cancelled))).Status.Should().BeTrue();
        var pay = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "pay", folioRoom: null));
        pay.Status.Should().BeTrue(pay.Message + request.Errors);

        var response = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var folios = response.Data.Folios;
        folios.Select(x => x.Code).Should().Equal("MAIN", _rig.Room.ToString(), second.ToString());
        folios.Select(x => x.Balance).Should().Equal(-40_000m, 40_000m, 0m);   // MAIN: 60,000 − 100,000 · phòng: 20,000 − 20,000 + 40,000 (cặp huỷ triệt tiêu)
        response.Data.TotalBalance.Should().Be(0m);
        (response.Data.CountNegative, response.Data.CountZero, response.Data.CountPositive).Should().Be((1, 1, 1));
        response.Data.TotalPaid.Should().Be(100_000m);

        var onlyDebt = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation, ShowZero = false, ShowNegative = false });
        onlyDebt.Data.Folios.Should().ContainSingle().Which.FolioKey.Should().Be(_rig.Room);
        (onlyDebt.Data.CountNegative, onlyDebt.Data.CountZero, onlyDebt.Data.CountPositive).Should().Be((1, 1, 1), "bộ đếm KHÔNG phụ thuộc công tắc");
        var found = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation, Search = second.ToString() });
        found.Data.Folios.Should().ContainSingle().Which.FolioKey.Should().Be(second);
        var pages = (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room })).Data.Pages;
        pages.First(x => x.Page == 1).Balance.Should().Be(40_000m);
        pages.Last().Page.Should().Be(100);
        pages.Last().Balance.Should().Be(0m);
    }

    [Fact]
    public async Task SearchTransactions_NhomTinhTrenMoiGiaoDichKhop_PhanTrangVaLocTheoDichVu_TongGiamGiaCuaBill()
    {
        var other = _rig.SeedService(_rig.RevenueType, "KHAC", "Dịch vụ khác", price: 1_000m);
        var discount = _rig.SeedService(_rig.RevenueType, "GG", "Giảm giá", net: true, discount: true);
        var request = _rig.Request(FolioRig.Owner);
        for (var i = 0; i < 3; i++)
            await _rig.PostAsync(request, _rig.WaterService, 1m, "w" + i);
        await _rig.PostAsync(request, other, 2m, "o");
        await _rig.PostAsync(request, _rig.WaterService, 1m, "p2", page: 2);       // bill khác — không lẫn
        (await request.Service.PostDiscount(new PostFolioDiscountCommand { ReservationId = _rig.Reservation, ServiceId = discount, FolioReservationRoomId = _rig.Room, Page = 1, IsPercent = false, Amount = 5_000m, Reason = "Giảm", ExpectedDate = FolioRig.Today, RequestId = "d" })).Status.Should().BeTrue();

        var first = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1, PageIndex = 1, PageSize = 2 });
        var filtered = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1, ServiceId = _rig.WaterService });

        first.Status.Should().BeTrue(first.Message + request.Errors);
        first.Data.Total.Should().Be(5);
        first.Data.Rows.Should().HaveCount(2);
        first.Data.Groups.Sum(x => x.Count).Should().Be(5, "dòng nhóm tính trên MỌI giao dịch khớp, không chỉ trang đang xem");
        first.Data.Groups.Sum(x => x.Total).Should().Be(60_000m + 2_000m - 5_000m);
        first.Data.DiscountTotal.Should().Be(-5_000m);
        filtered.Data.Total.Should().Be(3);
        filtered.Data.Rows.Should().OnlyContain(x => x.ServiceId == _rig.WaterService && x.Page == 1);
        filtered.Data.Groups.Should().ContainSingle();
    }

    [Fact]
    public async Task GetFolio_PhongChuaGanSo_MaPhongDeTrong_TimDuocBangChuChuaGan_KhongLayMain()
    {
        var request = _rig.Request(FolioRig.Owner);

        var all = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation });
        var found = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation, Search = "chưa gán" });

        all.Status.Should().BeTrue(all.Message + request.Errors);
        all.Data.Folios.Single(x => x.FolioKey == _rig.Room).RoomCode.Should().BeNull("giao diện tự đặt chữ «Chưa gán phòng»");
        found.Data.Folios.Should().ContainSingle("MAIN không phải phòng chưa gán").Which.FolioKey.Should().Be(_rig.Room);
    }

    [Fact]
    public async Task SourceShiftClosed_ChiTrueChoTienMatThuocCaDaChot_KhongLoSoCuaCa()
    {
        var shiftA = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var cash = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "cash"));
        var card = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 50_000m, requestId: "card"));
        var revenue = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");
        var open = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1 });
        open.Data.Rows.Should().OnlyContain(x => !x.SourceShiftClosed, "ca còn MỞ ⇒ không có ô tiền mặt thật");

        var closed = await _rig.Shift.Request(FolioRig.Owner).Service.Close(new CloseShiftCommand { CountedCash = 1_100_000m, ExpectedCashSeen = 1_100_000m, RequestId = "close-a" });
        closed.Status.Should().BeTrue(closed.Message);
        var after = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1 });
        var detail = await request.Service.GetTransaction(cash.Data.TransactionIds.Single());
        var detailCard = await request.Service.GetTransaction(card.Data.TransactionIds.Single());

        after.Data.Rows.Single(x => x.Id == cash.Data.TransactionIds.Single()).SourceShiftClosed.Should().BeTrue();
        after.Data.Rows.Where(x => x.Id != cash.Data.TransactionIds.Single()).Should().OnlyContain(x => !x.SourceShiftClosed);
        detail.Data.SourceShiftClosed.Should().BeTrue();
        detail.Data.ShiftId.Should().Be(shiftA);
        detailCard.Data.SourceShiftClosed.Should().BeFalse();
        revenue.Should().BeGreaterThan(0);
        typeof(FolioTransactionDTO).GetProperties().Select(x => x.Name).Should().NotContain(["ExpectedCash", "CountedCash", "Difference"], "đếm mù A-108");
    }

    [Fact]
    public async Task GetTransaction_DuCot_DongSanPham_VaGiaoDichDoiUng()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");
        (await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", id))).Status.Should().BeTrue();

        var detail = await request.Service.GetTransaction(id);

        detail.Status.Should().BeTrue(detail.Message + request.Errors);
        detail.Data.Total.Should().Be(40_000m);
        detail.Data.Page.Should().Be(100);
        detail.Data.RelatedIds.Should().ContainSingle();
        detail.Data.FolioName.Should().Be("chưa xếp");
        (await request.Service.GetTransaction(99_999)).Status.Should().BeFalse();
    }

    [Fact]
    public async Task GetFolio_MoMan_ChonSanFolioConNo_RoiFolioThua_DaCanThiSoQuyChung()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        async Task<int?> OpenAsync(int? key = null, string? search = null)
            => (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation, FolioKey = key, Search = search })).Data.SelectedFolioKey;

        (await OpenAsync()).Should().Be(0, "chưa phát sinh gì ⇒ sổ quỹ chung (Folio đầu danh sách)");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -30_000m, nature: 1, paymentKind: 0);
        (await OpenAsync()).Should().Be(_rig.Room, "không Folio nào còn nợ ⇒ Folio khách thừa");
        _rig.SeedTransaction(_rig.Reservation, second, _rig.WaterService, 50_000m);
        (await OpenAsync()).Should().Be(second, "Folio còn nợ đứng trước Folio thừa dù mã lớn hơn");
        (await OpenAsync(key: _rig.Room)).Should().Be(_rig.Room, "nơi gọi đã chỉ định thì giữ nguyên");
        (await OpenAsync(key: 0)).Should().Be(0, "chỉ định sổ quỹ chung thì không tự đổi");
        (await OpenAsync(search: "không có")).Should().BeNull("danh sách trống");
    }

    [Fact]
    public async Task SearchTransactions_XepTheoNgayHeThongRoiThuTuGhi_KhongTheoTenLoai()
    {
        var early = _rig.Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "AN"), ("Name", "Ăn uống"), ("Nature", 0), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var food = _rig.SeedService(early, "PHO", "Phở", price: 1_000m);
        var request = _rig.Request(FolioRig.Owner);
        var a = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 1_000m, dateSystem: "2026-11-20 00:00:00");
        var b = _rig.SeedTransaction(_rig.Reservation, _rig.Room, food, 2_000m, dateSystem: "2026-11-21 00:00:00");
        var c = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 3_000m, dateSystem: "2026-11-21 00:00:00");
        var late = _rig.SeedTransaction(_rig.Reservation, _rig.Room, food, 4_000m, dateSystem: "2026-11-19 00:00:00");   // ghi sau nhưng ngày hệ thống sớm hơn

        var all = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1 });
        var second = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = _rig.Room, Page = 1, PageIndex = 2, PageSize = 2 });

        all.Status.Should().BeTrue(all.Message + request.Errors);
        all.Data.Rows.Select(x => x.Id).Should().Equal(late, a, b, c);
        second.Data.Rows.Select(x => x.Id).Should().Equal([b, c], "trang sau nối đúng thứ tự");
    }

    [Theory]
    [InlineData(500_000, "còn nợ 500.000")]
    [InlineData(-150_000, "thừa 150.000")]
    [InlineData(0, "đã cân")]
    public void BalanceWords_ChuNoiChieu_SoLuonDuong(int balance, string expected)
        => App.Modules.PMS.Application.FolioRules.BalanceWords(balance).Should().Be(expected);
}
