using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Declaration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Common;
using PTCore.Persistence.Base;
using System.Globalization;
using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Việc «chưa khai báo lưu trú» của một đơn (R-06-01-30 mục (11), dev yêu cầu 2026-12-29): hồ sơ chưa khai báo (kể cả còn hạn) và khách đã nhận phòng mà chưa có hồ sơ; đối chiếu với NA-05, NA-31 và với chính phần lập hồ sơ <see cref="DeclarationRefresher"/>. Giờ nghiệp vụ của giàn = cuối ngày 21/11.
/// </summary>
public sealed partial class ReservationTodayWorkTests
{
    private const int Incomplete = 0;
    private const int Ready = 1;
    private const int Exported = 2;
    private const int Declared = 3;
    private const int Error = 4;
    private const int Vn = 1;
    private const int Us = 2;

    /// <summary>Bốn khách Việt Nam, Id 1…4 (khung nhìn khai báo chỉ tính khách có thật trong khách sạn).</summary>
    public ReservationTodayWorkTests()
    {
        for (var id = 1; id <= 4; id++)
            _rig.Base.SeedRaw("Customer", ("Id", id), ("HotelId", 1), ("FullName", $"Khách {id}"), ("NationalityId", Vn), ("IsAnonymized", 0), ("IdDocRevision", 1), ("Sex", 0), ("CreatedDate", "2026-01-01 00:00:00"));
    }

    /// <summary>Gieo một hồ sơ khai báo. <paramref name="basis"/> trống = 14:00 ngày hệ thống (khách Việt Nam ⇒ hạn 23:00 cùng ngày, đã quá hạn ở cuối ngày).</summary>
    private int Declaration(int reservation, int room, int? customer, int status, int? nationality = Vn, DateTime? basis = null, bool noBasis = false, params (string Column, object? Value)[] more)
        => _rig.Base.SeedRaw("StayDeclaration",
        [
            ("HotelId", 1), ("ReservationId", reservation), ("ReservationRoomId", room), ("CustomerId", customer), ("NationalityId", nationality), ("Status", status),
            ("DeadlineBasisAt", noBasis ? null : ReservationRig.Text(basis ?? D.AddHours(14))), ("ContentVersion", 1), ("CreatedDate", "2026-01-01 00:00:00"), .. more,
        ]);

    private async Task<ReservationTodayWorkItemDTO?> DeclarationItemAsync(int reservation) => (await WorkAsync(reservation)).Items.SingleOrDefault(x => x.Kind == EReservationTodayWork.Declaration);

    private static IEnumerable<int> RoomsOf(ReservationTodayWorkItemDTO? item) => item!.Rooms.Select(x => x.ReservationRoomId);

    [Fact]
    public async Task KhaiBao_KhachChuaCoHoSo_LaViecNenLam_CoHanNhuLucLapHoSo_KhaiBaoXongThiHetViec()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, declared: false);
        Charge(reservation, room);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (item.Kind, item.Required, item.GuestCount, item.NeedsRefresh, item.Late, item.Since, item.Amount).Should()
            .Be((EReservationTodayWork.Declaration, false, 1, true, true, D.AddHours(23), null), "NA-31 chỉ cảnh báo, không chặn Đóng ngày; hạn tính từ giờ nhận phòng như lúc lập hồ sơ");
        RoomsOf(item).Should().Equal(room);

        var record = Declaration(reservation, room, 1, Incomplete);
        var waiting = await DeclarationItemAsync(reservation);
        (waiting!.GuestCount, waiting.NeedsRefresh, waiting.Late, waiting.Since).Should().Be((1, false, true, D.AddHours(23)));

        _rig.Base.Execute($"UPDATE \"StayDeclaration\" SET Status = {Declared} WHERE Id = {record}");
        var done = await WorkAsync(reservation);
        done.Items.Should().BeEmpty();
        done.IsRelevant.Should().BeTrue("còn phòng đang ở: màn hiện «đã xong»");
    }

    [Theory]
    [InlineData(Incomplete, true)]
    [InlineData(Ready, true)]
    [InlineData(Exported, true)]
    [InlineData(Declared, false)]
    [InlineData(Error, true)]
    public async Task KhaiBao_ChiHoSoDaKhaiBaoMoiHetViec(int status, bool expected)
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, declared: false);
        Declaration(reservation, room, 1, status);

        ((await DeclarationItemAsync(reservation)) is not null).Should().Be(expected);
    }

    /// <summary>Hạn: khách Việt Nam đến sau giờ hạn ⇒ 08:00 hôm sau; khách nước ngoài ⇒ 12 giờ; không rõ quốc tịch hoặc chưa có mốc ⇒ không có hạn. Còn hạn vẫn là việc của hôm nay.</summary>
    [Fact]
    public async Task KhaiBao_ConHan_VanNhac_HanSomNhatCuaDon_QuaHanThiCoCo()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, guests: 0);
        void Guest(int customer, int? nationality, DateTime? basis = null, bool noBasis = false)
        {
            _rig.SeedGuest(room, customer);
            Declaration(reservation, room, customer, Ready, nationality, basis, noBasis);
        }

        Guest(1, null);
        Guest(2, Vn, noBasis: true);

        var unknown = await DeclarationItemAsync(reservation);
        (unknown!.GuestCount, unknown.Late, unknown.Since).Should().Be((2, false, null));

        Guest(3, Us, D.AddHours(22));
        var inTime = await DeclarationItemAsync(reservation);
        (inTime!.GuestCount, inTime.Late, inTime.Since).Should().Be((3, false, D.AddDays(1).AddHours(10)));

        Guest(4, Vn, D.AddHours(23).AddMinutes(30));
        (await DeclarationItemAsync(reservation))!.Since.Should().Be(D.AddDays(1).AddHours(8), "hạn sớm nhất trong các khách");

        _rig.Base.Execute($"UPDATE \"StayDeclaration\" SET DeadlineBasisAt = '{ReservationRig.Text(D.AddHours(9))}' WHERE CustomerId = 3");
        var late = await DeclarationItemAsync(reservation);
        (late!.GuestCount, late.Late, late.Since).Should().Be((4, true, D.AddHours(21)));
    }

    /// <summary>Hồ sơ không còn phải khai: hết hiệu lực, đã dọn, đang chờ xoá, Cần huỷ khai báo. Hồ sơ hết hiệu lực KHÔNG tính là «đã có hồ sơ» (lần Làm mới sau dựng lại), hồ sơ đóng băng (R-07-01-36) thì tính.</summary>
    [Fact]
    public async Task KhaiBao_HoSoKhongConPhaiKhai_KhongLaViec()
    {
        var stamp = ReservationRig.Text(D.AddHours(15));
        var cases = new ((string Column, object? Value)[] More, int Guests)[]
        {
            ([("IsObsolete", 1)], 1), ([("IsPersonalDataCleared", 1)], 0), ([("CheckinRevertedAt", stamp)], 0),
            ([("IsObsolete", 1), ("IsPersonalDataCleared", 1)], 0), ([("IsObsolete", 1), ("ErasureRequestedAt", stamp)], 0),
        };
        for (var i = 0; i < cases.Length; i++)
        {
            var (more, guests) = cases[i];
            var (reservation, room) = Order($"BK-2026-0000{i + 1}", Checkin, D.AddHours(14), 2, declared: false);
            Declaration(reservation, room, 1, Ready, more: more);

            var item = await DeclarationItemAsync(reservation);
            (item?.GuestCount ?? 0, item?.NeedsRefresh ?? false).Should().Be((guests, guests > 0), string.Join(" + ", more.Select(x => x.Column)));
        }
    }

    [Fact]
    public async Task KhaiBao_PhongChuaNhapKhach_ChiNhacMotLan_KhachDaRoiVanPhaiKhai()
    {
        var (reservation, empty) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, guests: 0);
        var noGuestRecord = Stay(reservation, Checkin, D.AddHours(14), 2, guests: 0);
        Charge(reservation, empty);
        Charge(reservation, noGuestRecord);
        Declaration(reservation, noGuestRecord, null, Incomplete, nationality: null);

        (await WorkAsync(reservation)).Items.Select(x => x.Kind).Should().Equal([EReservationTodayWork.GuestStaying], "nhập khách trước rồi mới khai báo được");

        _rig.SeedGuest(empty, 1, left: D.AddHours(9));
        Declaration(reservation, empty, 1, Ready);
        var item = await DeclarationItemAsync(reservation);
        (item!.GuestCount, item.NeedsRefresh).Should().Be((1, false));
        RoomsOf(item).Should().Equal(empty);
    }

    /// <summary>Phòng đã có khách nhưng hồ sơ vẫn là dòng thiếu khách (chưa bấm Làm mới): nêu MỘT khách với hạn của khách đó, không cộng thêm dòng thiếu khách (dòng này lấy hạn sớm hơn trong hai cách tính).</summary>
    [Fact]
    public async Task KhaiBao_DongThieuKhachCuaPhongDaCoKhach_NeuKhachCanLamMoi()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, declared: false);
        _rig.Base.Execute($"UPDATE \"Customer\" SET NationalityId = {Us} WHERE Id = 1");
        Declaration(reservation, room, null, Incomplete, nationality: null);

        var item = await DeclarationItemAsync(reservation);
        (item!.GuestCount, item.NeedsRefresh, item.Since).Should().Be((1, true, D.AddDays(1).AddHours(2)));
        RoomsOf(item).Should().Equal(room);
    }

    /// <summary>Phòng đã trả mà không có khách nào, hồ sơ là dòng thiếu khách (NA-05 vẫn báo): nêu phòng và hạn, không đếm thành «1 khách».</summary>
    [Fact]
    public async Task KhaiBao_PhongDaTraKhongCoKhach_NeuPhong_KhongDemKhach()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkout, D.AddDays(-1).AddHours(14), 1, guests: 0);
        Closed(reservation, room, D);
        Declaration(reservation, room, null, Incomplete, nationality: null);

        var item = await DeclarationItemAsync(reservation);
        (item!.GuestCount, item.NeedsRefresh, item.Since, item.Late).Should().Be((0, false, D.AddHours(23), true));
        RoomsOf(item).Should().Equal(room);
    }

    /// <summary>Đơn đã trả phòng mà khách chưa khai báo thì nhãn vẫn hiện (NA-05 vẫn báo); bỏ diện miễn nhắc R-07-04-11.</summary>
    [Fact]
    public async Task KhaiBao_DonDaTraPhong_VanConViec_TruDienMienNhac()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkout, D.AddDays(-1).AddHours(14), 1, declared: false);
        Closed(reservation, room, D);
        var record = Declaration(reservation, room, 1, Incomplete, more: ("MissingCodes", "THIEU_GIAY_TO"));

        var work = await WorkAsync(reservation);
        work.IsRelevant.Should().BeTrue();
        var item = work.Items.Should().ContainSingle().Subject;
        (item.Kind, item.GuestCount, item.NeedsRefresh).Should().Be((EReservationTodayWork.Declaration, 1, false));
        item.Rooms.Single().Status.Should().Be(EReservationRoomStatus.Checkout);

        _rig.Base.Execute($"UPDATE \"StayDeclaration\" SET NoIdDocument = 1 WHERE Id = {record}");
        var exempt = await WorkAsync(reservation);
        exempt.Items.Should().BeEmpty("khách không có giấy tờ, đã rời: R-07-04-11");
        exempt.IsRelevant.Should().BeFalse();
    }

    [Fact]
    public async Task KhaiBao_PhongKhongLuuTru_KhongCanHoSo_ChiTinhDonDangHoi()
    {
        var hall = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hội trường"), ("GuestNumber", 20), ("Order", 9), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var hallRoom = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, hall, "HT1");
        var (mine, _) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, hallRoom, hall, declared: false);
        var (other, otherRoom) = Order("BK-2026-00002", Checkin, D.AddHours(14), 2, _rig.Room101, declared: false);
        var (third, thirdRoom) = Order("BK-2026-00003", Checkin, D.AddHours(14), 2, _rig.Room102, declared: false);
        Declaration(third, thirdRoom, 1, Ready);

        (await DeclarationItemAsync(mine)).Should().BeNull();
        RoomsOf(await DeclarationItemAsync(other)).Should().Equal(otherRoom);
        var item = await DeclarationItemAsync(third);
        (item!.GuestCount, item.NeedsRefresh).Should().Be((1, false));
    }

    /// <summary>Nhiều phòng gộp MỘT việc; phòng nêu theo thứ tự của đơn, đếm mọi khách; phòng vừa nhận (dưới 15 phút) chưa nhắc.</summary>
    [Fact]
    public async Task KhaiBao_NhieuPhong_GopMotViec_PhongVuaNhanChuaNhac()
    {
        var (reservation, noRecord) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, _rig.Room101, declared: false);
        var family = Stay(reservation, Checkin, D.AddHours(14), 2, _rig.Room102, guests: 2, declared: false);
        Declaration(reservation, family, 1, Ready);
        Declaration(reservation, family, 2, Error);
        Stay(reservation, Checkin, D.AddHours(14), 2);   // đã khai báo
        var justIn = Stay(reservation, Checkin, D.AddHours(23).AddMinutes(50), 2, declared: false);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET CheckInTime = '{ReservationRig.Text(D.AddHours(14))}' WHERE Id = {justIn}");   // 15 phút tính từ giờ nhận THỰC TẾ
        var left = Stay(reservation, Checkout, D.AddDays(-1).AddHours(14), 1, declared: false);
        Declaration(reservation, left, 1, Ready);

        var item = await DeclarationItemAsync(reservation);
        (item!.GuestCount, item.NeedsRefresh).Should().Be((4, true));
        RoomsOf(item).Should().Equal(noRecord, family, left).And.NotContain(justIn);
        item.Rooms.Select(x => x.RoomCode).Take(2).Should().Equal("101", "102");
    }

    /// <summary>Phòng ĐÃ có hồ sơ của khách này mà khách kia chưa có (thêm khách sau lần Làm mới), và khách đã trả phòng mà chưa ai Làm mới: tính theo phòng thì không thấy hai cảnh này và báo «đã xong» sai.</summary>
    [Fact]
    public async Task KhaiBao_KhachThemSau_VaKhachDaTraPhong_ChuaCoHoSo_VanNhac()
    {
        var (added, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2);
        (await DeclarationItemAsync(added)).Should().BeNull();
        _rig.SeedGuest(room, 2);
        var second = await DeclarationItemAsync(added);
        (second!.GuestCount, second.NeedsRefresh, second.Since).Should().Be((1, true, D.AddHours(23)));
        RoomsOf(second).Should().Equal(room);

        var (left, leftRoom) = Order("BK-2026-00002", Checkout, D.AddDays(-1).AddHours(14), 1, declared: false);
        Closed(left, leftRoom, D);
        var work = await WorkAsync(left);
        work.IsRelevant.Should().BeTrue();
        var item = work.Items.Should().ContainSingle().Subject;
        (item.Kind, item.GuestCount, item.NeedsRefresh, item.Late).Should().Be((EReservationTodayWork.Declaration, 1, true, true));
        RoomsOf(item).Should().Equal(leftRoom);
    }

    /// <summary>Hạn của khách CHƯA có hồ sơ theo quốc tịch của khách và giờ nhận phòng THỰC TẾ (trống thì giờ nhận) — cùng cách với hồ sơ.</summary>
    [Fact]
    public async Task KhaiBao_KhachChuaCoHoSo_HanTheoQuocTichVaGioNhanThucTe()
    {
        _rig.Base.Execute($"UPDATE \"Customer\" SET NationalityId = {Us} WHERE Id = 2");
        _rig.Base.Execute("UPDATE \"Customer\" SET NationalityId = 99 WHERE Id = 3");
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, guests: 0);
        _rig.SeedGuest(room, 3);
        (await DeclarationItemAsync(reservation))!.Since.Should().BeNull("không rõ quốc tịch: chưa xác định hạn (R-07-04-10)");

        _rig.SeedGuest(room, 2);
        var foreign = await DeclarationItemAsync(reservation);
        (foreign!.GuestCount, foreign.Since, foreign.Late).Should().Be((2, D.AddDays(1).AddHours(2), false));

        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET ActualCheckInTime = '{ReservationRig.Text(D.AddHours(9))}' WHERE Id = {room}");
        var actual = await DeclarationItemAsync(reservation);
        (actual!.Since, actual.Late).Should().Be((D.AddHours(21), true));
    }

    /// <summary>Khung nhìn chỉ thấy khách sạn đang mở: hỏi thẳng một đơn của khách sạn kia (có hồ sơ chưa khai và có khách chưa có hồ sơ) thì ra rỗng.</summary>
    [Fact]
    public async Task KhaiBao_KhachSanKhac_KhungNhinRaRong()
    {
        var (other, first) = _rig.SeedBooking("BK-2026-00009", hotelId: 2);
        _rig.Base.Execute($"DELETE FROM \"ReservationRoom\" WHERE Id = {first}");
        var room = _rig.SeedRoom(other, Checkin, checkIn: D.AddHours(14), hotelId: 2);
        _rig.Base.Execute("UPDATE \"Customer\" SET HotelId = 2 WHERE Id IN (3, 4)");
        _rig.SeedGuest(room, 3, hotelId: 2);
        _rig.SeedGuest(room, 4, hotelId: 2);
        var record = Declaration(other, room, 3, Ready);
        _rig.Base.Execute($"UPDATE \"StayDeclaration\" SET HotelId = 2 WHERE Id = {record}");

        async Task<int> RowsAsync()
        {
            var r = _rig.Request();
            var cache = new MemoryCache(new MemoryCacheOptions());
            var view = new StayDeclarationDueView(new StayDeclarationRepository(r.Db, cache, r.Hotel), new StayDeclarationSettingRepository(r.Db, cache, r.Hotel), ReservationDetailFactory.Nationalities());
            return (await view.GetByReservationAsync(other, D)).Rows.Count;
        }

        (await RowsAsync()).Should().Be(0);
        foreach (var table in new[] { "Reservation", "ReservationRoom", "ReservationRoomCustomer", "Customer", "StayDeclaration" })
            _rig.Base.Execute($"UPDATE \"{table}\" SET HotelId = 1");
        (await RowsAsync()).Should().Be(2, "đối chứng: cùng dữ liệu đó ở khách sạn đang mở thì thấy đủ");
    }

    /// <summary>
    /// Đối chiếu ba đường trên cùng một bộ dữ liệu: (1) khách quá hạn có hồ sơ của mọi đơn + dòng thiếu khách = số của NA-05; (2) khách và phòng của NA-31 = tổng các nhãn (phòng đang ở chưa nhập khách thì nhãn nhắc bằng việc riêng);
    /// (3) cả hai = đúng hồ sơ mà «Làm mới dữ liệu» lập ra, không thừa không thiếu, và làm mới xong thì không còn ai «cần làm mới», NA-31 đạt.
    /// </summary>
    [Fact]
    public async Task KhaiBao_DoiChieu_Na05_Na31_VaPhanLapHoSo()
    {
        var hall = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hội trường"), ("GuestNumber", 20), ("Order", 9), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _rig.Base.Execute("UPDATE \"Customer\" SET IsAnonymized = 1 WHERE Id = 4");
        var orders = new List<int>();
        var number = 0;
        foreach (var status in new[] { Booked, Checkin, Checkout, Cancel })
            foreach (var record in new int?[] { null, Incomplete, Ready, Exported, Declared, Error })
                foreach (var basis in new DateTime?[] { null, D.AddHours(9), D.AddHours(23).AddMinutes(20) })
                    foreach (var guests in new[] { 0, 1, 2 })
                    {
                        var (reservation, room) = Order($"BK-2026-{++number:00000}", status, D.AddHours(14), 2, typeId: number % 13 == 0 ? hall : 0, guests: guests, declared: false);
                        orders.Add(reservation);
                        if (number % 7 == 0)
                            _rig.SeedGuest(room, 4);                                                        // khách đã ẩn danh
                        if (number % 10 == 0 && guests > 0)
                            _rig.SeedGuest(room, 1, left: D.AddHours(20));                                  // cùng một khách hai dòng: đã ở rồi rời, gán lại
                        if (number % 4 == 0)
                            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET ActualCheckInTime = '{ReservationRig.Text(D.AddHours(15))}' WHERE Id = {room}");
                        if (number % 8 == 0)
                            _rig.SeedGuest(room, 3, left: D.AddHours(14.5));                                  // gỡ trước khi nhận phòng: chưa từng lưu trú
                        if (number % 16 == 0)
                            _rig.SeedGuest(room, 3);                                                        // … rồi gán lại
                        if (record is { } value && status is Checkin or Checkout)
                            Declaration(reservation, room, guests == 0 ? null : 1, value, guests == 0 ? null : number % 5 == 0 ? Us : Vn, basis, basis is null, ("IsObsolete", number % 11 == 0 ? 1 : 0),
                                ("IsPersonalDataCleared", number % 17 == 0 ? 1 : 0), ("NoIdDocument", number % 3 == 0 ? 1 : 0), ("MissingCodes", "THIEU_GIAY_TO"));
                    }

        var r = _rig.Request();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var declarations = new StayDeclarationRepository(r.Db, cache, r.Hotel);
        var settings = new StayDeclarationSettingRepository(r.Db, cache, r.Hotel);
        var context = new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Close, Now = AppClock.Now, BusinessDate = D };
        var overdue = await new DeclarationOverdueNightAuditCheck(declarations, settings, ReservationDetailFactory.Nationalities()).RunAsync(context, default);
        var missing = await DeclarationMissingRecords.CountAsync(declarations, AppClock.Now, D, default);

        var view = new StayDeclarationDueView(declarations, settings, ReservationDetailFactory.Nationalities());
        var rows = new List<StayDeclarationDueRow>();
        var now = ReservationActualTimeRules.ActualNow(AppClock.Now, D);
        foreach (var reservation in orders)
            rows.AddRange((await view.GetByReservationAsync(reservation, D)).Rows);

        rows.Count(x => x.HasRecord && x.Deadline < now).Should().Be(NumberOf(overdue)).And.BePositive();

        var expected = rows.Where(x => !x.HasRecord).GroupBy(x => x.ReservationRoomId).ToDictionary(x => x.Key, x => x.Count());
        expected.Values.Should().Contain([1, 2]);
        (missing.GuestCount, missing.GuestRoomCount).Should().Be((expected.Values.Sum(), expected.Count));
        var live = await LiveGuestRecordsAsync(r);
        var emptyRooms = await LivePlaceholdersInHouseAsync(r);
        var stays = await r.Db.Set<ReservationRoom>().AsNoTracking().Select(x => x.Id).ToListAsync();
        await new DeclarationRefresher(
            declarations, new StayDeclarationHistoryRepository(r.Db, cache, r.Hotel), new ReservationRoomRepository(r.Db, cache, r.Hotel), new ReservationRoomCustomerRepository(r.Db, cache, r.Hotel), new CustomerRepository(r.Db, cache, r.Hotel),
            ReservationDetailFactory.Nationalities(), settings, new TransactionExecutor(r.Db), new FakeDeclarationRowLock([], () => true), 1).RefreshAsync(stays, "TEST");
        var created = (await LiveGuestRecordsAsync(r)).Where(x => x.Value > live.GetValueOrDefault(x.Key)).ToDictionary(x => x.Key, x => x.Value - live.GetValueOrDefault(x.Key));
        expected.Should().BeEquivalentTo(created);
        missing.EmptyRoomCount.Should().Be((await LivePlaceholdersInHouseAsync(r)).Except(emptyRooms).Count()).And.BePositive();

        foreach (var reservation in orders)
            (await view.GetByReservationAsync(reservation, D)).Rows.Where(x => !x.HasRecord).Should().BeEmpty();
        (await new DeclarationMissingRecordNightAuditCheck(declarations).RunAsync(context, default)).Issues.Should().BeEmpty();
    }

    /// <summary>Phòng ĐANG Ở có hồ sơ «dòng thiếu khách» còn hiệu lực.</summary>
    private static Task<List<int>> LivePlaceholdersInHouseAsync(ReservationRequest r)
        => r.Db.Set<StayDeclaration>().AsNoTracking().Where(x => x.CustomerId == null && !x.IsObsolete && r.Db.Set<ReservationRoom>().Any(s => s.Id == x.ReservationRoomId && s.Status == EReservationRoomStatus.Checkin)).Select(x => x.ReservationRoomId).ToListAsync();

    /// <summary>NA-31 chạy trong lúc Đóng ngày: hai câu đọc dạng tập cho cả khách sạn, không tăng theo số phòng, không chạm họ tên / số giấy tờ của khách.</summary>
    [Fact]
    public async Task Na31_HaiCauDoc_KhongTangTheoSoPhong_KhongDocDuLieuCaNhan()
    {
        var (reservation, _) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, declared: false);
        for (var i = 0; i < 12; i++)
            Stay(reservation, i % 2 == 0 ? Checkin : Checkout, D.AddHours(14), 2, guests: i % 3, declared: false);
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        counter.Enabled = true;

        var result = await new DeclarationMissingRecordNightAuditCheck(new StayDeclarationRepository(r.Db, new MemoryCache(new MemoryCacheOptions()), r.Hotel))
            .RunAsync(new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Close, Now = AppClock.Now, BusinessDate = D }, default);

        result.Issues.Should().ContainSingle();
        var reads = counter.Commands.Where(x => x.Contains("\"StayDeclaration\"")).ToList();
        reads.Should().HaveCount(2).And.NotContain(x => x.Contains("FullName") || x.Contains("IdentificationCard"));
        counter.Commands.Should().HaveCount(2);
    }

    /// <summary>Số hồ sơ THEO KHÁCH còn hiệu lực của từng phòng-đơn.</summary>
    private static async Task<Dictionary<int, int>> LiveGuestRecordsAsync(ReservationRequest r)
        => await r.Db.Set<StayDeclaration>().AsNoTracking().Where(x => x.CustomerId != null && !x.IsObsolete).GroupBy(x => x.ReservationRoomId).ToDictionaryAsync(x => x.Key, x => x.Count());

    /// <summary>Hồ sơ còn sót của phòng đã hoàn tác nhận phòng / huỷ (chưa ai Làm mới để hết hiệu lực): khách không lưu trú nên không nêu, kể cả khi đơn còn phòng khác đang ở.</summary>
    [Theory]
    [InlineData(Booked)]
    [InlineData(Cancel)]
    public async Task KhaiBao_HoSoSotCuaPhongKhongLuuTru_KhongNeu(int status)
    {
        var (reservation, _) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2);
        var gone = Stay(reservation, status, D.AddDays(1).AddHours(14), 2);
        Declaration(reservation, gone, 1, Ready);

        (await DeclarationItemAsync(reservation)).Should().BeNull();
    }

    /// <summary>Phòng đã trả quá 31 ngày: nút «Làm mới dữ liệu» không phủ tới ⇒ không nhắc việc không làm được.</summary>
    [Fact]
    public async Task KhaiBao_PhongDaTraTuLau_ChiXetTrongKhoangCuaNutLamMoi()
    {
        var (inside, _) = Order("BK-2026-00001", Checkout, D.AddDays(-32).AddHours(14), 2, declared: false);
        var (outside, _) = Order("BK-2026-00002", Checkout, D.AddDays(-33).AddHours(14), 2, declared: false);

        (await DeclarationItemAsync(inside))!.GuestCount.Should().Be(1);
        (await DeclarationItemAsync(outside)).Should().BeNull();
    }

    /// <summary>Số đầu tiên trong câu của vướng.</summary>
    private static int NumberOf(NightAuditCheckResult result) => int.Parse(Regex.Match(result.Issues.Single().Message, @"\d+").Value, CultureInfo.InvariantCulture);

    [Fact]
    public async Task KhaiBao_SoTruyVan_KhongTangTheoSoPhong_DonChuaNhanPhongThiKhongDoc()
    {
        async Task<List<string>> CommandsAsync(int reservation)
        {
            var counter = new ReservationSqlCounter();
            var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
            counter.Enabled = true;
            (await detail.GetTodayWork(reservation)).Status.Should().BeTrue();
            return [.. counter.Commands];
        }

        async Task<int> CountAsync(string reference, int rooms)
        {
            var (reservation, _) = Order(reference, Checkin, D.AddHours(14), 2, declared: false);
            for (var i = 0; i < rooms; i++)
                Declaration(reservation, Stay(reservation, Checkin, D.AddHours(14), 2, declared: false), 1, Ready);
            return (await CommandsAsync(reservation)).Count;
        }

        var few = await CountAsync("BK-2026-00001", 1);
        (await CountAsync("BK-2026-00002", 12)).Should().Be(few);
        var (booked, _) = Order("BK-2026-00003", Booked, D.AddHours(14), 2);
        (await CommandsAsync(booked)).Should().NotContain(x => x.Contains("StayDeclaration"));
    }

    /// <summary>Lượt đọc của «Việc hôm nay» không được chạm họ tên / số giấy tờ của khách.</summary>
    [Fact]
    public async Task KhaiBao_KhongDocDuLieuCaNhan()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddHours(14), 2, declared: false);
        Declaration(reservation, room, 1, Ready);
        var counter = new ReservationSqlCounter();
        var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
        counter.Enabled = true;
        await detail.GetTodayWork(reservation);

        var reads = counter.Commands.Where(x => x.Contains("\"StayDeclaration\"")).ToList();
        reads.Should().NotBeEmpty();
        reads.Should().NotContain(x => x.Contains("FullName") || x.Contains("IdentificationCard"));
    }
}
