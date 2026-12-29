using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// «Việc hôm nay» của một đơn (GET GetTodayWork, F-06-01 R-06-01-30, dev chốt 2026-12-28): từng loại việc, thứ tự, tiền, mốc quá hạn, và ĐÚNG CÙNG kết quả với kiểm Đóng ngày NA-02, NA-03, NA-04, NA-06 (khai báo lưu trú NA-05, NA-31: tệp <c>.Declaration</c>).
/// Folio THẬT trên cùng SQLite (lessons #3). Đồng hồ thật đã qua ngày hệ thống của giàn (21/11) ⇒ giờ nghiệp vụ = cuối ngày 21/11.
/// </summary>
public sealed partial class ReservationTodayWorkTests : IDisposable
{
    private const int Booked = 1;
    private const int Checkin = 3;
    private const int Checkout = 4;
    private const int Cancel = 2;
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<ReservationTodayWorkDTO> WorkAsync(int reservation)
    {
        var result = await ReservationDetailFactory.Detail(_rig.Request()).GetTodayWork(reservation);
        result.Status.Should().BeTrue(result.Message);
        return result.Data!;
    }

    /// <summary>Đơn chỉ có đúng một phòng ở trạng thái / kỳ ở đã cho.</summary>
    private (int Reservation, int Room) Order(string reference, int status, DateTime checkIn, int days, int? roomId = null, int typeId = 0, int rental = 0, int guests = 1, bool declared = true)
    {
        var (reservation, first) = _rig.SeedBooking(reference);
        _rig.Base.Execute($"DELETE FROM \"ReservationRoom\" WHERE Id = {first}");
        return (reservation, Stay(reservation, status, checkIn, days, roomId, typeId, rental, guests, declared));
    }

    /// <summary>Khách của phòng đang ở / đã trả mặc định ĐÃ khai báo lưu trú, để các ca không nói về khai báo không có thêm việc đó.</summary>
    private int Stay(int reservation, int status, DateTime checkIn, int days, int? roomId = null, int typeId = 0, int rental = 0, int guests = 1, bool declared = true)
    {
        var room = _rig.SeedRoom(reservation, status, roomId, checkIn, days, typeId, rental: rental);
        for (var i = 0; i < guests; i++)
        {
            _rig.SeedGuest(room, 1 + i);
            if (declared && status is Checkin or Checkout)
                Declaration(reservation, room, 1 + i, Declared);
        }

        return room;
    }

    private void Charge(int reservation, int room) => _rig.SeedTransaction(reservation, room, room, 500_000m, "ROOM_DAY", D);

    /// <summary>Ghi ngày hệ thống lúc phòng vào trạng thái cuối, và đưa đơn về cùng trạng thái khi cả đơn đã đóng.</summary>
    private void Closed(int reservation, int room, DateTime day, bool wholeOrder = true)
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StatusDateSystem = '{day:yyyy-MM-dd}' WHERE Id = {room}");
        if (wholeOrder)
            _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = (SELECT Status FROM \"ReservationRoom\" WHERE Id = {room}) WHERE Id = {reservation}");
    }

    private void Pay(int reservation, int? folio, decimal amount, DateTime day) => _rig.SeedTransaction(reservation, folio, folio, -amount, dateSystem: day, nature: 1, paymentKind: 0);

    private void Hold(int reservation, DateTime until) => _rig.Base.Execute($"UPDATE \"Reservation\" SET IsHold = 1, HoldUntil = '{ReservationRig.Text(until)}' WHERE Id = {reservation}");

    [Fact]
    public async Task PhongChuaDen_ChiHienBuocKeTiep()
    {
        var today = D.AddHours(14);
        var (reservation, unassigned) = Order("BK-2026-00001", Booked, today, 2, roomId: null, guests: 0);
        var noGuest = Stay(reservation, Booked, today, 2, _rig.Room101, guests: 0);
        var ready = Stay(reservation, Booked, today, 2, _rig.Room102);
        var late = Stay(reservation, Booked, D.AddDays(-1).AddHours(14), 3, guests: 0);
        Stay(reservation, Booked, D.AddDays(1).AddHours(14), 2, guests: 0);   // ngày mai mới đến

        var work = await WorkAsync(reservation);

        work.SystemDate.Should().Be(D);
        work.IsRelevant.Should().BeTrue();
        work.Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId)).Should().Equal(
            (EReservationTodayWork.NotArrived, late), (EReservationTodayWork.Assign, unassigned), (EReservationTodayWork.GuestArriving, noGuest), (EReservationTodayWork.CheckIn, ready));
        work.Items.Should().OnlyContain(x => x.Required && x.Amount == null, "NA-03 chặn Đóng ngày; các việc này không có tiền");
        work.Items[0].Since.Should().Be(D.AddDays(-1).AddHours(14));
        work.Items.Skip(1).Should().OnlyContain(x => x.Since == null);
        work.Items[2].Rooms.Single().RoomCode.Should().Be("101");
        work.Items[1].Rooms.Single().RoomCode.Should().BeNull("chưa xếp phòng");
        work.Items[1].Rooms.Single().RoomTypeName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PhongDangO_DenHan_QuaHan_ThieuTienDem_ChuaCoKhach()
    {
        var (reservation, overdue) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var dueToday = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1, _rig.Room101);
        var staying = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 4, _rig.Room102, guests: 0);
        Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 3, guests: 0);   // đã trả: không còn việc
        _rig.SeedPrice(staying, D, 700_000m);
        _rig.SeedTransaction(reservation, overdue, overdue, 1_200_000m, "ROOM_DAY", D.AddDays(-2));
        _rig.SeedTransaction(reservation, dueToday, dueToday, -300_000m, dateSystem: D.AddDays(-1), nature: 1, paymentKind: 0);   // Folio dư tiền: không trừ vào phòng khác, không hiện số âm

        var work = await WorkAsync(reservation);

        work.Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId, x.Required, x.Amount)).Should().Equal(
            (EReservationTodayWork.Overdue, overdue, true, (decimal?)1_200_000m), (EReservationTodayWork.CheckOut, dueToday, true, null),
            (EReservationTodayWork.RoomCharge, staying, true, 700_000m), (EReservationTodayWork.GuestStaying, staying, false, null));
        work.Items[0].Since.Should().Be(D.AddDays(-1).AddHours(12), "ngày trả của phòng quá hạn");
    }

    [Fact]
    public async Task GhiTienPhong_CongGiaDemNay_ThieuGiaMotPhongThiDeTrong()
    {
        var (reservation, a) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        var b = Stay(reservation, Checkin, D.AddHours(14), 2);
        var paid = Stay(reservation, Checkin, D.AddHours(14), 2);
        var free = Stay(reservation, Checkin, D.AddHours(14), 2);
        _rig.SeedPrice(a, D.AddDays(-1), 111_000m);
        _rig.SeedPrice(a, D, 999_000m, effective: false);
        _rig.SeedPrice(a, D, 500_000m);
        _rig.SeedPrice(a, D.AddDays(1), 222_000m);
        _rig.SeedPrice(b, D, 600_000m);
        _rig.SeedPrice(paid, D, 500_000m);
        _rig.SeedPrice(free, D);   // giá 0: đêm miễn tiền phòng (NA-06)
        Charge(reservation, paid);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        item.Kind.Should().Be(EReservationTodayWork.RoomCharge);
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(a, b);
        item.Amount.Should().Be(1_100_000m, "chỉ giá đang hiệu lực của đêm nay, đúng hai phòng còn thiếu");

        _rig.Base.Execute($"DELETE FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {b}");
        (await WorkAsync(reservation)).Items.Single().Amount.Should().BeNull("một phòng chưa có giá: không hiện tổng thiếu");
    }

    [Fact]
    public async Task TraPhong_TienChiCongPhongConNo_PhongDuTienKhongBuTru()
    {
        var (reservation, owes) = Order("BK-2026-00001", Checkin, D.AddDays(-2).AddHours(14), 2);
        var prepaid = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, owes, owes, 1_200_000m, "ROOM_DAY", D.AddDays(-2));
        _rig.SeedTransaction(reservation, prepaid, prepaid, -300_000m, dateSystem: D.AddDays(-1), nature: 1, paymentKind: 0);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(owes, prepaid);
        item.Amount.Should().Be(1_200_000m, "mỗi phòng trả ở Folio của nó, tiền dư phòng này không trả nợ phòng kia");
    }

    [Fact]
    public async Task DaTraHoacHuyPhong_ConNo_LaViecPhaiXong_TraDuThiHetViec()
    {
        var (reservation, left) = Order("BK-2026-00001", Checkout, D.AddDays(-2).AddHours(14), 2);
        var cancelled = Stay(reservation, Cancel, D.AddHours(14), 2);
        Closed(reservation, left, D);
        Closed(reservation, cancelled, D);
        _rig.SeedTransaction(reservation, left, left, 700_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, cancelled, cancelled, 200_000m, "CANCEL_FEE", D);
        _rig.SeedTransaction(reservation, null, null, 50_000m, dateSystem: D);

        var work = await WorkAsync(reservation);
        work.IsRelevant.Should().BeTrue("đơn đã đóng nhưng còn việc");
        var item = work.Items.Should().ContainSingle().Subject;
        (item.Kind, item.Required, item.Amount, item.SharedFolio).Should().Be((EReservationTodayWork.Unsettled, true, 950_000m, true));
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(left, cancelled);

        Pay(reservation, left, 700_000m, D);
        Pay(reservation, cancelled, 200_000m, D);
        Pay(reservation, null, 50_000m, D);
        var done = await WorkAsync(reservation);
        done.Items.Should().BeEmpty();
        done.IsRelevant.Should().BeFalse("đã đóng và hết nợ: không còn gì để theo dõi");
    }

    [Fact]
    public async Task DaTraPhong_ChiConTienDu_SoAm_CoBillNoThiChiNeuPhanNo()
    {
        var (reservation, owes) = Order("BK-2026-00001", Checkout, D.AddDays(-2).AddHours(14), 2);
        var credit = Stay(reservation, Checkout, D.AddDays(-2).AddHours(14), 2);
        Closed(reservation, owes, D);
        Closed(reservation, credit, D);
        _rig.SeedTransaction(reservation, owes, owes, 700_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, credit, 300_000m, D);

        var debt = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (debt.Amount, debt.SharedFolio).Should().Be((700_000m, false), "không trừ tiền dư của phòng kia vào số nợ");
        debt.Rooms.Select(x => x.ReservationRoomId).Should().Equal(owes);

        Pay(reservation, owes, 700_000m, D);
        var surplus = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        surplus.Amount.Should().Be(-300_000m);
        surplus.Rooms.Select(x => x.ReservationRoomId).Should().Equal(credit);
    }

    /// <summary>Đường phát sinh thật (F-06-15 R-06-15-6): đã huỷ phòng rồi huỷ giao dịch phí huỷ ở sổ quỹ chung ⇒ dư đúng khoản cân, tới khi hoàn tác phòng. Đóng từ hai phòng thì không đoán phòng nào.</summary>
    [Fact]
    public async Task ChiSoQuyChungChuaVe0_NeuPhongDuyNhatDongHomNay()
    {
        var (reservation, room) = Order("BK-2026-00001", Cancel, D.AddHours(14), 2);
        var before = Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 2);
        Closed(reservation, before, D.AddDays(-1));
        Closed(reservation, room, D);
        Pay(reservation, null, 150_000m, D);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (item.Amount, item.SharedFolio).Should().Be((-150_000m, true));
        item.Rooms.Select(x => (x.ReservationRoomId, x.Status)).Should().Equal((room, EReservationRoomStatus.Cancel));

        Closed(reservation, before, D);
        (await WorkAsync(reservation)).Items.Single().Rooms.Should().BeEmpty();
    }

    /// <summary>Đơn còn phòng đang ở: chỉ tính Folio của phòng đã trả hôm nay (NA-19); sổ quỹ chung và phòng trả từ hôm trước không phải việc hôm nay. Hôm nay có giao dịch ở Folio phòng đã trả từ trước thì lại là việc.</summary>
    [Fact]
    public async Task ConPhongDangO_ChiTinhPhongTraHomNay_KhongTinhSoQuyChung()
    {
        var (reservation, staying) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 4);
        var today = Stay(reservation, Checkout, D.AddDays(-2).AddHours(14), 2);
        var yesterday = Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 2);
        Charge(reservation, staying);
        Closed(reservation, today, D, wholeOrder: false);
        Closed(reservation, yesterday, D.AddDays(-1), wholeOrder: false);
        _rig.SeedTransaction(reservation, today, today, 400_000m, dateSystem: D.AddDays(-1));
        _rig.SeedTransaction(reservation, yesterday, yesterday, 90_000m, dateSystem: D.AddDays(-2));
        _rig.SeedTransaction(reservation, null, null, 50_000m, dateSystem: D);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (item.Kind, item.Amount, item.SharedFolio).Should().Be((EReservationTodayWork.Unsettled, 400_000m, false));
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(today);

        _rig.SeedTransaction(reservation, yesterday, yesterday, 10_000m, dateSystem: D);
        var both = (await WorkAsync(reservation)).Items.Single();
        both.Amount.Should().Be(500_000m, "phòng trả hôm trước có giao dịch hôm nay: Đóng ngày xét lại cả Folio đó");
        both.Rooms.Select(x => (x.ReservationRoomId, x.StatusDateSystem)).Should().Equal((today, DateOnly.FromDateTime(D)), (yesterday, DateOnly.FromDateTime(D.AddDays(-1))));
    }

    /// <summary>VW-06 phải khoanh ngay ở câu đọc về ĐÚNG đơn đang hỏi, không trả phòng của đơn khác.</summary>
    [Fact]
    public async Task PhongThieuTienDem_ChiTraPhongCuaDonDangHoi()
    {
        var (mine, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        var (other, otherRoom) = Order("BK-2026-00002", Checkin, D.AddDays(-1).AddHours(14), 3, _rig.Room101);
        _rig.SeedPrice(room, D, 500_000m);
        _rig.SeedPrice(otherRoom, D, 500_000m);
        var view = _rig.Request().BalanceView;

        (await view.GetRoomsMissingNightAsync(mine, D)).Should().Equal(room);
        (await view.GetRoomsMissingNightAsync(other, D)).Should().Equal(otherRoom);
    }

    [Fact]
    public async Task BillChuaVe0_ChiTraBillCuaDonDangHoi()
    {
        var (mine, room) = Order("BK-2026-00001", Checkout, D.AddDays(-1).AddHours(14), 1);
        var (other, otherRoom) = Order("BK-2026-00002", Checkout, D.AddDays(-1).AddHours(14), 1);
        foreach (var (reservation, stay, amount) in new[] { (mine, room, 100_000m), (other, otherRoom, 200_000m) })
        {
            Closed(reservation, stay, D);
            _rig.SeedTransaction(reservation, stay, stay, amount, dateSystem: D);
        }

        (await _rig.Request().BalanceView.GetUnsettledFinalBillsAsync(mine, D)).Should().ContainSingle().Which.Balance.Should().Be(100_000m);
    }

    [Fact]
    public async Task DaXongHet_VanTheoDoi_ConPhongDangO_DonChuaToiHoacDaKetThucThiKhong()
    {
        var (staying, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        Charge(staying, room);
        var (future, _) = Order("BK-2026-00002", Booked, D.AddDays(5).AddHours(14), 2);
        var (done, _) = Order("BK-2026-00003", Checkout, D.AddDays(-2).AddHours(14), 2);

        var work = await WorkAsync(staying);
        work.Items.Should().BeEmpty();
        work.IsRelevant.Should().BeTrue("còn phòng đang ở: màn hiện «đã xong»");
        (await WorkAsync(future)).IsRelevant.Should().BeFalse();
        (await WorkAsync(done)).IsRelevant.Should().BeFalse();
    }

    [Fact]
    public async Task KhachDaRoi_LaChuaCoKhach_PhongKhongLuuTru_KhongDoiKhach()
    {
        var hall = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hội trường"), ("GuestNumber", 20), ("Order", 9), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var hallRoom = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, hall, "HT1");
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3, guests: 0);
        Charge(reservation, room);
        _rig.SeedGuest(room, 1, left: D.AddHours(9));
        var arriving = Stay(reservation, Booked, D.AddHours(14), 1, hallRoom, hall, guests: 0);

        (await WorkAsync(reservation)).Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId)).Should().Equal(
            (EReservationTodayWork.CheckIn, arriving), (EReservationTodayWork.GuestStaying, room));
    }

    [Fact]
    public async Task QuaHanGiuPhong_ChiKhiConPhongBooked_LaViecCuaCaDon()
    {
        var (held, _) = Order("BK-2026-00001", Booked, D.AddDays(3).AddHours(14), 2);
        var (inTime, _) = Order("BK-2026-00002", Booked, D.AddDays(3).AddHours(14), 2);
        var (arrived, room) = Order("BK-2026-00003", Checkin, D.AddHours(14), 2);
        Charge(arrived, room);
        Hold(held, D.AddHours(18));
        Hold(inTime, D.AddDays(1).AddHours(8));
        Hold(arrived, D.AddHours(18));
        var (confirmed, _) = Order("BK-2026-00004", Booked, D.AddDays(3).AddHours(14), 2);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET IsHold = 0, HoldUntil = '{ReservationRig.Text(D.AddHours(18))}' WHERE Id = {confirmed}");

        var item = (await WorkAsync(held)).Items.Should().ContainSingle().Subject;
        item.Should().BeEquivalentTo(new ReservationTodayWorkItemDTO { Kind = EReservationTodayWork.HoldExpired, Required = false, Since = D.AddHours(18) });
        (await WorkAsync(inTime)).Items.Should().BeEmpty();
        (await WorkAsync(arrived)).Items.Should().BeEmpty();
        (await WorkAsync(confirmed)).Items.Should().BeEmpty("đã xác nhận đặt phòng: hạn giữ cũ không còn nghĩa");
    }

    /// <summary>Đối chiếu hai đường: mỗi vướng của NA-02, NA-03, NA-04, NA-06 phải có đúng một việc của đơn đó, và ngược lại — kể cả thuê giờ, phòng đã huỷ / No-show / đã trả, và đêm đã ghi tiền.</summary>
    [Fact]
    public async Task DoiChieu_CungKetQuaVoiKiemDongNgay()
    {
        var orders = new List<int>();
        var number = 0;
        foreach (var status in Enum.GetValues<EReservationRoomStatus>().Select(x => (int)x))
            foreach (var start in new[] { -2, -1, 0, 1 })
                foreach (var days in new[] { 1, 2, 4 })
                    foreach (var rental in new[] { 0, 1 })
                    {
                        var (reservation, room) = Order($"BK-2026-{++number:00000}", status, D.AddDays(start).AddHours(14), days, rental: rental, guests: number % 2);
                        orders.Add(reservation);
                        _rig.SeedPrice(room, D, number % 5 == 0 ? 0 : 400_000m);
                        if (number % 3 == 0)
                            Charge(reservation, room);
                        if (status is not (Booked or Checkin))
                            Closed(reservation, room, D.AddDays(number % 2 == 0 ? 0 : -1), wholeOrder: number % 5 != 0);
                        if (number % 7 == 0)
                            _rig.SeedTransaction(reservation, number % 14 == 0 ? null : room, null, number % 3 == 0 ? -80_000m : 80_000m, dateSystem: number % 4 == 0 ? D : D.AddDays(-1));
                        if (number % 4 == 0)
                            Hold(reservation, D.AddHours(number % 8 == 0 ? 6 : 40));
                    }

        var expected = await DayCloseIssuesAsync();
        var detail = ReservationDetailFactory.Detail(_rig.Request());
        var actual = new Dictionary<string, List<string>> { ["NA-02"] = [], ["NA-03"] = [], ["NA-04"] = [], ["NA-06"] = [], ["NA-07 / NA-19"] = [] };
        foreach (var reservation in orders)
            foreach (var item in (await detail.GetTodayWork(reservation)).Data!.Items)
            {
                var check = item.Kind switch
                {
                    EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut => "NA-02",
                    EReservationTodayWork.NotArrived or EReservationTodayWork.Assign or EReservationTodayWork.GuestArriving or EReservationTodayWork.CheckIn => "NA-03",
                    EReservationTodayWork.HoldExpired => "NA-04",
                    EReservationTodayWork.RoomCharge => "NA-06",
                    EReservationTodayWork.Unsettled => "NA-07 / NA-19",
                    _ => null,
                };
                item.Required.Should().Be(check is not (null or "NA-04"));
                if (check is not null)
                    actual[check].Add($"/main/reservation?reservationId={reservation}");
            }

        foreach (var (check, links) in expected)
        {
            links.Should().NotBeEmpty($"{check}: dữ liệu gieo phải tạo được vướng");
            actual[check].Should().BeEquivalentTo(links, check);
        }
    }

    private async Task<Dictionary<string, List<string>>> DayCloseIssuesAsync()
    {
        var r = _rig.Request();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var stays = new ReservationRoomRepository(r.Db, cache, r.Hotel);
        var reservations = new ReservationRepository(r.Db, cache, r.Hotel);
        var rooms = new RoomRepository(r.Db, cache, r.Hotel);
        var context = new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Close, Now = AppClock.Now, BusinessDate = D };
        var result = new Dictionary<string, List<string>>();
        foreach (var check in new INightAuditCheck[]
                 {
                     new ReservationDueCheckoutNightAuditCheck(stays, reservations, rooms), new ReservationNotArrivedNightAuditCheck(stays, reservations, rooms), new ReservationHoldExpiredNightAuditCheck(stays, reservations),
                     new FolioRoomChargeNightAuditCheck(stays, new TransactionRepository(r.Db, cache, r.Hotel), new ReservationRoomPriceRepository(r.Db, cache, r.Hotel), rooms, reservations),
                 })
            result[check.Descriptor.CheckCode] = (await check.RunAsync(context, default)).Issues.Select(x => LinkOf(x.FixLink!)).ToList();
        // Số dư sau khi đóng: NA-07 (cả đơn) và NA-19 (từng phòng) có thể cùng báo một đơn ⇒ gộp theo đơn. Bỏ vướng «thiếu tiền phòng» của NA-19: khác loại việc.
        var transactions = new TransactionRepository(r.Db, cache, r.Hotel);
        var final = new FolioFinalRoomNightAuditCheck(transactions, stays, new ReservationRoomPriceRepository(r.Db, cache, r.Hotel), reservations, rooms, r.BalanceView);
        var closed = new FolioClosedOrderBalanceNightAuditCheck(stays, reservations, r.BalanceView, rooms, transactions);
        var perRoom = (await final.RunAsync(context, default)).Issues.Where(x => x.IssueCode == FolioFinalRoomNightAuditCheck.IssueBalance).Select(x => LinkOf(x.FixLink!)).ToHashSet();
        var perOrder = (await closed.RunAsync(context, default)).Issues.Select(x => LinkOf(x.FixLink!)).ToHashSet();
        perRoom.Except(perOrder).Should().NotBeEmpty("phải có đơn chỉ NA-19 báo");
        perOrder.Except(perRoom).Should().NotBeEmpty("phải có đơn chỉ NA-07 báo (sổ quỹ chung)");
        result["NA-07 / NA-19"] = [.. perRoom.Union(perOrder)];
        return result;
    }

    /// <summary>Chỉ giữ Id đơn của đường dẫn sửa (NA-06 dẫn tới Folio, ba kiểm kia tới đơn).</summary>
    private static string LinkOf(string link) => "/main/reservation?reservationId=" + System.Text.RegularExpressions.Regex.Match(link, @"reservationId=(\d+)").Groups[1].Value;

    [Fact]
    public async Task KhachSanKhac_KhongCoDon_VaChuaCoNgayHeThong()
    {
        var (other, _) = _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var (mine, _) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        foreach (var id in new[] { other, 999_999 })
        {
            var result = await detail.GetTodayWork(id);
            result.Status.Should().BeFalse();
            result.Message.Should().Be(ReservationRules.MsgNotFound);
        }

        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");
        (await WorkAsync(mine)).Should().BeEquivalentTo(new ReservationTodayWorkDTO { ReservationId = mine });
    }

    [Fact]
    public async Task SoTruyVan_KhongTangTheoSoPhong()
    {
        async Task<int> CountAsync(string reference, int rooms)
        {
            var (reservation, _) = Order(reference, Checkin, D.AddDays(-3).AddHours(14), 2);
            for (var i = 0; i < rooms; i++)
            {
                var physical = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, $"{reservation}-{i}");
                _rig.SeedPrice(Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 3, physical, guests: 0), D, 500_000m);
                Stay(reservation, Booked, D.AddHours(14), 2, guests: 0);
            }
            var counter = new ReservationSqlCounter();
            var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
            counter.Enabled = true;
            (await detail.GetTodayWork(reservation)).Data!.Items.Should().HaveCount(4);
            return counter.Commands.Count;
        }

        var few = await CountAsync("BK-2026-00001", 1);
        (await CountAsync("BK-2026-00002", 12)).Should().Be(few);
    }

    /// <summary>Số dư cả đơn đọc MỘT lần, kể cả khi đơn vừa có phòng quá hạn vừa có phòng đến hạn trả.</summary>
    [Fact]
    public async Task SoTruyVan_VuaQuaHanVuaDenHan_KhongDocSoDuHaiLan()
    {
        async Task<int> CountAsync(int reservation, int kinds)
        {
            var counter = new ReservationSqlCounter();
            var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
            counter.Enabled = true;
            (await detail.GetTodayWork(reservation)).Data!.Items.Should().HaveCount(kinds);
            return counter.Commands.Count;
        }

        var (overdue, _) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var (both, _) = Order("BK-2026-00002", Checkin, D.AddDays(-3).AddHours(14), 2);
        Stay(both, Checkin, D.AddDays(-1).AddHours(14), 1);

        (await CountAsync(both, 2)).Should().Be(await CountAsync(overdue, 1));
    }
}
