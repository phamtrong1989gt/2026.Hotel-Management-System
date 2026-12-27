using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Moq;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Sửa theo review độc lập #28 (A-109): Tồn CỘNG DỒN theo (loại phòng, đêm), khoá trước đọc tồn, trần 366 đêm, sửa giờ khách đã rời, SearchCustomers rút gọn, nhật ký đổi nhóm giá, người đặt ẩn danh, đếm tràn số,
/// Tồn theo đêm (đêm cuối, thuê giờ), xuất. Đột biến đã chạy: so từng dòng riêng ⇒ <c>HaiDongCungLoai</c> đỏ; đọc tồn trước khoá ⇒ <c>KhoaTruocKhiDocTon</c> đỏ; bỏ trần ⇒ <c>TranBaTramSauMuoiSauDem</c> đỏ.
/// </summary>
public sealed class ReservationReviewFixTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    /// <summary>Lấp kín hai phòng của loại phòng (hai phòng-đơn đã gán 101, 102) trong hai đêm 21–23: Tồn = 0.</summary>
    private void FillHotel()
    {
        _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room102);
    }

    [Fact]
    public async Task HaiDongCungLoai_CongDonTon_VuotTon_HetPhong()
    {
        // ĐỔI 2026-12-04 theo dev (decisions #95): so với Tồn THẬT, không còn CF-16. Từng dòng riêng lẻ ≤ Tồn 2 nhưng CỘNG DỒN 2 + 1 = 3 > 2 ⇒ chặn (A-109).
        var command = _rig.Create(rooms: 2);
        command.Lines!.Add(new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 1 });
        var result = await _rig.Request().Service.CreateReservation(command, true);

        result.Status.Should().BeFalse("2 + 1 = 3 phòng với Tồn 2 (không qua riêng lẻ từng dòng)");
        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Data.StockShortages!.Single().Requested.Should().Be(3);
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task MotDong_VuotTon_CF16KhongConNoi_HetPhong()
    {
        FillHotel();
        _rig.Base.Execute("UPDATE \"Hotel\" SET OverbookingLimit = 2 WHERE Id = 1");
        var result = await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 2), true);

        result.Status.Should().BeFalse("CF-16 = 2 không còn cho vượt (dev 2026-12-04, decisions #95)");
        result.Data.ResultCode.Should().Be("HET_PHONG");
        result.Message.Should().Be("Loại Loai 1 chỉ còn 0 phòng trống từ 21/11 đến 23/11");
        _rig.Reservations().Should().Be(2, "chỉ hai đơn gieo sẵn");
    }

    [Fact]
    public async Task HaiDongCungLoai_KhacDem_KhongCongDon()
    {
        FillHotel();
        _rig.Base.Execute("UPDATE \"Hotel\" SET OverbookingLimit = 2 WHERE Id = 1");
        var command = _rig.Create(rooms: 2, nights: 1);
        command.Lines![0].CheckInTime = ReservationRig.Today.AddDays(2).AddHours(14);   // sau khi hai đơn gieo sẵn đã trả (đêm 23), không giao nhau
        command.Lines[0].CheckOutTime = ReservationRig.Today.AddDays(3).AddHours(12);
        command.Lines.Add(new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = 2, CheckInTime = ReservationRig.Today.AddDays(3).AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(4).AddHours(12) });
        var result = await _rig.Request().Service.CreateReservation(command, true);

        result.Status.Should().BeTrue("hai dòng ở hai đêm khác nhau (đêm biên) không cộng dồn: mỗi đêm cần 2 phòng, Tồn 2");
        result.Data.Warnings.Should().NotContain(w => w.Contains("Vượt"));
    }

    [Fact]
    public async Task KhoaTruocKhiDocTon_VaGiuTrongGiaoDich()
    {
        var r = _rig.Request();
        (await r.Service.CreateReservation(_rig.Create(), true)).Status.Should().BeTrue(r.Errors);

        var lockAt = r.Journal.FindIndex(x => x.StartsWith("availability:", StringComparison.Ordinal));
        var readAt = r.Journal.FindIndex(x => x == "stock-read");
        lockAt.Should().BeGreaterThan(0, "sau khoá ngày hệ thống");
        lockAt.Should().BeLessThan(readAt, "khoá độc quyền theo khách sạn lấy TRƯỚC khi đọc tồn (A-109)");
        r.Journal[lockAt].Should().EndWith("tx=True");
        r.Journal[0].Should().StartWith("date:");
    }

    [Fact]
    public async Task TranBaTramSauMuoiSauDem_TaoDonVaTraCuu_BiTuChoi()
    {
        var r = _rig.Request();
        var tooLong = _rig.Create(nights: 367);
        var create = await r.Service.CreateReservation(tooLong, true);
        create.Status.Should().BeFalse();
        create.Message.Should().Be("Khoảng ngày tối đa 366 ngày");
        _rig.Reservations().Should().Be(0);

        var from = ReservationRig.Today;
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { From = from, To = from.AddDays(367) })).Status.Should().BeFalse();
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { From = from, To = from.AddDays(366) })).Status.Should().BeTrue();
        (await r.Service.GetPriceQuote(new ReservationPriceQuoteQuery { RoomTypeId = _rig.Type, PartnerId = _rig.Partner, RentalType = ERentalType.Day, From = from, To = from.AddDays(367) })).Status.Should().BeFalse();
    }

    [Fact]
    public async Task SuaGioKhachDaRoi_BiChan_KhongMoLaiKhach_KhongPhatSuKien()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var line = _rig.SeedGuest(room, 500, left: ReservationRig.Today.AddHours(15));
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Trần Thị B");
        var result = await r.Service.UpdateGuestTime(new UpdateGuestTimeCommand
        {
            ReservationRoomCustomerId = line, CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = null, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "u-1",
        });

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ALREADY_REMOVED");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE Id = {line} AND CheckOutTime IS NOT NULL").Should().Be(1, "khách đã rời KHÔNG bị mở lại");
        r.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task SuaGioKhachDangO_DoiGioVao_PhatDungMotSuKienVao()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var line = _rig.SeedGuest(room, 500);
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Trần Thị B");
        var result = await r.Service.UpdateGuestTime(new UpdateGuestTimeCommand
        {
            ReservationRoomCustomerId = line, CheckInTime = ReservationRig.Today.AddHours(15), CheckOutTime = null, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "u-2",
        });

        result.Status.Should().BeTrue(r.Errors + result.Message);
        r.Events.Published.Select(x => x.Event).OfType<App.Modules.PMS.Application.Events.ReservationGuestChangedEvent>().Should().ContainSingle(x => x.Kind == "VAO");
    }

    [Fact]
    public async Task SearchCustomers_KhoaDuoiHaiKyTuTraRong_VaKhongTraGiayToNgaySinh()
    {
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Trần Thị B");
        (await r.Service.SearchCustomers(new ReservationLookupCommand { Key = "T" })).Data.Should().BeEmpty("khoá dưới 2 ký tự không liệt kê khách");
        var found = await r.Service.SearchCustomers(new ReservationLookupCommand { Key = "Tr" });
        found.Status.Should().BeTrue();
        found.Data.Should().ContainSingle().Which.FullName.Should().Be("Trần Thị B");
        typeof(ReservationCustomerOptionDTO).GetProperties().Select(p => p.Name).Should().BeEquivalentTo(["Id", "FullName", "Phone", "Email"], "quyền Index không thấy giấy tờ / ngày sinh");
    }

    [Fact]
    public async Task NhomNguonKhachKhacNhomDoiTac_TuChoi_KhongConNhatKyLechNhom()
    {
        // Dev chốt 2026-12-03 (thay R-06-02-5): nhóm chọn trước, đối tác phải thuộc nhóm ⇒ lệch nhóm bị từ chối (trước đây: ghi nhật ký «áp giá khác nhóm»).
        var other = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "OTA"), ("Name", "OTA"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var same = await _rig.Request().Service.CreateReservation(_rig.Create(), true);
        same.Status.Should().BeTrue();

        var command = _rig.Create(requestId: "req-2");
        command.PartnerGroupId = other;
        var rejected = await _rig.Request().Service.CreateReservation(command, true);
        rejected.Status.Should().BeFalse();
        rejected.Data!.ResultCode.Should().Be(ReservationRules.CodePartnerNotInGroup);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%nhóm đối tác áp giá khác%'").Should().Be(0);
    }

    [Fact]
    public async Task NguoiDatDaAnDanh_BiTuChoi_VaCountTranSo_ErrLimit()
    {
        var r = _rig.Request();
        r.Customers.Add(1, 700, "Đã ẩn", anonymized: true);
        var anonymous = _rig.Create();
        anonymous.OrdererCustomerId = 700;
        (await r.Service.CreateReservation(anonymous, true)).Data.ResultCode.Should().Be("CUSTOMER_ANONYMIZED");

        var overflow = _rig.Create(requestId: "req-2");
        overflow.Lines![0].Count = int.MaxValue;
        overflow.Lines.Add(new CreateReservationRoomLine { RoomTypeId = _rig.Type, Count = int.MaxValue });
        var result = await _rig.Request().Service.CreateReservation(overflow, true);
        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-LIMIT", "tổng dùng số 64-bit, không tràn số thành số âm");
    }

    [Fact]
    public async Task TonTheoDem_DemCuoiKhongTinh_CungNgayTinhNgayNhan_ThueGioKhongChiemTon()
    {
        _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);   // đêm 21 và 22 (trả 23)
        var r = _rig.Request();
        var day = ReservationRig.Today;
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day.AddDays(1), To = day.AddDays(2) })).Data.Single().Available.Should().Be(1, "đêm 22 còn bị giữ");
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day.AddDays(2), To = day.AddDays(3) })).Data.Single().Available.Should().Be(2, "ngày trả 23 KHÔNG phải đêm giữ phòng");
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day, To = day.AddDays(3) })).Data.Single().Available.Should().Be(1, "tồn của khoảng = nhỏ nhất theo đêm");

        var (_, sameDay) = _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room102, checkIn: day.AddDays(4).AddHours(9), days: 0);   // nhận / trả cùng ngày 25
        // ĐỔI 2026-12-04 theo dev (decisions #104 — Tồn theo KHOẢNG THỜI GIAN): phòng-đơn cùng ngày (thuê ngày, 09:00 → 12:00) chiếm [09:00, 12:00 + đệm) — KHÔNG còn giữ cả đêm ngày nhận;
        // đơn nhận 14:00 chuẩn ⇒ đủ 2, đơn nhận sớm 10:00 cùng ngày ⇒ còn 1.
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day.AddDays(4), To = day.AddDays(5) })).Data.Single().Available.Should().Be(2, "nhận 14:00 sau khi phòng của đơn cùng ngày đã trả 12:00");
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day.AddDays(4).AddHours(10), To = day.AddDays(5).AddHours(12) })).Data.Single().Available.Should().Be(1, "nhận sớm 10:00 chồng 09:00–12:00");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1 WHERE Id = {sameDay}");   // ĐỔI 2026-12-04 theo dev (decisions #95.1): THUÊ GIỜ không chiếm Tồn
        (await r.Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = day.AddDays(4).AddHours(10), To = day.AddDays(5).AddHours(12) })).Data.Single().Available.Should().Be(2, "thuê giờ coi như phòng trống (#95.1)");
    }

    [Fact]
    public async Task XuatPhongDon_VuotCF10KhongTaoFile_ThanhCongGhiMotDongNhatKyKhongDuLieuCaNhan()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedBooking("BK-2026-00001-B");   // phòng-đơn thứ hai của đơn khác — không tính
        var r = _rig.Request();
        _rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 0 WHERE Id = 1");
        var refused = await r.Service.ExportRooms(new ReservationRoomExportCommand { ReservationId = reservation });
        refused.Status.Should().BeFalse();
        r.Export.Verify(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<ReservationRoomExportRowDTO>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never, "không tạo file");

        _rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 100 WHERE Id = 1");
        var before = _rig.Logs();
        var ok = await r.Service.ExportRooms(new ReservationRoomExportCommand { ReservationId = reservation, Reason = "kiểm toán" });
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        (_rig.Logs() - before).Should().Be(1);
        typeof(ReservationRoomExportRowDTO).GetProperties().Select(p => p.Name).Should().NotContain(["Phone", "Email", "Address", "IdentificationCard"]);
    }

    public void Dispose() => _rig.Dispose();
}
