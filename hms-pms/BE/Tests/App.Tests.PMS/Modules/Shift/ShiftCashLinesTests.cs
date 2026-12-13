using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// «Chi tiết tiền mặt trong ca» (GET GetCashLines) và số đếm ở phiếu đóng ca (decisions #52): cột Đơn · Khách · Phòng, lọc theo cột, sắp, phân trang, tổng khớp lọc / cả khoản và đếm mù.
/// Bỏ hoa thường + dấu là việc của bảng so sánh SQL Server (SQLite dịch «chứa» thành <c>instr</c>) ⇒ ở đây canh CỘT nào mang bảng so sánh đó và lọc bằng chữ đúng hoa thường.
/// </summary>
public sealed class ShiftCashLinesTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private sealed record Seeded(int ShiftId, int First, int Second, int Third, int Refund);

    /// <summary>Ca có ba khoản thu (08:00 · 09:00 · 10:00), một hoàn, một nộp két, một chi và các dòng KHÔNG được tính.</summary>
    private async Task<Seeded> SeedAsync()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        var an = _rig.Reservation("BK-2026-00018", "Nguyễn Văn An");
        var bich = _rig.Reservation("BK-2026-00025", "Trần Thị Bích");
        var room101 = _rig.Room("101");
        var room205 = _rig.Room("205");

        var first = _rig.Transaction(shiftId, -300_000m, reservationId: an, roomId: room101, paymentRef: "POS-001", createdDate: "2026-01-01 08:00:00");
        var second = _rig.Transaction(shiftId, -120_000m, reservationId: bich, roomId: room205, paymentRef: "VCB-77", createdDate: "2026-01-01 09:00:00");
        var third = _rig.Transaction(shiftId, -500_000m, serviceName: "Đặt cọc tiền mặt", reservationId: an, createdDate: "2026-01-01 10:00:00");
        var refund = _rig.Transaction(shiftId, 50_000m, serviceName: "Hoàn tiền mặt", reservationId: bich, roomId: room205, createdDate: "2026-01-01 11:00:00");

        _rig.Transaction(shiftId, -200_000m, isCash: false, serviceName: "Thẻ", reservationId: an);          // không tiền mặt
        _rig.Transaction(shiftId, -80_000m, hasRealCash: false, reservationId: an);                          // sửa sổ
        var split = _rig.Transaction(shiftId, -70_000m, reservationId: an);                                  // cặp chết của lệnh chia
        _rig.Base.Execute($"UPDATE \"Transaction\" SET ReferentType = {FolioRules.ReferentSplit} WHERE Id = {split}");

        _rig.Movement(shiftId, 0, 200_000m, "Nộp két giữa ca", recipient: "Trần Minh Tuấn", createdDate: "2026-01-01 12:00:00");
        _rig.Movement(shiftId, 1, 40_000m, "Mua nước", approval: 1, recipient: "Anh Nam", createdDate: "2026-01-01 13:00:00");
        return new Seeded(shiftId, first, second, third, refund);
    }

    private async Task<ShiftCashLinesPageDTO> PageAsync(int kind, Action<ShiftCashLinesCommand>? set = null)
    {
        var command = new ShiftCashLinesCommand { Kind = kind };
        set?.Invoke(command);
        var request = _rig.Request();
        var response = await request.Service.GetCashLines(command);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data;
    }

    private async Task<int[]> IdsAsync(Action<ShiftCashLinesCommand> set, int kind = 0) => (await PageAsync(kind, set)).Items.Select(x => x.Id).ToArray();

    [Fact]
    public async Task PhieuDongCa_DemDongCungDieuKienVoiTong_VaBangKhopPhieu()
    {
        await SeedAsync();

        var sheet = (await _rig.Request().Service.GetCloseSheet()).Data;

        (sheet.CashInCount, sheet.CashOutCount, sheet.DropCount, sheet.PayoutCount).Should().Be((3, 1, 1, 1), "bỏ dòng không tiền mặt, sửa sổ, cặp chết của lệnh chia");
        foreach (var (kind, count, total) in new[] { (0, sheet.CashInCount, sheet.TotalCashIn), (1, sheet.CashOutCount, sheet.TotalCashOut), (2, sheet.DropCount, sheet.TotalDrop), (3, sheet.PayoutCount, sheet.TotalPayout) })
        {
            var page = await PageAsync(kind);
            (page.AllCount, page.AllAmount, page.Total, page.Amount, page.Items.Count).Should().Be((count, total, count, total, count), "loại {0}", kind);
        }
    }

    [Fact]
    public async Task DongThuHoan_KemMaDon_TenNguoiDat_SoPhong_KhoanCuaCaThiTrong()
    {
        var seed = await SeedAsync();

        var receipts = (await PageAsync(0)).Items;
        var drop = (await PageAsync(2)).Items.Single();

        receipts.Select(x => x.Id).Should().Equal([seed.Third, seed.Second, seed.First], "mặc định giờ ghi mới nhất trước");
        var first = receipts.Single(x => x.Id == seed.First);
        (first.ReservationRef, first.GuestName, first.RoomCode, first.Note, first.Amount).Should().Be(("BK-2026-00018", "Nguyễn Văn An", "101", "POS-001", 300_000m));
        receipts.Single(x => x.Id == seed.Third).RoomCode.Should().BeNull("giao dịch không gắn phòng");
        (drop.ReservationRef, drop.GuestName, drop.RoomCode, drop.Note, drop.Content).Should().Be(((string?)null, (string?)null, (string?)null, "Trần Minh Tuấn", "Nộp két giữa ca"));
    }

    [Fact]
    public async Task LocTheoCot_CacOLaVa_TongKhopLoc_TongCaKhoanKhongDoi()
    {
        var seed = await SeedAsync();

        (await IdsAsync(x => x.Who = "00025")).Should().Equal([seed.Second], "ô «Đơn · Khách · Phòng»: mã đơn");
        (await IdsAsync(x => x.Who = "Trần")).Should().Equal([seed.Second], "tên người đặt");
        (await IdsAsync(x => x.Who = "101")).Should().Equal([seed.First], "số phòng");
        (await IdsAsync(x => x.Content = "cọc")).Should().Equal([seed.Third]);
        (await IdsAsync(x => x.Ref = "VCB")).Should().Equal([seed.Second]);
        (await IdsAsync(x => x.Amount = 300_000m)).Should().Equal([seed.First], "số tiền bằng đúng");
        (await IdsAsync(x => { x.Who = "00018"; x.Amount = 500_000m; })).Should().Equal([seed.Third], "các ô là «và»");
        (await IdsAsync(x => x.Who = "  00025  ")).Should().Equal([seed.Second], "cắt khoảng trắng hai đầu");
        (await IdsAsync(x => x.Amount = 50_000m, kind: 1)).Should().Equal([seed.Refund], "hoàn: gõ số dương");

        var an = await PageAsync(0, x => x.Who = "00018");
        (an.Total, an.Amount, an.AllCount, an.AllAmount).Should().Be((2, 800_000m, 3, 920_000m));
        var none = await PageAsync(0, x => x.Who = "zzz");
        (none.Total, none.Amount, none.AllCount, none.AllAmount, none.Items.Count).Should().Be((0, 0m, 3, 920_000m, 0));
    }

    [Fact]
    public async Task LocKhoanCuaCa_NguoiNhan_LyDo_SoTien_BoQuaMaThamChieu()
    {
        await SeedAsync();

        (await PageAsync(2, x => x.Who = "Tuấn")).Total.Should().Be(1);
        (await PageAsync(2, x => x.Who = "Nam")).Total.Should().Be(0);
        (await PageAsync(3, x => x.Content = "nước")).Total.Should().Be(1);
        (await PageAsync(3, x => x.Amount = 40_000m)).Amount.Should().Be(40_000m);
        var none = await PageAsync(3, x => x.Amount = 41_000m);
        (none.Total, none.Amount, none.AllCount, none.AllAmount).Should().Be((0, 0m, 1, 40_000m));
        (await PageAsync(3, x => x.Ref = "khong-co")).Total.Should().Be(1, "khoản của ca không có mã tham chiếu: ô đó không áp");
    }

    [Fact]
    public async Task Sap_GioGhi_MaDon_SoTien_CotLaRoiVeGioGhi()
    {
        var seed = await SeedAsync();

        (await IdsAsync(x => { x.SortBy = "amount"; x.SortType = "asc"; })).Should().Equal([seed.Second, seed.First, seed.Third]);
        (await IdsAsync(x => { x.SortBy = "AMOUNT"; x.SortType = "desc"; })).Should().Equal([seed.Third, seed.First, seed.Second]);
        (await IdsAsync(x => { x.SortBy = "who"; x.SortType = "asc"; })).Should().Equal([seed.First, seed.Third, seed.Second], "cùng mã đơn thì theo mã dòng");
        (await IdsAsync(x => { x.SortBy = "who"; x.SortType = "desc"; })).Should().Equal([seed.Second, seed.Third, seed.First]);
        (await IdsAsync(x => { x.SortBy = "time"; x.SortType = "asc"; })).Should().Equal([seed.First, seed.Second, seed.Third]);
        (await IdsAsync(x => x.SortBy = "UserId")).Should().Equal([seed.Third, seed.Second, seed.First], "cột lạ ⇒ giờ ghi mới nhất trước");
    }

    [Fact]
    public async Task SapKhoanCuaCa_TheoNguoiNhan_VaSoTien()
    {
        var shiftId = await _rig.OpenAsync();
        var binh = _rig.Movement(shiftId, 0, 900_000m, "a", recipient: "Bình", createdDate: "2026-01-01 08:00:00");
        var an = _rig.Movement(shiftId, 0, 100_000m, "b", recipient: "An", createdDate: "2026-01-01 09:00:00");

        (await IdsAsync(x => { x.SortBy = "who"; x.SortType = "asc"; }, kind: 2)).Should().Equal([an, binh]);
        (await IdsAsync(x => { x.SortBy = "amount"; x.SortType = "desc"; }, kind: 2)).Should().Equal([binh, an]);
        (await IdsAsync(_ => { }, kind: 2)).Should().Equal([an, binh], "mặc định giờ ghi mới nhất trước");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task PhanTrang_MacDinh10_Tran50_KhongCoTran100Dong(int kind)
    {
        var shiftId = await _rig.OpenAsync();
        for (var i = 0; i < 120; i++)
        {
            if (kind == 0) _rig.Transaction(shiftId, -1_000m);
            else _rig.Movement(shiftId, 0, 1_000m, "Nộp " + i);
        }

        var first = await PageAsync(kind);
        var last = await PageAsync(kind, x => x.PageIndex = 12);
        var beyond = await PageAsync(kind, x => x.PageIndex = 13);
        var clamped = await PageAsync(kind, x => x.PageSize = 500);
        var seen = new List<int>();
        for (var page = 1; page <= 6; page++)
        {
            var index = page;
            seen.AddRange(await IdsAsync(x => { x.PageSize = 20; x.PageIndex = index; }, kind));
        }

        (first.Items.Count, first.Total, first.AllCount, first.AllAmount).Should().Be((10, 120, 120, 120_000m));
        last.Items.Count.Should().Be(10, "dòng thứ 111…120 vẫn đọc được (bỏ trần 100 dòng mới nhất)");
        (beyond.Items.Count, beyond.Total, beyond.Amount).Should().Be((0, 120, 120_000m));
        clamped.Items.Count.Should().Be(50);
        seen.Should().OnlyHaveUniqueItems("cùng giờ ghi thì theo mã dòng nên không lặp / sót giữa các trang").And.HaveCount(120);
    }

    [Fact]
    public async Task ONhapSai_TuChoi_KhongDuLieu_VaDemMuGiuNguyen()
    {
        await SeedAsync();
        var dai = new string('a', ShiftRules.CashLineFindMaxLength + 1);

        foreach (var command in new[]
                 {
                     new ShiftCashLinesCommand { Who = dai }, new ShiftCashLinesCommand { Content = dai }, new ShiftCashLinesCommand { Ref = dai },
                     new ShiftCashLinesCommand { Amount = -1m }, new ShiftCashLinesCommand { Amount = ShiftRules.CashMax + 1 },
                 })
        {
            var rejected = await _rig.Request().Service.GetCashLines(command);
            (rejected.Status, rejected.Message).Should().Be((false, ShiftRules.MsgFilterInvalid));
        }

        (await PageAsync(0, x => x.Who = new string('a', ShiftRules.CashLineFindMaxLength))).Total.Should().Be(0, "đúng 100 ký tự vẫn nhận");

        (await _rig.Request(ShiftRig.Manager).Service.GetCashLines(new ShiftCashLinesCommand { Who = "00018" })).Message.Should().Be("Bạn chưa mở ca", "người khác không dò được ca bằng ô lọc");
        _rig.SetSetting(1, threshold: 10_000m);
        var sheet = (await _rig.Request().Service.GetCloseSheet()).Data;
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = sheet.ExpectedCash - 500_000m, ExpectedCashSeen = sheet.ExpectedCash, DifferenceReason = "Thiếu", RequestId = "c-pending" });
        var pending = await _rig.Request().Service.GetCashLines(new ShiftCashLinesCommand { Amount = 300_000m });
        pending.Status.Should().BeFalse("ca chờ duyệt không xem chi tiết");
        pending.Data.Should().BeNull("không dòng, không số đếm, không tổng");
    }

    [Fact]
    public async Task DonVaPhongCuaKhachSanKhac_KhongLoVaoDong()
    {
        var shiftId = await _rig.OpenAsync();
        var other = _rig.Reservation("BK-KHAC", "Khách khách sạn khác", hotelId: 2);
        var otherRoom = _rig.Room("999", hotelId: 2);
        _rig.Transaction(shiftId, -10_000m, reservationId: other, roomId: otherRoom);

        var line = (await PageAsync(0)).Items.Single();

        (line.ReservationRef, line.GuestName, line.RoomCode).Should().Be(((string?)null, (string?)null, (string?)null));
        (await PageAsync(0, x => x.Who = "BK-KHAC")).Total.Should().Be(0);
    }

    [Fact]
    public async Task LocChu_MoiCotDungBangSoSanhBoDauCuaLoi()
    {
        await SeedAsync();
        var sql = new List<string>();
        var service = _rig.Request(sql: sql.Add).Service;

        await service.GetCashLines(new ShiftCashLinesCommand { Kind = 0, Who = "a", Content = "b", Ref = "c" });
        await service.GetCashLines(new ShiftCashLinesCommand { Kind = 2, Who = "a", Content = "b" });

        var text = string.Join('\n', sql);
        var collate = "COLLATE " + AccentInsensitiveFilter.Collation;
        foreach (var column in new[] { "BookingReference", "OrdererFullName", "Code", "ServiceName", "PaymentRef", "Recipient", "Reason" })
            text.Should().MatchRegex($"\"{column}\" {collate}", "cột {0} phải tìm không phân biệt hoa thường và dấu", column);
    }

    [Fact]
    public void CauTruyVan_DichDuocTrenSqlServer_NoiDonVaPhongTheoKhachSan()
    {
        using var db = new OperationalContext(new DbContextOptionsBuilder<OperationalContext>()
            .UseSqlServer("Server=offline.invalid,1433;Database=NoDb;User Id=x;Password=x;Connect Timeout=1;TrustServerCertificate=true").Options);
        var filter = new ShiftCashLineFilter("Nguyen", "coc", "POS", null, ShiftCashLineFilter.SortAmount, Ascending: true, PageIndex: 2, PageSize: 10);

        var rows = TransactionRepository.CashLineRows(db.Set<Transaction>().IgnoreQueryFilters(), db.Set<App.Modules.PMS.Domain.Reservation>().IgnoreQueryFilters(),
            db.Set<App.Modules.PMS.Domain.Room>().IgnoreQueryFilters(), receipts: true);
        var sql = filter.Sort(TransactionRepository.MatchCashLines(rows, filter), x => x.Amount, x => x.Id).Skip(filter.Skip).Take(filter.PageSize).ToQueryString();

        sql.Should().Contain("LEFT JOIN").And.Contain("[HotelId]").And.Contain("COLLATE " + AccentInsensitiveFilter.Collation).And.Contain("ORDER BY").And.Contain("OFFSET");
    }
}
