using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// HÀNH VI phần đọc của Sơ đồ phòng (F-05-01 / F-05-02; A-119 mục 6): dữ liệu đúng khách sạn (H1 — IDOR), trạng thái phòng / đơn / buồng phòng đúng, nhóm ngoài tập cho thuê, khối Chưa gán phòng, tìm phòng.
/// Khách sạn 1: phòng 101, 102 (khu Hotel); khách sạn 2: phòng 201. Ngày hệ thống <see cref="RoomPlanRig.Today"/>.
/// </summary>
public sealed class RoomPlanReadTests : IDisposable
{
    private readonly RoomPlanRig _rig = new();
    private ReservationRig R => _rig.Booking;
    private static DateTime D => RoomPlanRig.Today;

    [Fact]
    public async Task ODem_ChiTinhKhachSanDangMo_KhongLoPhongKhachSanKhac()
    {
        var stay = R.SeedBooking("BK-A", roomId: R.Room101, checkIn: D.AddDays(-1).AddHours(14), days: 3).Room;
        R.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id = {stay}");                 // Checkin, trả D+2 ⇒ Đang ở
        R.SeedBooking("BK-B", roomId: R.OtherRoom, hotelId: 2, partnerId: R.OtherPartner, typeId: R.Type2);   // đơn của khách sạn 2
        _rig.SetHousekeeping(R.Room102, 0);

        var (service, _, _) = _rig.Request();
        var summary = await service.GetSummary(new RoomPlanFilterQuery());

        summary.Status.Should().BeTrue(summary.Message);
        summary.Data.Counts.Total.Should().Be(2, "chỉ 101, 102 của khách sạn 1 (R-05-01-1, R-05-01-2) — phòng 201 không được đếm");
        summary.Data.Counts.Occupied.Should().Be(1);
        summary.Data.Counts.Reserved.Should().Be(0, "đơn của khách sạn 2 không lọt sang");
        summary.Data.Counts.Vacant.Should().Be(1);
        summary.Data.Counts.Dirty.Should().Be(2, "Bẩn tính chéo (phòng đang ở vẫn Bẩn) — R-05-01-12");
        summary.Data.Groups.Should().ContainSingle().Which.RoomCount.Should().Be(2);
    }

    [Fact]
    public async Task ODem_KhongDoiKhiLocMaDatPhong_HongKhongVaoTongVaBuongPhong_CoDuChinDongTrangThai()
    {
        R.SeedBooking("BK-H", roomId: R.Room101, checkIn: D.AddHours(14), days: 2);   // Booked nhận D ⇒ Đã đặt
        _rig.SetHousekeeping(R.Room101, 2);                                            // Clean
        _rig.SeedBlock(R.Room102);                                                     // Hỏng từ D
        _rig.SetHousekeeping(R.Room102, 0);                                            // Dirty nhưng phòng Hỏng ⇒ không vào ô Bẩn (R-05-02-9, 17)
        var (service, _, _) = _rig.Request();

        var all = await service.GetSummary(new RoomPlanFilterQuery());
        all.Status.Should().BeTrue(all.Message);
        all.Data.Counts.Total.Should().Be(1, "Tổng KHÔNG gồm Hỏng (R-05-02-8)");
        all.Data.Counts.OutOfOrder.Should().Be(1);
        all.Data.Counts.Reserved.Should().Be(1);
        all.Data.Counts.Vacant.Should().Be(0, "Trống = Tổng − Đang ở − Đã đặt − Sắp trả");
        all.Data.Counts.Dirty.Should().Be(0, "Bẩn không đếm phòng Hỏng (R-05-02-17)");
        all.Data.DisplayTotals.Should().HaveCount(9, "R-05-01-45");
        all.Data.DisplayTotals.Single(x => x.DisplayStatus == ERoomPlanDisplayStatus.OutOfOrder).Count.Should().Be(1);
        all.Data.DisplayTotals.Single(x => x.DisplayStatus == ERoomPlanDisplayStatus.Reserved).Count.Should().Be(1);
        all.Data.DisplayTotals.Single(x => x.DisplayStatus == ERoomPlanDisplayStatus.Dirty).Count.Should().Be(0);

        var match = await service.GetSummary(new RoomPlanFilterQuery { BookingReference = "BK-H" });
        var none = await service.GetSummary(new RoomPlanFilterQuery { BookingReference = "ZZ" });
        foreach (var filtered in new[] { match, none })
        {
            filtered.Status.Should().BeTrue(filtered.Message);
            filtered.Data.Counts.Should().BeEquivalentTo(all.Data.Counts, "R-05-02-29: Mã đặt phòng KHÔNG làm đổi ô đếm");
            filtered.Data.DisplayTotals.Should().BeEquivalentTo(all.Data.DisplayTotals, "cửa sổ trạng thái cũng không đổi khi lọc Mã đặt phòng");
            filtered.Data.Groups.Should().ContainSingle().Which.RoomCount.Should().Be(2, "số phòng của nhóm tính trước Mã đặt phòng");
        }
        match.Data.BookingResultCode.Should().BeNull();
        match.Data.Groups[0].BookingMatchCount.Should().Be(1);
        none.Data.BookingResultCode.Should().Be(RoomPlanRules.CodeNoBookingMatch);
        none.Data.Groups[0].BookingMatchCount.Should().BeNull("không đơn khớp ⇒ không có tập khớp (lưới rỗng do GetRooms, không do số đếm)");

        var rooms = await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, BookingReference = "BK-H" });
        rooms.Data.Should().ContainSingle().Which.Id.Should().Be(R.Room101);
        rooms.Total.Should().Be(1);
        (await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, BookingReference = "ZZ" })).Data.Should().BeEmpty("R-05-02-29: không đơn khớp ⇒ lưới không hiện phòng nào");
    }

    [Fact]
    public async Task PhongNgungSuDung_ConDon_VaoNhomNgoaiTap_KhongVaoODem()
    {
        R.SeedBooking("BK-C", roomId: R.Room102, checkIn: D.AddDays(1).AddHours(14));
        R.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {R.Room102}");

        var (service, _, _) = _rig.Request();
        var summary = await service.GetSummary(new RoomPlanFilterQuery());
        summary.Data.Counts.Total.Should().Be(1, "phòng ngừng sử dụng không vào ô đếm (R-05-01-37)");
        summary.Data.OutOfSetCount.Should().Be(1);

        var rooms = await service.GetRooms(new RoomPlanRoomsQuery { OutOfSet = true });
        rooms.Data.Should().ContainSingle().Which.OutOfSetReason.Should().Be(ERoomPlanOutOfSetReason.Inactive);
    }

    [Fact]
    public async Task PhongKhuKhongChoThue_KhongVaoODem_CoDonThiVaoNhomNgoaiTap()
    {
        var kitchen = R.Base.SeedZone(1, "BEP", "Bếp", type: 1);
        var kitchenFloor = R.Base.SeedFloor(1, kitchen, "TB", "Tầng bếp");
        var room = R.Base.SeedRoom(1, kitchen, kitchenFloor, R.Type, "B01");
        var (service, _, _) = _rig.Request();

        var before = await service.GetSummary(new RoomPlanFilterQuery());
        before.Data.Counts.Total.Should().Be(2, "khu Kitchen không thuộc tập hiển thị (R-05-01-2)");
        before.Data.OutOfSetCount.Should().Be(0, "phòng ngoài tập không còn đơn mở vẫn ẩn (R-05-01-37)");

        R.SeedBooking("BK-K", roomId: room, checkIn: D.AddHours(14));
        var (again, _, _) = _rig.Request();
        var after = await again.GetSummary(new RoomPlanFilterQuery());
        after.Data.Counts.Total.Should().Be(2);
        after.Data.OutOfSetCount.Should().Be(1);
        (await again.GetRooms(new RoomPlanRoomsQuery { OutOfSet = true })).Data.Should().ContainSingle().Which.OutOfSetReason.Should().Be(ERoomPlanOutOfSetReason.NonHotelZone);
    }

    [Fact]
    public async Task NhomTang_HopChonNen_VaThanhDonCuaKhoangXem_KemTenDoiTac()
    {
        R.SeedBooking("BK-D", roomId: R.Room101, checkIn: D.AddHours(14), days: 2);   // Booked nhận D ⇒ Đã đặt
        var (service, _, _) = _rig.Request();

        var all = await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, FromDate = D.AddDays(-5), Days = 31 });
        all.Status.Should().BeTrue(all.Message);
        all.Total.Should().Be(2);
        var room101 = all.Data.Single(x => x.Id == R.Room101);
        room101.Status.Should().Be(ERoomPlanStatus.Reserved);
        room101.ArrivalToday.Should().BeTrue();
        room101.Bars.Should().ContainSingle().Which.BookingReference.Should().Be("BK-D");
        room101.Bars[0].PartnerName.Should().Be("Khách lẻ", "tên đối tác qua VW-09 kèm HotelId (R-05-01-42)");
        room101.DecidingPartnerName.Should().Be("Khách lẻ");

        var onlyOccupied = await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, BaseStatuses = [ERoomPlanStatus.Occupied] });
        onlyOccupied.Data.Should().BeEmpty("hộp chọn áp ở máy chủ (R-05-01-26)");
        var reserved = await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, BaseStatuses = [ERoomPlanStatus.Reserved] });
        reserved.Data.Should().ContainSingle().Which.Id.Should().Be(R.Room101);
    }

    [Fact]
    public async Task KhoangXemSai_TuChoi_KhongNap()
    {
        var (service, _, _) = _rig.Request();
        (await service.GetRooms(new RoomPlanRoomsQuery { FloorId = R.Floor, FromDate = D, Days = 10 })).Status.Should().BeFalse("RANGE_INVALID (R-05-01-18)");
        (await service.GetCalendar(new RoomPlanCalendarQuery { FromDate = D.AddDays(400), Days = 7 })).Status.Should().BeFalse("DATE_OUT_OF_RANGE");
    }

    [Fact]
    public async Task KhoiChuaGanPhong_DemNgayVaGioTheoNgayNhan()
    {
        R.SeedBooking("BK-E", roomId: null, checkIn: D.AddHours(14), days: 2);                         // thuê ngày chưa gán, giữ D và D+1
        var hour = R.SeedBooking("BK-F", roomId: null, checkIn: D.AddHours(9), days: 0).Room;            // thuê giờ chưa gán, nhận D
        R.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1, CheckOutTime = '{ReservationRig.Text(D.AddHours(11))}' WHERE Id = {hour}");

        var (service, _, _) = _rig.Request();
        var calendar = await service.GetCalendar(new RoomPlanCalendarQuery { FromDate = D, Days = 7 });
        calendar.Status.Should().BeTrue(calendar.Message);
        var cells = calendar.Data.Unassigned.Single(x => x.RoomTypeId == R.Type).Cells;
        cells[0].DayCount.Should().Be(1);
        cells[0].HourCount.Should().Be(1, "R-05-01-22: thuê giờ đếm ở ngày nhận, hậu tố g");
        cells[1].DayCount.Should().Be(1);
        cells[1].HourCount.Should().Be(0);
        cells[2].DayCount.Should().Be(0, "ngày trả không giữ đêm");
        calendar.Data.Occupancy[0].TotalRooms.Should().Be(2, "VW-02: hai phòng cho thuê của khách sạn 1");
        calendar.Data.Occupancy[0].HeldRooms.Should().Be(1, "Giữ gồm cả phòng-đơn chưa có RoomId (R-05-01-23) — nhưng THUÊ GIỜ không chiếm Tồn VW-02 (ĐỔI 2026-12-04 theo dev, Reservation decisions #95.1)");
    }

    [Fact]
    public async Task TimPhong_CaKhachSan_KhongLoKhachSanKhac()
    {
        var (service, _, _) = _rig.Request();
        var hits = await service.SearchRooms(new RoomPlanSearchRoomQuery { Keyword = "01" });
        hits.Status.Should().BeTrue(hits.Message);
        hits.Data.Select(x => x.Code).Should().BeEquivalentTo(["101"], "201 thuộc khách sạn 2 (H1 lọc)");
        hits.Data[0].PageIndex.Should().Be(1);
    }

    [Fact]
    public async Task ChiTietPhong_KhachSanKhac_TuChoi403_KhongTraDuLieu()
    {
        var (service, inner, _) = _rig.Request();
        var detail = await service.GetRoomDetail(R.OtherRoom);
        detail.Status.Should().BeFalse("R-05-02-1: Id của khách sạn khác bị từ chối");
        detail.Data.Should().BeNull();
        inner.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("IDOR ⇒ 403");
    }

    [Fact]
    public async Task ChiTietPhong_PhongDonQuyetDinh_KhachChuaRoi_KhongSoGiayTo()
    {
        var stay = R.SeedBooking("BK-G", roomId: R.Room101, checkIn: D.AddDays(-1).AddHours(14), days: 3).Room;
        R.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id = {stay}");
        var (service, inner, _) = _rig.Request();
        inner.Customers.Add(1, 501, "Trần Thị B");
        inner.Customers.Add(1, 502, "Lê Văn C");
        R.SeedGuest(stay, 501);
        R.SeedGuest(stay, 502, left: D.AddHours(8));

        var detail = await service.GetRoomDetail(R.Room101);
        detail.Status.Should().BeTrue(detail.Message);
        detail.Data.Status.Should().Be(ERoomPlanStatus.Occupied);
        var line = detail.Data.Reservations.Should().ContainSingle().Subject;
        line.BookingReference.Should().Be("BK-G");
        line.GuestNames.Should().BeEquivalentTo(["Trần Thị B"], "chỉ khách CHƯA rời (R-05-02-26)");
        typeof(App.Modules.PMS.Application.DTO.RoomPlanDetailReservationDTO).GetProperties().Select(p => p.Name)
            .Should().NotContain(n => n.Contains("Identification", StringComparison.Ordinal), "R-05-02-12: không số giấy tờ");
    }

    [Fact]
    public async Task NguCanh_TraCf10CuaKhachSan_DeFeChanPhongThuCf10Cong1()
    {
        R.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 3 WHERE Id = 1");
        var (service, _, _) = _rig.Request();
        var context = await service.GetContext();
        context.Status.Should().BeTrue(context.Message);
        context.Data.MaxRoomsPerReservation.Should().Be(3, "FE truyền CF-10 vào applyCellClick (ROOM_LIMIT — review #29)");
    }

    public void Dispose() => _rig.Dispose();
}
