using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Danh sách đơn — hai việc đọc của đợt #130 (dev chốt 2026-12-10, chỉ THÊM trường / giá trị, không đổi hợp đồng cũ):
/// (1) dòng phụ «Phòng · Khách» của cột Lưu trú: <c>RoomCodes</c> (mã phòng đã gán, cùng phạm vi với <c>RoomCount</c>, sắp tự nhiên, cắt <see cref="ReservationListRooms.MaxCodes"/>) và
/// <c>UnassignedRoomCount</c> (phòng-đơn còn hiệu lực chưa gán) — đọc THEO LÔ, không N+1;
/// (2) lối tắt 6 «Chưa xếp hôm nay» (<see cref="EReservationShortcut.Unassigned"/>): Booked + chưa gán phòng + nhận trong NGÀY HỆ THỐNG, MỘT vị từ cho lọc và đếm.
/// Đột biến đã chạy (xem history / báo cáo của lượt): bỏ <c>Take(MaxCodes)</c> ⇒ <c>MaPhong_CatToiDa10…</c> + <c>Summarize_…</c> đỏ; bỏ sắp tự nhiên ⇒ cùng hai ca đỏ; đếm phòng-đơn Huỷ vào mã ⇒
/// <c>MaPhong_LoaiHuyNoShow…</c> đỏ; ngày lịch máy thay ngày hệ thống ở lối tắt 6 ⇒ <c>ChuaXep_…NgayHeThong</c> đỏ; bỏ điều kiện Booked ⇒ <c>ChuaXep_LocVaDemCungKetQua</c> đỏ.
/// </summary>
public sealed class ReservationList130Tests : IDisposable
{
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static ReservationSearchPagedCommand Query(params EReservationShortcut[] shortcuts)
        => new() { Shortcut = shortcuts.Length == 0 ? null : [.. shortcuts], PageSize = 100 };

    private int Room(string code) => _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, code);

    private void SetStatus(int reservation, int room, EReservationRoomStatus status)
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {(int)status} WHERE Id = {reservation}");
    }

    // ═════════════ (1) Mã phòng + số phòng chưa xếp ═════════════

    [Fact]
    public async Task MaPhong_CatToiDa10_SapTuNhien_SoPhongKhongDoi()
    {
        var codes = new[] { "P12", "P2", "P10", "P1", "P3", "P4", "P5", "P6", "P7", "P8", "P9", "P11" };
        var ids = codes.Select(Room).ToList();
        var (order, _) = _rig.SeedBooking("BK-2026-00001", roomId: ids[0]);
        foreach (var id in ids.Skip(1))
            _rig.SeedRoom(order, roomId: id);
        var r = _rig.Request();

        var page = await r.Service.SearchPagedAsync(Query());

        page.Status.Should().BeTrue(r.Errors + page.Message);
        var row = page.Data.Single();
        row.RoomCount.Should().Be(12, "số phòng của đơn không bị cắt");
        row.RoomCodes.Should().Equal("P1", "P2", "P3", "P4", "P5", "P6", "P7", "P8", "P9", "P10");
        row.RoomCodes!.Count.Should().Be(ReservationListRooms.MaxCodes, "cắt đúng 10 mã; P2 đứng trước P10 (thứ tự TỰ NHIÊN), P11 / P12 bị cắt");
        row.UnassignedRoomCount.Should().Be(0);
    }

    [Fact]
    public async Task MaPhong_LoaiHuyNoShow_KhongDemPhongChuaXepCuaPhongDonHuy_PhongChuaXepDemRieng()
    {
        var p5 = Room("P5");
        var p6 = Room("P6");
        var (order, _) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room102);                       // Booked, phòng 102
        _rig.SeedRoom(order, status: (int)EReservationRoomStatus.Checkin, roomId: _rig.Room101);         // Checkin, phòng 101
        _rig.SeedRoom(order, status: (int)EReservationRoomStatus.Cancel, roomId: p5);                    // Huỷ — không vào mã
        _rig.SeedRoom(order, status: (int)EReservationRoomStatus.NoShow, roomId: p6);                    // NoShow — không vào mã
        _rig.SeedRoom(order);                                                                            // Booked chưa xếp
        _rig.SeedRoom(order);                                                                            // Booked chưa xếp
        _rig.SeedRoom(order, status: (int)EReservationRoomStatus.Cancel);                                // Huỷ chưa xếp — KHÔNG tính vào «chưa xếp»
        var r = _rig.Request();

        var row = (await r.Service.SearchPagedAsync(Query())).Data.Single();

        row.RoomCount.Should().Be(4, "hai phòng đã xếp + hai chưa xếp; ba phòng của đơn Huỷ / NoShow không đếm");
        row.RoomCodes.Should().Equal("101", "102");
        row.UnassignedRoomCount.Should().Be(2, "chỉ phòng của đơn CÒN HIỆU LỰC chưa gán phòng");
    }

    [Fact]
    public async Task MaPhong_DonHuyHet_CungPhamViRoomCount_KhongCoPhongChuaXep()
    {
        var (order, first) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var second = _rig.SeedRoom(order);                         // chưa xếp
        SetStatus(order, first, EReservationRoomStatus.Cancel);
        SetStatus(order, second, EReservationRoomStatus.Cancel);
        var r = _rig.Request();

        var row = (await r.Service.SearchPagedAsync(Query())).Data.Single();

        row.RoomCount.Should().Be(2, "Huỷ hết ⇒ vẫn hiện quy mô đã đặt (decisions #94)");
        row.RoomCodes.Should().Equal("101");
        row.UnassignedRoomCount.Should().Be(0, "không còn phòng của đơn hiệu lực ⇒ không có «chưa xếp»; FE giữ dòng «N phòng · M khách» cho đơn Huỷ / NoShow");
    }

    [Fact]
    public async Task SapNgayDen_TangGiam_TheoGioNhanSomNhatCuaDon_TrungThiTheoId_KhongBamThiGiuThuTuCu()
    {
        var (late, _) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddDays(3).AddHours(14));
        var (early, _) = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddDays(5).AddHours(14));
        _rig.SeedRoom(early, checkIn: D.AddHours(14));   // phòng-đơn SỚM NHẤT quyết định vị trí của đơn, không phải phòng-đơn đầu tiên
        var (sameA, _) = _rig.SeedBooking("BK-2026-00003", checkIn: D.AddDays(1).AddHours(14));
        var (sameB, _) = _rig.SeedBooking("BK-2026-00004", checkIn: D.AddDays(1).AddHours(14));
        var r = _rig.Request();

        var ascending = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { SortBy = "arrival", SortType = "asc", PageSize = 100 });
        var descending = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { SortBy = "Arrival", SortType = "desc", PageSize = 100 });
        var unsorted = await r.Service.SearchPagedAsync(Query());

        ascending.Status.Should().BeTrue(r.Errors + ascending.Message);
        ascending.Data.Select(x => x.Id).Should().Equal(early, sameA, sameB, late);
        ascending.Data.Select(x => x.Arrival).Should().BeInAscendingOrder("thứ tự khớp đúng ngày đang hiện trên dòng");
        descending.Data.Select(x => x.Id).Should().Equal(late, sameA, sameB, early);
        unsorted.Data.Select(x => x.Id).Should().Equal(sameB, sameA, early, late);
    }

    [Fact]
    public async Task MaPhong_PhongCuaKhachSanKhac_KhongLoMaRaDanhSach()
    {
        var foreign = _rig.Base.SeedRoom(2, _rig.Zone, _rig.Floor, _rig.Type, "X999");     // phòng thuộc khách sạn 2
        var (order, _) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedRoom(order, roomId: foreign);                                              // phòng-đơn trỏ nhầm sang phòng khách sạn khác
        var r = _rig.Request();

        var row = (await r.Service.SearchPagedAsync(Query())).Data.Single();

        row.RoomCodes.Should().Equal(["101"], "mã phòng đọc trong phạm vi khách sạn đang làm việc — không lộ mã của khách sạn khác");
    }

    [Fact]
    public async Task MaPhong_DonChuaXepPhongNao_DanhSachRongKhongNull()
    {
        _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();

        var row = (await r.Service.SearchPagedAsync(Query())).Data.Single();

        row.RoomCodes.Should().NotBeNull().And.BeEmpty("lượt SearchPaged luôn điền (rỗng khi chưa phòng nào có mã) — FE phân biệt với API cũ không có trường");
        row.UnassignedRoomCount.Should().Be(1);
    }

    [Fact]
    public async Task MaPhong_KhongN1_SoLenhSqlKhongTangTheoSoDong()
    {
        void Seed(int index)
        {
            var (order, _) = _rig.SeedBooking($"BK-2026-{index:00000}", roomId: _rig.Room101);
            _rig.SeedRoom(order, roomId: _rig.Room102);
            _rig.SeedRoom(order);
        }

        for (var i = 1; i <= 2; i++)
            Seed(i);
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        (await r.Service.SearchPagedAsync(Query())).Status.Should().BeTrue(r.Errors);   // làm nóng bộ nhớ đệm khách sạn

        counter.Enabled = true;
        (await r.Service.SearchPagedAsync(Query())).Data.Should().HaveCount(2);
        var small = counter.Commands.Count;
        counter.Commands.Clear();
        for (var i = 3; i <= 42; i++)
            Seed(i);
        counter.Commands.Clear();
        var big = await r.Service.SearchPagedAsync(Query());

        big.Data.Should().HaveCount(42);
        big.Data.Should().OnlyContain(x => x.RoomCodes!.Count == 2 && x.UnassignedRoomCount == 1);
        counter.Commands.Count.Should().Be(small, "42 dòng không thêm lệnh SQL nào so với 2 (mã phòng của cả trang đọc MỘT lần)");
    }

    [Fact]
    public void Summarize_CatSapTuNhienRoiTheoIdPhongDon_PhongKhongConTrongBangBoQua()
    {
        ReservationRoom Rr(int id, int? roomId, EReservationRoomStatus status = EReservationRoomStatus.Booked) => new() { Id = id, RoomId = roomId, Status = status };
        var codeOf = Enumerable.Range(1, 14).ToDictionary(i => i, i => $"P{i}");
        codeOf[20] = "p3";   // cùng khoá tự nhiên với P3 ⇒ phân định theo Id phòng-đơn

        var many = Enumerable.Range(1, 14).Reverse().Select(i => Rr(100 + i, i)).ToList();
        ReservationListRooms.Summarize(many, codeOf).Codes.Should().Equal("P1", "P2", "P3", "P4", "P5", "P6", "P7", "P8", "P9", "P10");

        var tie = new[] { Rr(9, 3), Rr(4, 20) };
        ReservationListRooms.Summarize(tie, codeOf).Codes.Should().Equal("p3", "P3");

        var missing = new[] { Rr(1, 999), Rr(2, 1), Rr(3, null) };
        var (codes, unassigned) = ReservationListRooms.Summarize(missing, codeOf);
        codes.Should().Equal(new[] { "P1" }, "phòng không còn trong bảng bị bỏ qua");
        unassigned.Should().Be(1);

        var noLive = new[] { Rr(1, 1, EReservationRoomStatus.Cancel), Rr(2, null, EReservationRoomStatus.NoShow) };
        var summary = ReservationListRooms.Summarize(noLive, codeOf);
        summary.Codes.Should().Equal("P1");
        summary.Unassigned.Should().Be(0);

        string.CompareOrdinal(ReservationListRooms.NaturalKey("P2"), ReservationListRooms.NaturalKey("P10")).Should().BeNegative("P2 trước P10");
        ReservationListRooms.NaturalKey(null).Should().BeEmpty();
    }

    // ═════════════ (2) Lối tắt 6 «Chưa xếp hôm nay» ═════════════

    /// <summary>Gieo các đơn quanh định nghĩa (ngày hệ thống của rig = 21/11/2026, ngày lịch máy khác). Trả về Id theo tên.</summary>
    private Dictionary<string, int> SeedUnassignedOrders()
    {
        var ids = new Dictionary<string, int>();
        ids["match"] = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14)).Reservation;                                   // Booked, chưa xếp, nhận hôm nay ⇒ CÓ
        ids["assigned"] = _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room101, checkIn: D.AddHours(14)).Reservation;          // đã gán phòng ⇒ không
        ids["tomorrow"] = _rig.SeedBooking("BK-2026-00003", checkIn: D.AddDays(1).AddHours(14)).Reservation;                     // nhận ngày mai ⇒ không
        ids["yesterday"] = _rig.SeedBooking("BK-2026-00004", checkIn: D.AddDays(-1).AddHours(14)).Reservation;                   // nhận hôm qua ⇒ không
        var (checkin, checkinRoom) = _rig.SeedBooking("BK-2026-00005", checkIn: D.AddHours(14));                                 // Checkin (RoomId vẫn null do dữ liệu gieo) ⇒ không: chỉ Booked
        SetStatus(checkin, checkinRoom, EReservationRoomStatus.Checkin);
        ids["checkin"] = checkin;
        var (mixed, _) = _rig.SeedBooking("BK-2026-00006", roomId: _rig.Room102, checkIn: D.AddHours(14));                       // một phòng đã xếp + một chưa xếp ⇒ CÓ
        _rig.SeedRoom(mixed, checkIn: D.AddHours(14));
        ids["mixed"] = mixed;
        var (cancel, cancelRoom) = _rig.SeedBooking("BK-2026-00007", checkIn: D.AddHours(14));                                   // Huỷ ⇒ không
        SetStatus(cancel, cancelRoom, EReservationRoomStatus.Cancel);
        ids["cancel"] = cancel;
        ids["calendar"] = _rig.SeedBooking("BK-2026-00008", checkIn: DateTime.Today.AddHours(14)).Reservation;                   // nhận theo NGÀY LỊCH MÁY (≠ ngày hệ thống) ⇒ không
        _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2, checkIn: D.AddHours(14)); // khách sạn khác ⇒ không
        return ids;
    }

    [Fact]
    public async Task ChuaXep_LocVaDemCungKetQua_ChiBookedChuaGanNhanTrongNgayHeThong()
    {
        var ids = SeedUnassignedOrders();
        var r = _rig.Request();

        var rows = await r.Service.SearchPagedAsync(Query(EReservationShortcut.Unassigned));
        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand());

        rows.Status.Should().BeTrue(r.Errors + rows.Message);
        rows.Data.Select(x => x.Id).OrderBy(x => x).Should().Equal(new[] { ids["match"], ids["mixed"] }.OrderBy(x => x),
            "Booked + chưa gán phòng + nhận trong ngày hệ thống; đã gán, ngày khác, Checkin, Huỷ, ngày lịch máy, khách sạn khác đều không");
        var chip = chips.Data.Single(x => x.Status == EReservationShortcut.Unassigned);
        chip.Count.Should().Be(rows.Data.Count, "CÙNG một vị từ: số đếm = số dòng lọc");
        chips.Data.Select(x => x.Status).Should().Equal(
            new EReservationShortcut?[] { null, EReservationShortcut.ArrivalToday, EReservationShortcut.DepartureToday, EReservationShortcut.InHouse, EReservationShortcut.OverdueHold, EReservationShortcut.Owing, EReservationShortcut.Unassigned },
            "thứ tự chip: lối tắt mới đứng CUỐI, giữ nguyên 1–5");
        ((int)EReservationShortcut.Unassigned).Should().Be(6);
    }

    [Fact]
    public async Task ChuaXep_NgayHeThongChuKhongPhaiNgayLichMay()
    {
        var calendar = _rig.SeedBooking("BK-2026-00001", checkIn: DateTime.Today.AddHours(14)).Reservation;   // ngày lịch máy
        var system = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddHours(14)).Reservation;                  // ngày hệ thống 21/11/2026
        D.Date.Should().NotBe(DateTime.Today, "giàn test: ngày hệ thống phải khác ngày lịch máy để phép thử có nghĩa");
        var r = _rig.Request();

        (await r.Service.SearchPagedAsync(Query(EReservationShortcut.Unassigned))).Data.Select(x => x.Id).Should().Equal(system);
        (await r.Service.CountAsync(new ReservationSearchPagedCommand())).Data.Single(x => x.Status == EReservationShortcut.Unassigned).Count.Should().Be(1);
        _ = calendar;
    }

    [Fact]
    public async Task ChuaXep_HoacVoiLoiTatKhac_VaVoiBoLocKhac_DemKhongThuHepTheoChipDangBat()
    {
        var ids = SeedUnassignedOrders();
        var r = _rig.Request();

        async Task<int[]> Ids(ReservationSearchPagedCommand c) => [.. (await r.Service.SearchPagedAsync(c)).Data.Select(x => x.Id).OrderBy(x => x)];

        var either = await Ids(Query(EReservationShortcut.Unassigned, EReservationShortcut.InHouse));
        either.Should().Equal(new[] { ids["match"], ids["mixed"], ids["checkin"] }.OrderBy(x => x), "nhiều lối tắt = HOẶC");
        (await Ids(new ReservationSearchPagedCommand { Shortcut = [EReservationShortcut.Unassigned], Status = [EReservationRoomStatus.Checkin] })).Should().BeEmpty("VÀ với bộ lọc cột");
        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { Shortcut = [EReservationShortcut.Unassigned], Status = [EReservationRoomStatus.Booked] });
        chips.Data.Single(x => x.Status == EReservationShortcut.Unassigned).Count.Should().Be(2, "số chip tính trên tập đã lọc cột Trạng thái, không phụ thuộc chip đang bật");
        chips.Data[0].Count.Should().Be(6, "«Tất cả» = 6 đơn Booked của khách sạn (Checkin, Huỷ và đơn khách sạn khác không vào)");
    }

    [Fact]
    public void ChuaXep_BindTuChuoiDauPhay_Va_GiaTriEnumCu_GiuNguyen()
    {
        var command = JsonConvert.DeserializeObject<ReservationSearchPagedCommand>("{\"shortcut\":\"1,6\"}")!;
        command.Shortcut.Should().Equal(EReservationShortcut.ArrivalToday, EReservationShortcut.Unassigned);
        new[] { EReservationShortcut.ArrivalToday, EReservationShortcut.DepartureToday, EReservationShortcut.InHouse, EReservationShortcut.OverdueHold, EReservationShortcut.Owing }
            .Select(x => (int)x).Should().Equal(new[] { 1, 2, 3, 4, 5 }, "giá trị cũ giữ nguyên — chỉ THÊM ở cuối");
    }
}
