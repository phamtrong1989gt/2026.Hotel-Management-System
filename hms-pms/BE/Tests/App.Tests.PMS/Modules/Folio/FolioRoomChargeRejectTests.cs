using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Các nhánh TỪ CHỐI của lệnh ghi tiền phòng (F-08-06): bill nằm trong hoá đơn, giờ ra tính tiền sai, phòng hết phù hợp loại tiền phòng, trang và ghi chú sai; kèm đích ghi khi đơn bật «tự chuyển về sổ quỹ chung».
/// Từ chối cả lệnh thì KHÔNG được để lại lô; từ chối một dòng thì dòng đó Lỗi và không có giao dịch.
/// </summary>
public sealed class FolioRoomChargeRejectTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <summary>Gieo khách sạn, dịch vụ tiền phòng ngày (thuế 8, phí 5) và giá đêm của phòng chính.</summary>
    public FolioRoomChargeRejectTests()
    {
        _rig.SetHotel();
        _rig.SeedBound(FolioRules.BindingRoomDay, tax: 8, charge: 5);
        _rig.SeedNight(_rig.Room, 1_000_000m);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static decimal Expected(decimal price) => FolioMath.Compute(price, 1, 0, 0, 8, 5, false).Total;

    [Fact]
    public async Task BillTrongHoaDon_DongLoi_CauBaoCuaHoaDon_KhongGhi()
    {
        var gate = new FakeFolioInvoiceLockGate { PostIssue = new FolioInvoiceLockIssue("BILL_TRONG_HOA_DON", "Bill đã nằm trong hoá đơn HD-01") };
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-1", (_rig.Room, Expected(1_000_000m)));
        command.Page = 2;

        var r = await _rig.Request(invoiceGate: gate).Service.PostRoomCharge(command);

        var row = r.Data.Rows.Single();
        (row.Result, row.ResultCode, row.Message).Should().Be(((byte)EBatchItemResult.Error, "BILL_TRONG_HOA_DON", "Bill đã nằm trong hoá đơn HD-01"));
        gate.Asked.Should().Equal([new FolioInvoiceBill(_rig.Reservation, _rig.Room, 2)], "hỏi đúng bill sẽ nhận tiền");
        _rig.Transactions().Should().Be(0);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public async Task GioRa_TruocGioVao_TuChoiCaLenh_DungGioVaoThiNhan(int minutesFromCheckIn, bool accepted)
    {
        _rig.SeedBound(FolioRules.BindingRoomHour, tax: 8, charge: 5);
        var actualIn = FolioRig.Today.AddHours(8);
        // Giờ vào DỰ KIẾN sớm hơn giờ vào thực: phải so với giờ vào THỰC.
        var stay = _rig.SeedStay(_rig.Reservation, rental: 1, checkIn: FolioRig.Today.AddHours(6), checkOut: FolioRig.Today.AddHours(12), actualIn: actualIn);
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "rj-2", (stay, Expected(150_000m)));
        command.CheckoutTime = actualIn.AddMinutes(minutesFromCheckIn);

        var r = await _rig.Request(hourPrices: new FakeHourPriceLookup()).Service.PostRoomCharge(command);

        AssertCheckoutTime(r.Data.ResultCode, accepted, r.Message);
    }

    [Theory]
    [InlineData(6, false)]
    [InlineData(4, true)]
    public async Task GioRa_SauGioHienTai_ChiNhanLechNamPhut(int minutesFromNow, bool accepted)
    {
        _rig.SeedBound(FolioRules.BindingRoomHour, tax: 8, charge: 5);
        var now = AppClock.Now;
        var stay = _rig.SeedStay(_rig.Reservation, rental: 1, checkIn: now.AddHours(-3), checkOut: now, actualIn: now.AddHours(-3));
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "rj-3", (stay, Expected(150_000m)));
        command.CheckoutTime = now.AddMinutes(minutesFromNow);

        var r = await _rig.Request(hourPrices: new FakeHourPriceLookup()).Service.PostRoomCharge(command);

        AssertCheckoutTime(r.Data.ResultCode, accepted, r.Message);
    }

    private void AssertCheckoutTime(string? code, bool accepted, string? message)
    {
        if (accepted)
            code.Should().Be(CommandRequestGuard.CodeOk, message);
        else
            code.Should().Be(FolioRules.CodeCheckoutTimeInvalid, message);
        _rig.Transactions().Should().Be(accepted ? 1 : 0);
        _rig.Batches().Should().Be(accepted ? 1 : 0, "từ chối cả lệnh thì không để lại lô");
    }

    [Fact]
    public async Task GioRa_GuiKemHaiPhong_TuChoi_KhongTaoLo()
    {
        var second = _rig.SeedStay(_rig.Reservation);
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-4", (_rig.Room, Expected(1_000_000m)), (second, 1m));
        command.CheckoutTime = FolioRig.Today.AddHours(15);

        (await _rig.Request().Service.PostRoomCharge(command)).Data.ResultCode.Should().Be(FolioRules.CodeCheckoutTimeInvalid);
        _rig.Batches().Should().Be(0);
    }

    [Theory]
    [InlineData("RentalType = 1")]
    [InlineData("CheckOutTime = '2026-11-21 12:00:00'")]
    public async Task PhongHetPhuHop_SauKhiMoHop_DongLoi_PhongKiaVanGhi(string change)
    {
        var second = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(second, 800_000m);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET {change} WHERE Id = {_rig.Room}");   // quầy khác đổi sang thuê giờ / dời ngày trả về hôm nay

        var r = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-5", (_rig.Room, Expected(1_000_000m)), (second, Expected(800_000m))));

        r.Data.Rows.Select(x => (x.ReservationRoomId, x.Result, x.ResultCode)).Should().Equal([(_rig.Room, (byte)EBatchItemResult.Error, "NOT_CANDIDATE"), (second, (byte)EBatchItemResult.Processed, "OK")], r.Message);
        (await _rig.Request().RowsAsync()).Single().UseReservationRoomId.Should().Be(second);
    }

    [Fact]
    public async Task PhuPhi_KhongConVuotSoPhutToiThieu_DongLoi_KhongTraGia()
    {
        _rig.SeedBound(FolioRules.BindingEarlyIn);
        var prices = new FakeEarlyLatePriceLookup();
        var onTime = _rig.SeedStay(_rig.Reservation, actualIn: FolioRig.Today.AddHours(13).AddMinutes(50));   // sớm đúng 10 phút = mức tối thiểu ⇒ không tính

        var r = await _rig.Request(earlyLatePrices: prices).Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingEarlyIn, "rj-6", (onTime, 50_000m)));

        r.Data.Rows.Single().ResultCode.Should().Be("NOT_CANDIDATE", r.Message);
        prices.Calls.Should().BeEmpty();
        _rig.Transactions().Should().Be(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100)]
    [InlineData(4)]
    public async Task TrangSai_TuChoi_KhongTaoLo(int? page)
    {
        SetMaxPage(page == 100 ? 200 : 3);   // trần 200 để trang 100 bị chặn vì là trang huỷ, không phải vì quá trần
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-7", (_rig.Room, Expected(1_000_000m)));
        command.Page = page;

        (await _rig.Request().Service.PostRoomCharge(command)).Data.ResultCode.Should().Be(FolioRules.CodePageInvalid);
        (_rig.Batches(), _rig.Transactions()).Should().Be((0L, 0L));
    }

    [Fact]
    public async Task TrangCuoiCung_VanGhiDuoc()
    {
        SetMaxPage(3);
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-8", (_rig.Room, Expected(1_000_000m)));
        command.Page = 3;

        var r = await _rig.Request().Service.PostRoomCharge(command);

        r.Data.CountProcessed.Should().Be(1, r.Message);
        (await _rig.Request().RowsAsync()).Single().Page.Should().Be(3);
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public async Task GhiChu_QuaNamTramKyTu_TuChoi_KhongTaoLo(int length, bool accepted)
    {
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-9", (_rig.Room, Expected(1_000_000m)));
        command.Note = "  " + new string('g', length) + "  ";

        var r = await _rig.Request().Service.PostRoomCharge(command);

        r.Data.ResultCode.Should().Be(accepted ? CommandRequestGuard.CodeOk : FolioRules.CodeErrInput, r.Message);
        _rig.Batches().Should().Be(accepted ? 1 : 0);
        if (accepted)
            (await _rig.Request().RowsAsync()).Single().Note.Should().Be(new string('g', length));
        else
            r.Message.Should().Be(FolioRules.MsgNoteTooLong);
    }

    [Fact]
    public async Task DonTuChuyenVeSoQuyChung_GhiVaoSoQuyChung_VanNhoPhongSuDung()
    {
        _rig.Base.Execute($"UPDATE \"Reservation\" SET AutoMoveToMain = 1 WHERE Id = {_rig.Reservation}");
        var gate = new FakeFolioInvoiceLockGate();

        var r = await _rig.Request(invoiceGate: gate).Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-10", (_rig.Room, Expected(1_000_000m))));

        r.Data.CountProcessed.Should().Be(1, r.Message);
        r.Data.Rows.Single().FolioReservationRoomId.Should().BeNull();
        var row = (await _rig.Request().RowsAsync()).Single();
        (row.FolioReservationRoomId, row.UseReservationRoomId).Should().Be(((int?)null, (int?)_rig.Room), "tiền vào sổ quỹ chung nhưng vẫn là tiền của phòng này");
        gate.Asked.Should().Equal([new FolioInvoiceBill(_rig.Reservation, null, 1)], "kiểm hoá đơn của sổ quỹ chung, không phải của phòng");

        // Gửi lại: bảng phát lại cũng phải nói sổ quỹ chung, kể cả khi đơn vừa tắt «tự chuyển».
        _rig.Base.Execute($"UPDATE \"Reservation\" SET AutoMoveToMain = 0 WHERE Id = {_rig.Reservation}");
        var again = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rj-10", (_rig.Room, Expected(1_000_000m))));
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.Rows.Single().FolioReservationRoomId.Should().BeNull("khoản đã ghi nằm ở sổ quỹ chung");
    }

    /// <summary>Đặt số trang tối đa của khách sạn 1.</summary>
    private void SetMaxPage(int pages)
    {
        _rig.Base.Execute("DELETE FROM \"FolioSetting\" WHERE HotelId = 1");
        _rig.Base.SeedRaw("FolioSetting", ("HotelId", 1), ("MaxPage", pages), ("MaxQuantity", "9999.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
    }
}
