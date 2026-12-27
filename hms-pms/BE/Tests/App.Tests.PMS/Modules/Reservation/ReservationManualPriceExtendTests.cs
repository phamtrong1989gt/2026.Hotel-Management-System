using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Lỗi có sẵn (backlog Reservation, phát hiện 2026-12-03): đơn tạo với giá tay THEO ĐÊM (<c>ManualPrices</c>) lưu <c>ReservationRoom.Price</c> = 0 (đúng R-06-02-12), nhưng đêm MỚI —
/// kéo dài / đổi ngày (R-06-04-13) và đêm bù lúc Check-in (R-06-05-16) — đọc <c>room.Price</c> ⇒ ghi giá 0 ngầm.
/// DEV CHỐT 2026-12-04 (decisions #97): «Giá LUÔN theo giá trong cấu hình biểu đồ giá, sửa tay thì tự đi mà sửa bằng tay» ⇒ đêm mới của MỌI phòng-đơn (kể cả phòng-đơn giá tay)
/// LUÔN tra VW-08 theo nhóm đối tác của đơn, ghi <c>IsManual</c> 0, <c>IsNET</c> theo dòng giá; thiếu bảng giá ⇒ <c>THIEU_GIA</c>, không ghi gì; KHÔNG chép giá tay, KHÔNG đọc <c>room.Price</c>.
/// Đêm cũ (giá tay) giữ nguyên. Muốn giá khác ⇒ sửa tay ở lưới «Sửa giá» (EditRoomPrices — ReservationDetailRedesignTests).
/// Đột biến đã chạy 2026-12-04 (bản sao ngoài git — lessons #3), mỗi đột biến làm đỏ ít nhất một ca: xem «fix#97b-mut» ở logs/gen-module.state.md của module.
/// </summary>
public sealed class ReservationManualPriceExtendTests : IDisposable
{
    private const string Today = "2026-11-21";
    private const int Customer = 500;
    private const decimal Table = 480_000;   // giá VW-08 giả — khác mọi giá tay của các ca để phân biệt nguồn
    private readonly ReservationRig _rig = new();

    private static DateTime D(int day) => ReservationRig.Today.AddDays(day);

    private EditReservationRoomCommand EditRoom(int room, DateTime checkIn, DateTime checkOut, string requestId = "er-1") => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = checkIn, CheckOutTime = checkOut, Adults = 1, Childrens = 0, Babies = 0,
        IsBreakfast = false, RequestId = requestId,
    };

    /// <summary>Tạo đơn MỘT phòng-đơn qua lệnh thật: <paramref name="nightly"/> ⇒ lưới giá theo đêm; <paramref name="single"/> ⇒ một giá; cả hai trống ⇒ theo bảng giá. Trả Id phòng-đơn.</summary>
    private async Task<int> CreateAsync(int startDay, decimal[]? nightly = null, decimal? single = null)
    {
        var nights = nightly?.Length ?? 2;
        var command = _rig.Create(nights: nights);
        command.CheckInTime = D(startDay).AddHours(14);
        command.CheckOutTime = D(startDay + nights).AddHours(12);
        var line = command.Lines![0];
        if (nightly is not null || single is not null)
        {
            line.UseManualPrice = true;
            line.ManualPriceReason = "Khách quen";
            line.ManualPrice = single;
            line.ManualPrices = nightly?.Select((price, i) => new ReservationManualPriceItem { Date = D(startDay + i), Price = price }).ToList();
        }

        var r = _rig.Request();
        var created = await r.Service.CreateReservation(command, true);
        created.Status.Should().BeTrue(r.Errors + created.Message);
        return created.Data.ReservationRoomIds.Single();
    }

    /// <summary>Request mới với VW-08 giả trả <see cref="Table"/>; <paramref name="missing"/> = các đêm THIEU_GIA.</summary>
    private ReservationRequest Request(params int[] missing)
    {
        var r = _rig.Request();
        r.DayPrices.Price = Table;
        foreach (var day in missing)
            r.DayPrices.Missing.Add(D(day));
        return r;
    }

    /// <summary>Dòng giá HIỆU LỰC của phòng-đơn theo ngày: «yyyy-MM-dd|giá|IsManual|IsNET».</summary>
    private List<string> Nights(int room)
        => _rig.Base.Rows($"SELECT substr(Date, 1, 10), CAST(Price AS INTEGER), IsManual, IFNULL(IsNET, '-') FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 ORDER BY Date");

    private static string Manual(int day, long price) => $"{D(day):yyyy-MM-dd}|{price}|1|1";

    private static string ByTable(int day) => $"{D(day):yyyy-MM-dd}|{(long)Table}|0|0";

    /// <summary>Gieo phòng-đơn GIÁ TAY (Booked, phòng 101; IsDefaultPrice 0, Price = <paramref name="roomPrice"/>) với dòng giá tay theo <paramref name="prices"/> (null = KHÔNG có dòng — đêm thiếu, cần bù lúc Check-in).</summary>
    private int SeedManualRoom(decimal?[] prices, decimal roomPrice = 0)
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101, days: prices.Length);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET IsDefaultPrice = 0, Price = {ReservationRig.Dec(roomPrice)} WHERE Id = {room}");
        for (var i = 0; i < prices.Length; i++)
        {
            if (prices[i] is not { } price)
                continue;
            var id = _rig.SeedPrice(room, D(i), price);
            _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsManual = 1 WHERE Id = {id}");
        }

        return room;
    }

    private CheckInCommand CheckIn(int room) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = _rig.Room101, ExpectedDate = Today, AcknowledgedWarnings = true, RequestId = "ci-1",
    };

    private ReservationRequest ReadyForCheckIn(int room, params int[] missing)
    {
        var r = Request(missing);
        r.Customers.Add(1, Customer, "Trần Thị B");
        if (_rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room}") == 0)
            _rig.SeedGuest(room, Customer);
        return r;
    }

    // ═════════════ Đổi ngày / gia hạn (R-06-04-13) ═════════════

    [Fact]
    public async Task GiaTayTheoDem_GiaHan_DemMoiTheoBangGia_IsManual0_DemCuGiuNguyen()
    {
        var room = await CreateAsync(0, nightly: [500_000, 600_000]);
        _rig.Base.Count($"SELECT CAST(Price AS INTEGER) FROM \"ReservationRoom\" WHERE Id = {room} AND IsDefaultPrice = 0").Should().Be(0, "nhập theo đêm ⇒ ReservationRoom.Price = 0 (R-06-02-12) — nguồn của lỗi cũ");

        var r = Request();
        var result = await r.Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(4).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([Manual(0, 500_000), Manual(1, 600_000), ByTable(2), ByTable(3)],
            "đêm mới LUÔN theo bảng giá (VW-08), IsManual 0, IsNET theo dòng giá — KHÔNG chép giá tay, KHÔNG bao giờ 0 ngầm; đêm cũ giữ giá tay (decisions #97)");
        r.DayPrices.RangeCalls.Should().Be(1, "VW-08 theo KHOẢNG một lần");
    }

    [Fact]
    public async Task GiaTayMotGia_GiaHan_DemMoiTheoBangGia_KhongChepGiaTay()
    {
        var room = await CreateAsync(0, single: 700_000);
        var r = Request();
        var result = await r.Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(3).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([Manual(0, 700_000), Manual(1, 700_000), ByTable(2)], "một giá ⇒ đêm mới vẫn theo bảng giá (không đọc ReservationRoom.Price = 700.000)");
    }

    [Fact]
    public async Task GiaTayTheoDem_KeoNgayNhanSom_DemMoiTheoBangGia()
    {
        var room = await CreateAsync(1, nightly: [450_000, 650_000]);
        var r = Request();
        var result = await r.Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(3).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([ByTable(0), Manual(1, 450_000), Manual(2, 650_000)]);
    }

    [Fact]
    public async Task GiaTayTheoDem_DichCaKhoang_DemCuCat_DemMoiTheoBangGia()
    {
        var room = await CreateAsync(0, nightly: [500_000, 600_000]);
        var r = Request();
        var result = await r.Service.EditRoom(EditRoom(room, D(3).AddHours(14), D(5).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([ByTable(3), ByTable(4)]);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 0").Should().Be(2, "đêm cũ bị cắt giữ dòng, IsEffective 0 (R-06-04-13)");
    }

    [Fact]
    public async Task GiaTayTheoDem_GiaHan_ThieuBangGia_ThieuGia_KhongGhiGiaTayHayGia0()
    {
        var room = await CreateAsync(0, nightly: [500_000, 600_000]);
        var r = Request(3);
        var missing = await r.Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(4).AddHours(12)), false);

        (missing.Status, missing.Data.ResultCode).Should().Be((false, ReservationRules.CodeMissingPrice), "phòng của đơn giá tay KHÔNG được miễn THIEU_GIA ở đêm mới");
        missing.Message.Should().Be("Chưa có giá trong bảng giá cho loại Loai 1 đêm 24/11 — cập nhật bảng giá rồi thử lại",
            "EditRoom không có ô giá tay ⇒ KHÔNG gợi ý «nhập giá thủ công»; chỉ liệt kê đêm thiếu (đêm 23/11 có giá) — điều phối chốt 2026-12-04");
        missing.Field.Should().Be(nameof(EditReservationRoomCommand.CheckOutTime), "đêm thiếu sau mọi đêm cũ ⇒ lỗi trên ô Ngày trả");
        _rig.Prices().Should().Be(2, "thiếu giá ⇒ KHÔNG ghi dòng giá nào (không chép giá tay, không ghi 0 ngầm)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{ReservationRig.Text(D(2).AddHours(12))}'").Should().Be(1, "ngày trả không đổi");
    }

    [Fact]
    public async Task KeoNgayNhanSom_ThieuBangGia_LoiTrenONgayNhan_CauBangGia()
    {
        var room = await CreateAsync(1, nightly: [450_000, 650_000]);
        var missing = await Request(0).Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(3).AddHours(12)), false);

        (missing.Status, missing.Data.ResultCode).Should().Be((false, ReservationRules.CodeMissingPrice));
        missing.Message.Should().Be("Chưa có giá trong bảng giá cho loại Loai 1 đêm 21/11 — cập nhật bảng giá rồi thử lại");
        missing.Field.Should().Be(nameof(EditReservationRoomCommand.CheckInTime), "đêm thiếu TRƯỚC mọi đêm cũ ⇒ lỗi trên ô Ngày nhận");
        _rig.Prices().Should().Be(2);
    }

    [Fact]
    public async Task GiaBang_GiaHan_TraVW08_ThieuThiThieuGia()
    {
        var room = await CreateAsync(0);
        var blocked = await Request(2).Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(3).AddHours(12), "er-1"), false);
        blocked.Data.ResultCode.Should().Be(ReservationRules.CodeMissingPrice);
        _rig.Prices().Should().Be(2);

        var r = Request();
        var ok = await r.Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(3).AddHours(12), "er-2"), false);
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        Nights(room).Last().Should().Be(ByTable(2), "phòng của đơn theo bảng giá ⇒ VW-08 như cũ");
    }

    // ═════════════ Đêm bù lúc Check-in (R-06-05-16) ═════════════

    [Fact]
    public async Task GiaTayTheoDem_CheckIn_DemBu_TheoBangGia_KhongChepGiaTay_KhongGhi0()
    {
        // Đêm 0 và đêm 2 thiếu dòng giá; đêm 1 giá tay 600.000; ReservationRoom.Price = 0 (nhập theo đêm).
        var room = SeedManualRoom([null, 600_000, null]);
        var r = ReadyForCheckIn(room);
        var result = await r.Service.CheckIn(CheckIn(room));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([ByTable(0), Manual(1, 600_000), ByTable(2)], "đêm bù LUÔN theo bảng giá, IsManual 0; đêm giá tay đã có giữ nguyên");
    }

    [Fact]
    public async Task GiaTayMotGia_CheckIn_DemBu_TheoBangGia()
    {
        var room = SeedManualRoom([700_000, null], roomPrice: 700_000);
        var r = ReadyForCheckIn(room);
        var result = await r.Service.CheckIn(CheckIn(room));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Nights(room).Should().Equal([Manual(0, 700_000), ByTable(1)], "không đọc ReservationRoom.Price = 700.000");
    }

    [Fact]
    public async Task GiaTay_CheckIn_ThieuBangGia_Chan_KhongGhiGi()
    {
        var room = SeedManualRoom([500_000, null]);
        var blocked = ReadyForCheckIn(room, 1);
        var missing = await blocked.Service.CheckIn(CheckIn(room));

        (missing.Status, missing.Data.ResultCode).Should().Be((false, ReservationRules.CodeMissingPrice));
        missing.Message.Should().Be("Chưa có giá trong bảng giá cho loại Loai 1 đêm 22/11 — cập nhật bảng giá rồi thử lại", "Check-in không có ô giá tay ⇒ không gợi ý «nhập giá thủ công»");
        _rig.Prices().Should().Be(1, "thiếu giá ⇒ chặn, không ghi dòng nào (không chép giá tay, không ghi 0 ngầm)");
        _rig.Base.Count($"SELECT Status FROM \"ReservationRoom\" WHERE Id = {room}").Should().Be(1, "chưa Check-in");

        var r = ReadyForCheckIn(room);
        var ok = await r.Service.CheckIn(CheckIn(room));
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        Nights(room).Should().Equal([Manual(0, 500_000), ByTable(1)]);
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GiaHan_DemMoi_ChepCotGoiGiaCuaPhongDon()
    {
        var room = await CreateAsync(0, nightly: [500_000, 600_000]);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RatePlanId = 5 WHERE Id = {room}");

        var result = await Request().Service.EditRoom(EditRoom(room, D(0).AddHours(14), D(4).AddHours(12)), false);

        result.Status.Should().BeTrue(result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND RatePlanId = 5").Should().Be(2, "hai đêm gia hạn; đêm cũ không bị ghi lại");
    }
}
