using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Review độc lập hộp «Tạo đơn» 2026-12-04 (review-tao-don-2026-12-04.md) — phần máy chủ:
/// #1 giá nhập tay cần quyền RIÊNG <c>Reservation/SetManualPrice</c> (dev chốt 2026-12-04, sso-122): thiếu quyền ⇒ <c>MANUAL_PRICE_FORBIDDEN</c> và KHÔNG ghi dòng nào (đơn, phòng-đơn, giá,
/// nhật ký, CommandRequest — đếm từng bảng); Tạo đơn (một giá và lưới giá theo đêm) + Thêm phòng; có quyền ⇒ ghi như cũ.
/// #5 / #6 lỗi theo DÒNG mang trường «Lines[i].*» đúng chỉ số (Người, lý do giá tay, thiếu giá ⇒ Lines[i].Count); đường theo phòng của Sơ đồ phòng đổi về tên phẳng.
/// #27 nhật ký đặt cọc dạng vi «500.000» (ReservationDepositTests).
/// Đột biến đã chạy (bản sao ngoài git): bỏ dòng chặn quyền ở RunCreateAsync ⇒ 2 ca Tạo đơn đỏ; ở RunAddRoomAsync ⇒ 1 ca đỏ; missingLine luôn 0 ⇒ ca thiếu giá dòng 1 đỏ.
/// </summary>
public sealed class ReservationCreateReviewTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private static CreateReservationRoomLine Manual(int type, decimal price = 700_000, string? reason = "Khách quen") => new()
    {
        RoomTypeId = type, Count = 1, UseManualPrice = true, ManualPrice = price, ManualPriceReason = reason,
    };

    private void NothingWritten()
    {
        _rig.Reservations().Should().Be(0, "không ghi đơn");
        _rig.ReservationRooms().Should().Be(0, "không ghi phòng của đơn");
        _rig.Prices().Should().Be(0, "không ghi giá");
        _rig.Logs().Should().Be(0, "không ghi nhật ký");
        _rig.Requests().Should().Be(0, "lỗi quyền không lưu theo RequestId");
    }

    [Fact]
    public async Task TaoDon_GiaTay_ThieuQuyenSetManualPrice_TuChoi_KhongGhiDongNao()
    {
        var command = _rig.Create();
        command.Lines = [Manual(_rig.Type)];
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(command, false);

        (result.Status, result.Data.ResultCode, result.Message).Should().Be((false, ReservationRules.CodeManualPriceForbidden, ReservationRules.MsgManualPriceForbidden));
        NothingWritten();
        r.Sequence.Calls.Should().Be(0, "chặn TRƯỚC khi cấp số đơn");
        r.Journal.Should().BeEmpty("chặn TRƯỚC mọi khoá");
    }

    [Fact]
    public async Task TaoDon_GiaTayTheoDem_ThieuQuyen_TuChoi_KhongGhiDongNao()
    {
        var command = _rig.Create(nights: 2);
        var line = Manual(_rig.Type);
        line.ManualPrice = null;
        line.ManualPrices = [new() { Date = ReservationRig.Today, Price = 500_000 }, new() { Date = ReservationRig.Today.AddDays(1), Price = 600_000 }];
        command.Lines = [line];
        var result = await _rig.Request().Service.CreateReservation(command, false);

        (result.Status, result.Data.ResultCode).Should().Be((false, ReservationRules.CodeManualPriceForbidden));
        NothingWritten();
    }

    [Fact]
    public async Task TaoDon_GiaTay_CoQuyen_GhiNhuCu_KhongGiaTay_KhongCanQuyen()
    {
        var command = _rig.Create();
        command.Lines = [Manual(_rig.Type)];
        var r = _rig.Request();
        var allowed = await r.Service.CreateReservation(command, true);
        allowed.Status.Should().BeTrue(r.Errors + allowed.Message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE IsDefaultPrice = 0").Should().Be(1);

        var plain = await _rig.Request().Service.CreateReservation(_rig.Create(requestId: "req-2"), false);
        plain.Status.Should().BeTrue("đơn theo bảng giá KHÔNG cần quyền giá tay");
        _rig.Reservations().Should().Be(2);
    }

    [Fact]
    public async Task ThemPhong_GiaTay_ThieuQuyen_TuChoi_KhongThemPhongDon()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var before = (_rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests());
        var r = _rig.Request();
        var result = await r.Service.AddRoom(new AddReservationRoomCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = "2026-11-21", RoomTypeId = _rig.Type,
            CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12), RequestId = "ar-1",
            UseManualPrice = true, ManualPrice = 700_000, ManualPriceReason = "Khách quen",
        }, false);

        (result.Status, result.Data.ResultCode).Should().Be((false, ReservationRules.CodeManualPriceForbidden));
        (_rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests()).Should().Be(before, "không thêm phòng của đơn / giá / nhật ký / RequestId");
        r.Journal.Should().BeEmpty("chặn TRƯỚC mọi khoá");
    }

    [Fact]
    public async Task ThieuGia_TraTruongCuaDungDong_LinesI_Count()
    {
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(1));
        var command = _rig.Create(nights: 2);
        command.Lines = [Manual(_rig.Type), new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 1 }];   // dòng 0 giá tay (đủ giá) · dòng 1 thiếu đêm 22/11
        var result = await r.Service.CreateReservation(command, true);

        (result.Status, result.Data.ResultCode, result.Field).Should().Be((false, ReservationRules.CodeMissingPrice, "Lines[1].Count"), "lỗi về ĐÚNG dòng thiếu giá (review #6)");
        result.Message.Should().Contain("22/11/2026");
        NothingWritten();
    }

    [Fact]
    public async Task LoiTheoDong_Nguoi_LyDoGiaTay_MangTruongLinesI()
    {
        var adults = _rig.Create();
        adults.Lines = [new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 1, Adults = 2 }, new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 1, Adults = 101 }];
        var a = await _rig.Request().Service.CreateReservation(adults, true);
        (a.Status, a.Field, a.Message).Should().Be((false, "Lines[1].Adults", ReservationRules.MsgAdults));

        var reason = _rig.Create(requestId: "req-2");
        reason.Lines = [Manual(_rig.Type, reason: "  ")];
        var b = await _rig.Request().Service.CreateReservation(reason, true);
        (b.Status, b.Field, b.Message).Should().Be((false, "Lines[0].ManualPriceReason", ReservationRules.MsgManualReason));

        var price = _rig.Create(requestId: "req-3");
        price.Lines = [Manual(_rig.Type, price: -1)];
        var c = await _rig.Request().Service.CreateReservation(price, true);
        (c.Status, c.Field).Should().Be((false, "Lines[0].ManualPrice"));
        NothingWritten();
    }

    [Theory]
    [InlineData("Lines[3].ManualPriceReason", "ManualPriceReason")]
    [InlineData("Lines[0].Adults", "Adults")]
    [InlineData("Lines[12].Count", "Count")]
    [InlineData("PartnerId", null)]
    [InlineData("Lines", null)]
    [InlineData(null, null)]
    public void LineProperty_TachTenThuocTinh(string? field, string? expected)
        => ReservationRules.LineProperty(field).Should().Be(expected);

    [Fact]
    public void MoneyVi_DauChamNganNghin_KhongTheoVanHoaMay()
    {
        ReservationEditRules.Money(500_000).Should().Be("500.000");
        ReservationEditRules.Money(1_234_567_890).Should().Be("1.234.567.890");
        ReservationEditRules.Money(0).Should().Be("0");
    }

    [Fact]
    public void SuaGiaTay_KhoaDem_NgayDaQua_VaDemHomNayDaGhiTien_CauHuongDan()
    {
        // Dev chốt 2026-12-04: ngày cũ không sửa được; ngày hệ thống hiện tại đã ghi tiền phòng ⇒ không sửa được tới khi HUỶ giao dịch.
        var today = new DateTime(2026, 12, 4);
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkin, ERentalType.Day, today, today, posted: false).Should().Be(ReservationPriceGridRules.LockNone, "đêm hôm nay chưa ghi ⇒ sửa được");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkin, ERentalType.Day, today, today, posted: true).Should().Be(ReservationPriceGridRules.LockPosted);
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkin, ERentalType.Day, today.AddDays(-1), today, posted: false).Should().Be(ReservationPriceGridRules.LockPast);
        ReservationPriceGridRules.LockMessage(ReservationPriceGridRules.LockPosted, today, today).Should().Contain("huỷ giao dịch tiền phòng ở Folio trước khi sửa giá");
        ReservationPriceGridRules.LockMessage(ReservationPriceGridRules.LockPast, today.AddDays(-1), today).Should().Contain("ngày đã qua").And.Contain("không sửa được");
    }

    public void Dispose() => _rig.Dispose();
}
