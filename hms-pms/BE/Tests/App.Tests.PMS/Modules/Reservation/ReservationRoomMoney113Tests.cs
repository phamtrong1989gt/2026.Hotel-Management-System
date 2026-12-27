using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đợt #113 (dev CHỐT 2026-12-05 — Reservation decisions #113): ba cột tiền mỗi phòng-đơn của lưới «Phòng &amp; giá» — «Tiền DV» (<c>FolioCharges</c>), «Đã TT» (<c>FolioPaid</c>, số dương),
/// tiền phòng đã ghi (<c>FolioRoomPosted</c>, tooltip) — đọc từ <see cref="FolioOrderBalance.RoomMoney"/> CÙNG lần đọc VW-06 với số dư (không thêm truy vấn), quy ước decisions #94.6 (không trang 100).
/// Trang 100 chỉ do Huỷ giao dịch ghi THEO CẶP (gốc + đảo dấu cùng Folio — R-08-04-14 / R-08-04-27, R-08-09-4 / 5) ⇒ cộng về 0 ⇒ «Tiền DV − Đã TT = Số dư Folio» với mọi phòng-đơn.
/// Folio THẬT trên cùng SQLite (lessons #3).
/// </summary>
public sealed class ReservationRoomMoney113Tests : IDisposable
{
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Gieo một cặp HUỶ đúng luật Huỷ giao dịch (gốc chuyển trang 100 + giao dịch đảo dấu trang 100, cùng Folio — FolioService.Cancel).</summary>
    private void SeedCancelledPair(int reservation, int? folioRoom, decimal total, string? binding = null, byte nature = 0, byte? paymentKind = null)
    {
        var root = _rig.SeedTransaction(reservation, folioRoom, folioRoom, total, binding, D, page: 100, nature: nature, paymentKind: paymentKind);
        var reversal = _rig.SeedTransaction(reservation, folioRoom, folioRoom, -total, binding, D, page: 100, nature: nature, paymentKind: paymentKind);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET ReferentType = 0, ReferentId = {reversal} WHERE Id = {root}");
        _rig.Base.Execute($"UPDATE \"Transaction\" SET ReferentType = 1, ReferentId = {root} WHERE Id = {reversal}");
    }

    /// <summary>
    /// Đơn ba phòng-đơn (A, B, C — nhận hôm nay, 2 đêm) + sổ quỹ chung:
    /// A: tiền phòng 500.000 + EAL_OUT 50.000 + minibar 120.000 + giảm giá −20.000; thu −300.000, cọc −100.000, hoàn +40.000; cặp huỷ trang 100 (phí 999.000 và thu −80.000).
    /// B: tiền phòng 400.000; thu −400.000. C: chưa có giao dịch. Chung: giặt là 70.000, cọc −500.000, cặp huỷ trang 100 (phí 33.000).
    /// </summary>
    private (int Reservation, int A, int B, int C) SeedOrder()
    {
        var (reservation, a) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);
        var b = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        var c = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        foreach (var room in new[] { a, b, c })
            for (var n = 0; n < 2; n++)
                _rig.SeedPrice(room, D.AddDays(n), 500_000);

        _rig.SeedTransaction(reservation, a, a, 500_000, "ROOM_DAY", D);
        _rig.SeedTransaction(reservation, a, a, 50_000, "EAL_OUT", D);
        _rig.SeedTransaction(reservation, a, a, 120_000, "MINIBAR", D);
        _rig.SeedTransaction(reservation, a, a, -20_000, "DISCOUNT", D);                       // giảm giá / điều chỉnh âm — giữ dấu
        _rig.SeedTransaction(reservation, a, a, -300_000, dateSystem: D, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(reservation, a, a, -100_000, dateSystem: D, nature: 1, paymentKind: 1);
        _rig.SeedTransaction(reservation, a, a, 40_000, dateSystem: D, nature: 1, paymentKind: 2);   // hoàn tiền (lưu dương)
        SeedCancelledPair(reservation, a, 999_000, "MINIBAR");
        SeedCancelledPair(reservation, a, -80_000, nature: 1, paymentKind: 0);

        _rig.SeedTransaction(reservation, b, b, 400_000, "ROOM_DAY", D);
        _rig.SeedTransaction(reservation, b, b, -400_000, dateSystem: D, nature: 1, paymentKind: 0);

        _rig.SeedTransaction(reservation, null, null, 70_000, "LAUNDRY", D);                    // Folio chung — KHÔNG thuộc phòng-đơn nào
        _rig.SeedTransaction(reservation, null, null, -500_000, dateSystem: D, nature: 1, paymentKind: 1);
        SeedCancelledPair(reservation, null, 33_000, "LAUNDRY");
        return (reservation, a, b, c);
    }

    private static (decimal? Charges, decimal? Paid, decimal? Posted, decimal? Balance) Money(ReservationRoomDTO x) => (x.FolioCharges, x.FolioPaid, x.FolioRoomPosted, x.FolioBalance);

    private static (decimal? Charges, decimal? Paid, decimal? Posted, decimal? Balance) Money(ReservationPriceGridRowDTO x) => (x.FolioCharges, x.FolioPaid, x.FolioRoomPosted, x.FolioBalance);

    [Fact]
    public async Task BaCot_DungTungPhongDon_SearchRooms_VaLuoiGia_CungSo()
    {
        var (reservation, a, b, c) = SeedOrder();
        var r = _rig.Request();

        var rooms = (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;
        var grid = (await r.Service.GetPriceGrid(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;

        Money(rooms.Single(x => x.Id == a)).Should().Be(((decimal?)650_000m, (decimal?)360_000m, (decimal?)550_000m, (decimal?)290_000m),
            "DV = 500.000 + 50.000 + 120.000 − 20.000 (giữ dấu); TT = 300.000 + 100.000 − 40.000 (đổi dấu); tiền phòng = ROOM_DAY + EAL_OUT; số dư = DV − TT");
        Money(rooms.Single(x => x.Id == b)).Should().Be(((decimal?)400_000m, (decimal?)400_000m, (decimal?)400_000m, (decimal?)0m));
        Money(rooms.Single(x => x.Id == c)).Should().Be(((decimal?)0m, (decimal?)0m, (decimal?)0m, (decimal?)0m), "chưa có giao dịch ⇒ 0 (không null)");
        foreach (var row in grid.Rows)
            Money(row).Should().Be(Money(rooms.Single(x => x.Id == row.ReservationRoomId)), "lưới giá CÙNG nguồn với SearchRooms");
        (await r.Service.GetRoom(a)).Data.FolioCharges.Should().Be(650_000, "GetRoom cùng hàm dựng dòng");
    }

    [Fact]
    public async Task Trang100_BiBo_KhoiDV_TT_VaDangThuc_DVTruTT_BangSoDu_MoiPhongDon()
    {
        var (reservation, a, _, _) = SeedOrder();
        var r = _rig.Request();

        var rooms = (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;

        var rowA = rooms.Single(x => x.Id == a);
        rowA.FolioCharges.Should().Be(650_000, "cặp huỷ 999.000 ở trang 100 KHÔNG vào «Tiền DV»");
        rowA.FolioPaid.Should().Be(360_000, "cặp huỷ thu −80.000 ở trang 100 KHÔNG vào «Đã TT»");
        foreach (var row in rooms)
            (row.FolioCharges - row.FolioPaid).Should().Be(row.FolioBalance, $"phòng của đơn {row.Id}: số dư VW-06 tính CẢ trang 100 nhưng cặp huỷ cộng về 0 ⇒ DV − TT = số dư");
        var order = (await r.BalanceView.GetOrderBalanceAsync(reservation))!;
        foreach (var folio in order.Folios.Where(x => x.FolioReservationRoomId is not null))
        {
            var money = order.RoomMoney.GetValueOrDefault(folio.FolioReservationRoomId!.Value) ?? new FolioListMoney(0, 0, 0, 0, 0);
            (money.Charges + money.Paid).Should().Be(folio.Balance, "VW-06: cùng một lần đọc — khối tiền phòng của đơn khớp số dư Folio phòng của đơn");
        }
    }

    /// <summary>
    /// Dòng trang 100 LẺ (không có cặp — chỉ có ở dữ liệu ghi NGOÀI ứng dụng: nhập tay / chuyển dữ liệu cũ): «Tiền DV» / «Đã TT» BỎ nó (#94.6) còn số dư VW-06 vẫn cộng (R-08-09-4 — công thức số dư
    /// KHÔNG đổi) ⇒ đẳng thức lệch đúng bằng dòng lẻ — trường hợp lệch được ghi ở decisions #113. Cặp huỷ đúng luật thì không lệch (ca trên).
    /// </summary>
    [Fact]
    public async Task Trang100Le_DuLieuNgoaiUngDung_BiBoODVTT_SoDuVanCong_LechDungBangDongLe()
    {
        var (reservation, _, b, _) = SeedOrder();
        _rig.SeedTransaction(reservation, b, b, 77_000, "MINIBAR", D, page: 100);              // trang 100 không có giao dịch đảo dấu
        _rig.SeedTransaction(reservation, b, b, -11_000, dateSystem: D, page: 100, nature: 1, paymentKind: 0);

        var row = (await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data.Single(x => x.Id == b);

        (row.FolioCharges, row.FolioPaid).Should().Be(((decimal?)400_000m, (decimal?)400_000m), "trang 100 KHÔNG vào «Tiền DV» / «Đã TT»");
        row.FolioBalance.Should().Be(66_000, "số dư VW-06 giữ công thức cũ — cộng CẢ trang 100");
        (row.FolioBalance - (row.FolioCharges - row.FolioPaid)).Should().Be(66_000, "lệch đúng bằng tổng dòng trang 100 lẻ");
    }

    [Fact]
    public async Task FolioChung_KhongLotVaoPhongNao_TongDVPhong_CongDVFolioChung_BangServiceAmountCuaDon()
    {
        var (reservation, a, b, c) = SeedOrder();
        var r = _rig.Request();

        var rooms = (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;
        var list = (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { PageSize = 50 })).Data.Single(x => x.Id == reservation);
        var order = (await r.BalanceView.GetOrderBalanceAsync(reservation))!;

        order.RoomMoney.Keys.Should().BeEquivalentTo(new[] { a, b }, "Folio chung (FolioReservationRoomId null) không có khoá; C chưa có giao dịch");
        rooms.Sum(x => x.FolioCharges).Should().Be(1_050_000, "giặt là 70.000 của Folio chung KHÔNG lọt vào phòng nào");
        rooms.Sum(x => x.FolioPaid).Should().Be(760_000, "cọc 500.000 của Folio chung KHÔNG lọt vào phòng nào");
        (rooms.Sum(x => x.FolioCharges) + 70_000).Should().Be(list.ServiceAmount, "Σ DV phòng của đơn + DV Folio chung = «Tổng tiền dịch vụ» của đơn (danh sách — #94.6)");
        (rooms.Sum(x => x.FolioRoomPosted) + 0).Should().Be(list.RoomPostedAmount, "tiền phòng đã ghi chỉ ở Folio phòng của đơn");
        (rooms.Sum(x => x.FolioPaid) + 500_000).Should().Be(-list.PaidAmount, "Σ TT phòng của đơn + TT Folio chung = đã thu của đơn (đổi dấu)");
        rooms.Single(x => x.Id == c).FolioCharges.Should().Be(0);
    }

    /// <summary>#145 · #147: ba số đi theo phòng ĐÍNH VÀO giao dịch. Thu ở sổ quỹ chung không đính phòng ⇒ phòng dùng dịch vụ còn THIẾU; «Số dư Folio» của VW-06 không đổi.</summary>
    [Fact]
    public async Task TienTheoPhongDinhVaoGiaoDich_ThuKhongDinhPhongThiPhongConThieu()
    {
        var (reservation, a) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);
        var b = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        foreach (var room in new[] { a, b })
            _rig.SeedPrice(room, D, 500_000);
        _rig.SeedTransaction(reservation, null, a, 1_200_000, "ROOM_DAY", D);                     // phòng A dùng, ghi sổ quỹ chung
        _rig.SeedTransaction(reservation, null, a, 100_000, "MINIBAR", D);
        _rig.SeedTransaction(reservation, a, b, 80_000, "LAUNDRY", D);                            // phòng B dùng, Folio phòng A chịu nợ
        _rig.SeedTransaction(reservation, a, 999_999, 5_000, "LAUNDRY", D);                       // không đính phòng nào của đơn
        _rig.SeedTransaction(reservation, null, null, -1_300_000, dateSystem: D, nature: 1, paymentKind: 0);   // thu không đính phòng

        var rooms = (await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;

        Money(rooms.Single(x => x.Id == a)).Should().Be(((decimal?)1_300_000m, (decimal?)0m, (decimal?)1_200_000m, (decimal?)85_000m),
            "DV = tiền phòng + minibar phòng dùng; khoản thu không đính phòng KHÔNG tính; số dư Folio VW-06 chỉ tính dòng trên Folio phòng");
        Money(rooms.Single(x => x.Id == b)).Should().Be(((decimal?)80_000m, (decimal?)0m, (decimal?)0m, (decimal?)0m));
    }

    /// <summary>#147: tiền phòng A đẩy sang Folio phòng B để B trả — khoản thu trên Folio B ĐÍNH phòng nào thì tính cho phòng đó.</summary>
    [Fact]
    public async Task ThuTrenFolioKhac_TinhChoPhongDinhVaoKhoanThu()
    {
        var (reservation, a) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);
        var b = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2);
        foreach (var room in new[] { a, b })
            _rig.SeedPrice(room, D, 500_000);
        _rig.SeedTransaction(reservation, b, a, 300_000, "ROOM_DAY", D);   // phòng A dùng, đã chuyển sang Folio B
        _rig.SeedTransaction(reservation, b, b, 500_000, "ROOM_DAY", D);
        _rig.SeedTransaction(reservation, b, a, -300_000, dateSystem: D, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(reservation, b, b, -200_000, dateSystem: D, nature: 1, paymentKind: 0);

        var rooms = (await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;

        rooms.Single(x => x.Id == a).Should().Match<ReservationRoomDTO>(x => x.FolioCharges == 300_000 && x.FolioPaid == 300_000);
        rooms.Single(x => x.Id == b).Should().Match<ReservationRoomDTO>(x => x.FolioCharges == 500_000 && x.FolioPaid == 200_000);
    }

    [Fact]
    public async Task KhongThemTruyVan_SoLenhSql_KhongTangTheoSoPhongDon_MotLanDocGiaoDichChoSoDuVaBaCot()
    {
        int SeedRooms(string reference, int count)
        {
            var (reservation, first) = _rig.SeedBooking(reference, checkIn: D.AddHours(14), days: 2);
            var ids = new List<int> { first };
            for (var i = 1; i < count; i++)
                ids.Add(_rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2));
            foreach (var id in ids)
            {
                _rig.SeedPrice(id, D, 500_000);
                _rig.SeedTransaction(reservation, id, id, 500_000, "ROOM_DAY", D);
                _rig.SeedTransaction(reservation, id, id, -200_000, dateSystem: D, nature: 1, paymentKind: 0);
            }

            return reservation;
        }

        var small = SeedRooms("BK-2026-00001", 2);
        var large = SeedRooms("BK-2026-00002", 40);
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = small, PageSize = 100 })).Status.Should().BeTrue();   // làm nóng bộ nhớ đệm khách sạn

        counter.Enabled = true;
        (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = small, PageSize = 100 })).Data.Should().HaveCount(2);
        var smallCommands = counter.Commands.ToList();
        counter.Commands.Clear();
        var big = (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = large, PageSize = 100 })).Data;

        big.Should().HaveCount(40).And.OnlyContain(x => x.FolioCharges == 500_000 && x.FolioPaid == 200_000 && x.FolioBalance == 300_000);
        counter.Commands.Count.Should().Be(smallCommands.Count, "40 phòng không thêm lệnh SQL nào so với 2 (không N+1)");
        static int TransactionReads(IEnumerable<string> commands) => commands.Count(x => x.Contains("FROM \"Transaction\"", StringComparison.Ordinal));
        TransactionReads(smallCommands).Should().Be(2, "chỉ hai lần đọc Transaction của VW-06 GetOrderBalanceAsync (gom bill + chiếu cột) — #113 lấy ba cột từ CÙNG lượt, không thêm truy vấn");
        TransactionReads(counter.Commands).Should().Be(2);
    }
}
