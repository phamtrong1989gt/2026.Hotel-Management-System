using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Trang DANH SÁCH đơn (F-06-01 M1) — dev chốt 2026-12-03: hàng chip Trạng thái có số (GET Count, UI-06-01-3), cột thêm của dòng đơn (Nguồn đặt phòng, Phòng · Khách, Tiền phòng dự kiến, Số dư Folio — R-06-01-9)
/// đọc theo LÔ cho cả trang (không N+1), cùng hai việc nhỏ cho hộp chi tiết (GetRoomCounts tách Huỷ / Không đến, GetRoomGuests trả sức chứa). Folio THẬT trên cùng SQLite (lessons #3).
/// Đột biến đã chạy trên BẢN SAO ngoài git (xem history.md dòng của lượt): Count giữ trạng thái của lệnh ⇒ <c>Count_DemTheoTungTrangThai…</c> đỏ; đếm mọi phòng-đơn thay vì phòng-đơn còn hiệu lực ⇒
/// <c>CotThem_…</c> đỏ; số dư đọc từng đơn (GetOrderBalanceAsync trong vòng lặp) ⇒ <c>KhongN1…</c> đỏ.
/// </summary>
public sealed class ReservationListTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Đơn một phòng-đơn (nhận hôm nay, 2 đêm) rồi đặt trạng thái của đơn và phòng-đơn.</summary>
    private int Order(string reference, EReservationRoomStatus status, int partnerId = 0)
    {
        var (reservation, room) = _rig.SeedBooking(reference, partnerId: partnerId);
        if (status != EReservationRoomStatus.Booked)
        {
            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status} WHERE Id = {room}");
            _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {(int)status} WHERE Id = {reservation}");
        }

        return reservation;
    }

    private int SecondPartner()
        => _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", _rig.Group), ("Code", "OTA"), ("Name", "Đại lý OTA"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private void Guests(int room, int adults, int children)
        => _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Adults = {adults}, Childrens = {children} WHERE Id = {room}");

    private static ReservationSearchPagedCommand Query(int? partnerId = null, EReservationRoomStatus? status = null, string? keyword = null, int pageSize = 50)
        => new() { PartnerId = partnerId is { } p ? [p] : null, Status = status is { } s ? [s] : null, Keyword = keyword, PageSize = pageSize };

    // ═════════════ Lối tắt nghiệp vụ (GET Count — decisions #94.2) ═════════════

    /// <summary>Gieo sáu đơn phủ năm lối tắt (ngày hệ thống của rig = <see cref="ReservationRig.Today"/>). Trả về Id theo tên.</summary>
    private Dictionary<string, int> SeedShortcutOrders()
    {
        var ids = new Dictionary<string, int>();
        var (a, _) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);                       // Đến hôm nay
        ids["arrival"] = a;
        var (b, bRoom) = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddDays(-2).AddHours(14), days: 2);       // Đi hôm nay + Đang ở
        SetStatus(b, bRoom, EReservationRoomStatus.Checkin);
        ids["departure"] = b;
        var (c, cRoom) = _rig.SeedBooking("BK-2026-00003", checkIn: D.AddDays(-1).AddHours(14), days: 3);       // Đang ở
        SetStatus(c, cRoom, EReservationRoomStatus.Checkin);
        ids["inHouse"] = c;
        var (d, _) = _rig.SeedBooking("BK-2026-00004", hold: true, checkIn: D.AddDays(5).AddHours(14), days: 1); // Tạm giữ quá hạn
        // ĐỔI 2026-12-04 theo dev (decisions #102 mục 5): «quá hạn tạm giữ» so GIỜ NGHIỆP VỤ (ngày hệ thống D) — hạn D 10:00 đã qua; hạn theo ngày ĐỒNG HỒ (sau D) thì chưa.
        _rig.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '{ReservationRig.Text(D.AddHours(10))}' WHERE Id = {d}");
        ids["hold"] = d;
        var (e, eRoom) = _rig.SeedBooking("BK-2026-00005", checkIn: D.AddDays(3).AddHours(14), days: 1);        // Còn nợ: đã ghi phí 500.000, chưa thu (Tổng theo Transaction > 0)
        _rig.SeedTransaction(e, eRoom, eRoom, 500_000, "ROOM_DAY");
        ids["owing"] = e;
        var (f, fRoom) = _rig.SeedBooking("BK-2026-00006", checkIn: D.AddDays(-3).AddHours(14), days: 1);       // Đã trả, đã cân — không lối tắt nào
        SetStatus(f, fRoom, EReservationRoomStatus.Checkout);
        _rig.SeedTransaction(f, fRoom, fRoom, 300_000, "ROOM_DAY");
        _rig.SeedTransaction(f, null, null, -300_000, nature: 1, paymentKind: 0);
        ids["none"] = f;
        _rig.SeedBooking("BK-2026-00007", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2, checkIn: D.AddHours(14));   // khách sạn khác
        return ids;
    }

    private void SetStatus(int reservation, int room, EReservationRoomStatus status)
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {(int)status} WHERE Id = {reservation}");
    }

    [Fact]
    public async Task LoiTat_DemTheoNgayHeThong_TatCaDau_MotDonNhieuLoiTat_KhachSanKhacKhongTinh()
    {
        SeedShortcutOrders();
        var r = _rig.Request();

        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { Shortcut = [EReservationShortcut.InHouse] });

        chips.Status.Should().BeTrue(r.Errors + chips.Message);
        chips.Data.Select(x => ((int?)x.Status, x.Count)).Should().Equal(
            new (int?, int)[] { (null, 6), (1, 1), (2, 1), (3, 2), (4, 1), (5, 1), (6, 1) },
            "«Tất cả» = 6 đơn của khách sạn; Đến 1 · Đi 1 · Đang ở 2 (đơn đi hôm nay cũng đang ở) · Tạm giữ quá hạn 1 · Còn nợ 1 · Chưa xếp hôm nay 1 (đơn đến hôm nay, chưa gán phòng); lối tắt đang bật KHÔNG thu hẹp số");

        var onlyCheckin = await r.Service.CountAsync(new ReservationSearchPagedCommand { Status = [EReservationRoomStatus.Checkin] });
        onlyCheckin.Data.Select(x => x.Count).Should().Equal(new[] { 2, 0, 1, 2, 0, 0, 0 }, "lọc Trạng thái ở cột (bộ tìm lõi) áp vào số lối tắt");
    }

    [Fact]
    public async Task LoiTat_LocDanhSach_HoacGiuaCacLoiTat_VaVoiBoLocKhac()
    {
        var ids = SeedShortcutOrders();
        var r = _rig.Request();

        async Task<int[]> Ids(params EReservationShortcut[] s) => [.. (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Shortcut = [.. s], PageSize = 50 })).Data.Select(x => x.Id).OrderBy(x => x)];

        (await Ids(EReservationShortcut.ArrivalToday)).Should().Equal(ids["arrival"]);
        (await Ids(EReservationShortcut.DepartureToday)).Should().Equal(ids["departure"]);
        (await Ids(EReservationShortcut.InHouse)).Should().Equal(ids["departure"], ids["inHouse"]);
        (await Ids(EReservationShortcut.OverdueHold)).Should().Equal(ids["hold"]);
        (await Ids(EReservationShortcut.Owing)).Should().Equal(new[] { ids["owing"] }, "CÙNG định nghĩa cột «Tổng» (theo Transaction) > 0; đơn đã cân (300.000 − 300.000) không");
        (await Ids(EReservationShortcut.ArrivalToday, EReservationShortcut.Owing)).Should().Equal(new[] { ids["arrival"], ids["owing"] }, "nhiều lối tắt = HOẶC");
        var row = (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Shortcut = [EReservationShortcut.ArrivalToday, EReservationShortcut.DepartureToday] })).Data;
        row.Single(x => x.Id == ids["arrival"]).Should().Match<App.Modules.PMS.Application.DTO.ReservationDTO>(x => x.IsArrivalToday && !x.IsDepartureToday, "dấu «Đến hôm nay» dưới mã");
        row.Single(x => x.Id == ids["departure"]).Should().Match<App.Modules.PMS.Application.DTO.ReservationDTO>(x => x.IsDepartureToday && !x.IsArrivalToday);
    }

    [Fact]
    public async Task Count_KhoangNgaySai_TuChoiCungThongDiepVoiDanhSach_KhongDem()
    {
        Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var r = _rig.Request();

        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { ArrivalFrom = new DateOnly(2026, 11, 1) });

        chips.Status.Should().BeFalse();
        chips.Message.Should().Be(ReservationRules.MsgRangeIncomplete);
        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { ArrivalFrom = new DateOnly(2026, 11, 1) })).Message.Should().Be(chips.Message);
    }

    [Fact]
    public async Task LoiTat_SoLenhSqlKhongTangTheoSoDon()
    {
        var other = SecondPartner();
        for (var i = 1; i <= 2; i++)
            Order($"BK-2026-{i:00000}", EReservationRoomStatus.Booked, other);
        for (var i = 3; i <= 32; i++)
            Order($"BK-2026-{i:00000}", (EReservationRoomStatus)(i % 5));
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        (await r.Service.CountAsync(Query(other))).Status.Should().BeTrue(r.Errors);   // làm nóng bộ nhớ đệm khách sạn

        counter.Enabled = true;
        (await r.Service.CountAsync(Query(other))).Data[0].Count.Should().Be(2);
        var small = counter.Commands.Count;
        counter.Commands.Clear();
        (await r.Service.CountAsync(Query(_rig.Partner))).Data[0].Count.Should().Be(30);

        counter.Commands.Should().HaveCount(small, "đếm 30 đơn không thêm lệnh SQL nào so với 2 (tổng + cờ lối tắt gom ở CSDL)");
    }

    // ═════════════ Bộ tìm CHUẨN của lõi: ô lọc cột + tra cứu nâng cao (decisions #94.1) ═════════════

    [Fact]
    public async Task BoTimLoi_XinTruongLoc_TraDungDanhSachTruongCotCuaDon_KhongTruongTraiBang()
    {
        Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var r = _rig.Request();
        var command = new ReservationSearchPagedCommand { FilterMeta = true };

        (await r.Service.SearchPagedAsync(command)).Status.Should().BeTrue(r.Errors);

        var state = command.SearchState();
        state.Applied.Should().BeTrue("đi qua SearchBuilder của lõi ⇒ tầng web điền searchFilter và nhận bộ lọc nâng cao");
        state.Fields!.Select(x => x.Name).Should().Equal(
            "bookingReference", "ordererFullName", "ordererPhone", "ordererEmail", "onlineCode", "status", "partnerId", "partnerGroupId", "bookingStatusId", "rentalType", "isVisitors", "isHold",
            "createdUser", "createdDate");
        state.Fields!.Single(x => x.Name == "isVisitors").Type.Should().Be("bool");
        state.Fields!.Single(x => x.Name == "createdDate").Type.Should().Be("date");
        state.Fields!.Single(x => x.Name == "rentalType").Options!.Select(o => o.Value).Should().Equal(0L, 1L);

        var count = new ReservationSearchPagedCommand { FilterMeta = true };
        (await r.Service.CountAsync(count)).Status.Should().BeTrue();
        count.SearchState().Applied.Should().BeTrue("Count dùng CHUNG bộ tìm — bộ lọc nâng cao áp được cho hàng chip");
    }

    [Fact]
    public async Task BoTimLoi_DieuKienNangCao_ApDung_SaiTruongThiTuChoi()
    {
        var group = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        Order("BK-2026-00002", EReservationRoomStatus.Booked);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET IsVisitors = 1 WHERE Id = {group}");
        var r = _rig.Request();

        var ok = new ReservationSearchPagedCommand { Filter = "{\"op\":\"and\",\"items\":[{\"field\":\"isVisitors\",\"operator\":\"eq\",\"value\":true}]}" };
        (await r.Service.SearchPagedAsync(ok)).Data.Select(x => x.Id).Should().Equal(group);
        ok.SearchState().Error.Should().BeNull();

        var bad = new ReservationSearchPagedCommand { Filter = "{\"op\":\"and\",\"items\":[{\"field\":\"keyword\",\"operator\":\"contains\",\"value\":\"x\"}]}" };
        (await r.Service.SearchPagedAsync(bad)).Data.Should().BeEmpty("trường không công bố ⇒ điều kiện luôn sai");
        bad.SearchState().Error.Should().NotBeNullOrEmpty("tầng web thay kết quả bằng lỗi — không trả dữ liệu chưa lọc");
    }

    [Fact]
    public async Task BoTimLoi_OLocCot_MaNguoiDatKhongDauDienThoaiTheoDaySoDoan_GiuNguyenLenh()
    {
        var a = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var b = Order("BK-2026-00002", EReservationRoomStatus.Booked);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'Nguyễn Văn Hà', OrdererPhone = '0903.111.222', IsVisitors = 1 WHERE Id = {a}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'Trần Thị B', OrdererPhone = '0988777666' WHERE Id = {b}");
        var r = _rig.Request();

        async Task<int[]> Ids(ReservationSearchPagedCommand c) => [.. (await r.Service.SearchPagedAsync(c)).Data.Select(x => x.Id)];

        (await Ids(new() { BookingReference = "00002" })).Should().Equal(b);
        (await Ids(new() { OrdererFullName = " Văn Hà " })).Should().Equal(new[] { a }, "chứa chuỗi qua AccentInsensitiveFilter của lõi (bỏ dấu ở SQL Server; SQLite của test chỉ kiểm khớp chứa — R-06-01-6)");
        (await Ids(new() { OrdererPhone = "0903 111" })).Should().Equal(new[] { a }, "≥ 2 chữ số ⇒ so dãy chữ số với số đã bỏ dấu chấm");
        (await Ids(new() { IsVisitors = true })).Should().Equal(a);
        (await Ids(new() { IsVisitors = false })).Should().Equal(b);
        var command = new ReservationSearchPagedCommand { OrdererFullName = " nguyen ", OrdererPhone = "0903" };
        await r.Service.SearchPagedAsync(command);
        (command.OrdererFullName, command.OrdererPhone).Should().Be((" nguyen ", "0903"), "lệnh trả về nguyên vẹn sau khi dựng điều kiện (bộ xuất đọc lại cùng lệnh)");
    }

    // ═════════════ Xuất Excel danh sách (decisions #94.2 mục E) ═════════════

    [Fact]
    public async Task Xuat_CuaDocNhanCoTrangCuaBoXuat_LuoiVanTuChoi_TuChoiDongChon_KhongCotDuLieuCaNhan()
    {
        Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var r = _rig.Request();

        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { PageSize = 1000 })).Status.Should().BeFalse("lưới chỉ nhận 20 / 50 / 100 (R-06-01-3)");
        var page = await r.Service.ExportReader.SearchPagedAsync(new ReservationSearchPagedCommand { PageSize = 1000, PageIndex = 1 });
        page.Status.Should().BeTrue(r.Errors + page.Message);
        page.Data.Single().StatusName.Should().Be("Booked", "tên trạng thái cho tệp xuất");

        var controller = new App.Modules.PMS.Controllers.ReservationController(r.Service);
        var refused = await controller.Export(new PTCore.Domain.Core.ExportRequest<ReservationSearchPagedCommand> { SelectedIds = [1] }, null!, CancellationToken.None);
        refused.Should().BeOfType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>("danh sách đơn chỉ xuất theo bộ lọc");

        var config = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Export", "ReservationList", "export.json")));
        var properties = config.RootElement.GetProperty("Columns").EnumerateArray().Select(c => c.GetProperty("PropertyName").GetString()).ToList();
        properties.Should().Contain(["BookingReference", "CreatedDate", "StatusName", "ServiceAmount", "PaidAmount", "TotalAmount"]);
        properties.Should().NotContain(["RemainingAmount", "ReceivableAmount", "RoomAmount"], "cùng 3 cột tiền với lưới (tiền phòng dự kiến bỏ theo dev 2026-12-04)");
        properties.Should().NotContain(["OrdererPhone", "OrdererEmail", "IdentificationCard", "Id"], "tệp xuất không mang điện thoại / email / số giấy tờ");
        properties.Should().OnlyContain(p => typeof(App.Modules.PMS.Application.DTO.ReservationDTO).GetProperty(p!) != null, "mọi cột là thuộc tính của DTO danh sách");
    }

    // ═════════════ Cột thêm của dòng đơn ═════════════

    [Fact]
    public async Task CotThem_PhongKhach_TienPhongDuKien_SoDuFolio_NguonDat_NhomDoiTac_KhopHopChiTiet()
    {
        var source = _rig.Base.SeedRaw("BookingStatus", ("HotelId", 1), ("Code", "WEB"), ("Name", "Website"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

        // Đơn A: hai phòng-đơn theo ngày còn hiệu lực + một phòng-đơn Huỷ (không đếm, giá không cộng) + giao dịch Folio (kể cả trang 100).
        var (a, a1) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET BookingStatusId = {source} WHERE Id = {a}");
        Guests(a1, 2, 1);
        var a2 = _rig.SeedRoom(a, status: 3, checkIn: D.AddHours(14), days: 2);
        Guests(a2, 1, 0);
        var a3 = _rig.SeedRoom(a, status: 2, checkIn: D.AddHours(14), days: 2);
        Guests(a3, 3, 2);
        for (var n = 0; n < 2; n++)
        {
            _rig.SeedPrice(a1, D.AddDays(n), 500_000);
            _rig.SeedPrice(a2, D.AddDays(n), 300_000, status: 3);
            _rig.SeedPrice(a3, D.AddDays(n), 700_000, status: 2);
        }

        _rig.SeedPrice(a1, D.AddDays(5), 999_000, effective: false);   // đêm đã cắt — không tính
        _rig.SeedTransaction(a, a1, a1, 1_600_000, "ROOM_DAY");
        _rig.SeedTransaction(a, null, null, -500_000, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(a, a2, a2, 50_000, page: 100);

        // Đơn B: Huỷ hết ⇒ vẫn hiện quy mô đã đặt (2 phòng · 4 khách), tiền phòng dự kiến 0.
        var (b, b1) = _rig.SeedBooking("BK-2026-00002");
        Guests(b1, 1, 1);
        var b2 = _rig.SeedRoom(b, status: 2);
        Guests(b2, 1, 1);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE Id = {b1}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 2 WHERE Id = {b}");
        _rig.SeedPrice(b1, D, 400_000, status: 2);

        // Đơn C: một phòng-đơn theo giờ + một theo ngày ⇒ cờ giờ, tiền phòng chỉ phòng theo ngày; không giao dịch ⇒ số dư 0.
        var (c, c1) = _rig.SeedBooking("BK-2026-00003", days: 1);
        _rig.SeedPrice(c1, D, 450_000);
        _rig.SeedRoom(c, checkIn: D.AddHours(9), days: 0, rental: 1);

        var r = _rig.Request();
        var page = await r.Service.SearchPagedAsync(Query());

        page.Status.Should().BeTrue(r.Errors + page.Message);
        var rowA = page.Data.Single(x => x.Id == a);
        rowA.RoomCount.Should().Be(2, "phòng của đơn Huỷ không còn hiệu lực");
        rowA.GuestCount.Should().Be(4, "người lớn + trẻ em của hai phòng của đơn còn hiệu lực (2+1 và 1+0)");
        rowA.FolioBalance.Should().Be(1_150_000, "tổng Total MỌI giao dịch kể cả trang 100 (VW-06)");
        rowA.BookingStatusName.Should().Be("Website");
        rowA.PartnerGroupName.Should().Be("Khách lẻ");

        var money = (await ReservationDetailFactory.Detail(r).GetMoneySummary(a)).Data;
        rowA.FolioBalance.Should().Be(money.Balance, "cùng số dư của hộp chi tiết (B3)");

        var rowB = page.Data.Single(x => x.Id == b);
        (rowB.RoomCount, rowB.GuestCount, rowB.FolioBalance, rowB.BookingStatusName).Should().Be((2, 4, 0m, (string?)null));

        var rowC = page.Data.Single(x => x.Id == c);
        (rowC.RoomCount, rowC.FolioBalance).Should().Be((2, 0m));
    }

    [Fact]
    public async Task CotThem_KhongN1_SoLenhSqlKhongTangTheoSoDong()
    {
        var source = _rig.Base.SeedRaw("BookingStatus", ("HotelId", 1), ("Code", "WEB"), ("Name", "Website"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var other = SecondPartner();
        void Seed(int index, int partner)
        {
            var (order, first) = _rig.SeedBooking($"BK-2026-{index:00000}", partnerId: partner, checkIn: D.AddHours(14), days: 2);
            _rig.Base.Execute($"UPDATE \"Reservation\" SET BookingStatusId = {source} WHERE Id = {order}");
            var second = _rig.SeedRoom(order, checkIn: D.AddHours(14), days: 2);
            foreach (var room in new[] { first, second })
            {
                _rig.SeedPrice(room, D, 500_000);
                _rig.SeedPrice(room, D.AddDays(1), 500_000);
                _rig.SeedTransaction(order, room, room, 500_000, "ROOM_DAY");
            }
        }

        for (var i = 1; i <= 2; i++)
            Seed(i, other);
        for (var i = 3; i <= 42; i++)
            Seed(i, _rig.Partner);
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        (await r.Service.SearchPagedAsync(Query(other))).Status.Should().BeTrue(r.Errors);   // làm nóng bộ nhớ đệm khách sạn

        counter.Enabled = true;
        (await r.Service.SearchPagedAsync(Query(other))).Data.Should().HaveCount(2);
        var smallCount = counter.Commands.Count;
        counter.Commands.Clear();
        var big = await r.Service.SearchPagedAsync(Query(_rig.Partner));

        big.Data.Should().HaveCount(40);
        big.Data.Should().OnlyContain(x => x.RoomCount == 2 && x.GuestCount == 2 && x.ServiceAmount == 1_000_000 && x.FolioBalance == 1_000_000 && x.BookingStatusName == "Website");
        counter.Commands.Count.Should().Be(smallCount, "40 dòng không thêm lệnh SQL nào so với 2 (nguồn đặt phòng, phòng của đơn, giá, VW-06 đọc theo lô)");
    }

    [Fact]
    public async Task VW06_GetOrderBalances_BangGetOrderBalance_TungDon_DonKhongGiaoDichLa0_KhachSanKhacKhongLo()
    {
        var (a, a1) = _rig.SeedBooking("BK-2026-00001");
        var (b, _) = _rig.SeedBooking("BK-2026-00002");
        var (theirs, theirRoom) = _rig.SeedBooking("BK-2026-00003", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        _rig.SeedTransaction(a, a1, a1, 800_000, "ROOM_DAY");
        _rig.SeedTransaction(a, null, null, -300_000, nature: 1, paymentKind: 1);
        _rig.SeedTransaction(theirs, theirRoom, theirRoom, 900_000, hotelId: 2);
        var r = _rig.Request();

        var balances = await r.BalanceView.GetOrderBalancesAsync([a, b, theirs]);

        balances[a].Should().Be((await r.BalanceView.GetOrderBalanceAsync(a))!.Balance).And.Be(500_000);
        balances[b].Should().Be(0, "đơn chưa có giao dịch");
        balances[theirs].Should().Be(0, "giao dịch của khách sạn khác không đọc được");
        (await r.BalanceView.GetOrderBalancesAsync([])).Should().BeEmpty();
    }

    // ═════════════ Hai việc nhỏ cho hộp chi tiết (2026-12-03) ═════════════

    [Fact]
    public async Task GetRoomCounts_TachHuyVaKhongDen_GiuTongCu()
    {
        var (order, _) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedRoom(order, status: 2);
        _rig.SeedRoom(order, status: 2);
        _rig.SeedRoom(order, status: 0);
        var r = _rig.Request();

        var counts = await r.Service.GetRoomCounts(new ReservationRoomSearchCommand { ReservationId = order });

        counts.Status.Should().BeTrue(r.Errors + counts.Message);
        (counts.Data.Booked, counts.Data.Cancel, counts.Data.NoShow, counts.Data.CancelOrNoShow, counts.Data.Total).Should().Be((1, 2, 1, 3, 4));
    }

    [Fact]
    public async Task GetRoomGuests_TraSucChuaLoaiPhong()
    {
        _rig.Base.Execute($"UPDATE \"RoomType\" SET GuestNumber = 3 WHERE Id = {_rig.Type}");
        var (_, room) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();

        var guests = await r.Service.GetRoomGuests(room);

        guests.Status.Should().BeTrue(r.Errors + guests.Message);
        guests.Data.Capacity.Should().Be(3);
        guests.Data.CapacityWarning.Should().BeNull("1 người lớn chưa vượt sức chứa 3");
    }

    // ═════════════ Tiền dịch vụ + ô lọc «Hôm nay» (dev 2026-12-04, decisions #94.3) ═════════════


    [Fact]
    public async Task OLocHomNay_DenHomNay_DiHomNay_TheoNgayHeThong_VaVoiBoLocKhac()
    {
        var ids = SeedShortcutOrders();
        var r = _rig.Request();

        async Task<int[]> Ids(int? kind, EReservationRoomStatus? status = null)
            => [.. (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { TodayKind = kind, Status = status is { } st ? [st] : null })).Data.Select(x => x.Id).OrderBy(x => x)];

        (await Ids(1)).Should().Equal(ids["arrival"]);
        (await Ids(2)).Should().Equal(ids["departure"]);
        (await Ids(2, EReservationRoomStatus.Booked)).Should().BeEmpty("VÀ với trạng thái ở cột");
        (await Ids(9)).Should().HaveCount(6, "mã lạ ⇒ không lọc");
        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { TodayKind = 1 });
        chips.Data[0].Count.Should().Be(1, "ô lọc «Hôm nay» là bộ lọc thường ⇒ áp vào số lối tắt");
    }



    [Fact]
    public async Task OLocNguoiDat_KhopTenHoacDienThoai()
    {
        var a = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var b = Order("BK-2026-00002", EReservationRoomStatus.Booked);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'Lê Văn C', OrdererPhone = '0903.111.222' WHERE Id = {a}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'Trần Thị D', OrdererPhone = '0988777666' WHERE Id = {b}");
        var r = _rig.Request();

        async Task<int[]> Ids(string text) => [.. (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { OrdererFullName = text })).Data.Select(x => x.Id)];

        (await Ids("Văn C")).Should().Equal(a);
        (await Ids("0903 111")).Should().Equal(new[] { a }, "ô Người đặt khớp cả SĐT (dãy chữ số) — SĐT là dòng phụ của cột");
        (await Ids("777666")).Should().Equal(b);
    }

    // ═════════════ Khối tiền theo bảng Transaction (dev 2026-12-04, decisions #94.6) ═════════════

    [Fact]
    public async Task KhoiTien_TheoTransaction_DichVu_DaThuGiuDau_Tong_BangSoDuFolio_TienPhongDuKienKhongThamGia()
    {
        var (a, aRoom) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);
        _rig.SeedPrice(aRoom, D, 500_000);
        _rig.SeedPrice(aRoom, D.AddDays(1), 500_000);                                         // tiền phòng dự kiến 1.000.000 — chỉ tham khảo
        _rig.SeedTransaction(a, aRoom, aRoom, 500_000, "ROOM_DAY");                           // tiền phòng đã ghi
        _rig.SeedTransaction(a, aRoom, aRoom, 200_000, "MINIBAR");                            // dịch vụ
        _rig.SeedTransaction(a, aRoom, aRoom, 100_000, "CANCEL_FEE");                         // phí huỷ
        _rig.SeedTransaction(a, aRoom, aRoom, -50_000);                                       // giảm giá / điều chỉnh
        _rig.SeedTransaction(a, null, null, -300_000, nature: 1, paymentKind: 1);            // đặt cọc (âm)
        _rig.SeedTransaction(a, null, null, -400_000, nature: 1, paymentKind: 0);            // thanh toán (âm)
        _rig.SeedTransaction(a, null, null, 100_000, nature: 1, paymentKind: 2);             // hoàn tiền (dương)
        _rig.SeedTransaction(a, null, null, -200_000, nature: 1, paymentKind: 3);            // công nợ đối tác (âm)
        var (b, bRoom) = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddHours(14), days: 1);
        _rig.SeedPrice(bRoom, D, 400_000);
        _rig.SeedTransaction(b, null, null, -1_000_000, nature: 1, paymentKind: 1);          // cọc chưa ghi phí ⇒ khách đang dư
        var (c, cRoom) = _rig.SeedBooking("BK-2026-00003", checkIn: D.AddHours(14), days: 1);
        _rig.SeedPrice(cRoom, D, 300_000);                                                    // chưa ghi gì vào Folio
        var r = _rig.Request();

        var rows = (await r.Service.SearchPagedAsync(Query())).Data;

        var rowA = rows.Single(x => x.Id == a);
        (rowA.ServiceAmount, rowA.RoomPostedAmount).Should().Be((750_000m, 500_000m), "mọi giao dịch phí: 500.000 + 200.000 + 100.000 − 50.000; gồm tiền phòng đã ghi 500.000");
        (rowA.PaidAmount, rowA.DepositAmount, rowA.ReceivableAmount).Should().Be((-800_000m, -300_000m, -200_000m), "giữ dấu sổ: −300.000 − 400.000 + 100.000 − 200.000");
        rowA.TotalAmount.Should().Be(-50_000, "Tổng = dịch vụ + đã thu (KHÔNG dùng tiền phòng dự kiến)");
        rowA.TotalAmount.Should().Be((await r.BalanceView.GetOrderBalanceAsync(a))!.Balance, "khớp số dư Folio toàn đơn VW-06");
        var rowB = rows.Single(x => x.Id == b);
        (rowB.ServiceAmount, rowB.PaidAmount, rowB.TotalAmount).Should().Be((0m, -1_000_000m, -1_000_000m), "khách đang dư");
        var rowC = rows.Single(x => x.Id == c);
        (rowC.ServiceAmount, rowC.PaidAmount, rowC.TotalAmount).Should().Be((0m, 0m, 0m), "đơn chưa ghi gì ⇒ 0 / 0 / 0 dù còn tiền phòng dự kiến");
    }

    [Fact]
    public async Task KhoiTien_GiaoDichHuy_TrangHuy_BiLoai()
    {
        var (a, aRoom) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedTransaction(a, aRoom, aRoom, 200_000, "MINIBAR");
        _rig.SeedTransaction(a, aRoom, aRoom, 999_000, "LAUNDRY", page: 100);              // phí đã huỷ
        _rig.SeedTransaction(a, null, null, -888_000, nature: 1, paymentKind: 0, page: 100); // thu đã huỷ
        var r = _rig.Request();

        var row = (await r.Service.SearchPagedAsync(Query())).Data.Single();
        var money = (await r.BalanceView.GetListMoneyAsync([a]))[a];

        (row.ServiceAmount, row.PaidAmount, row.TotalAmount).Should().Be((200_000m, 0m, 200_000m));
        money.Should().Be(new App.Modules.PMS.Application.FolioListMoney(200_000, 0, 0, 0, 0));
    }

    [Fact]
    public async Task LoiTatConNo_BangTongDuong_TheoTransaction_KhopTungDong()
    {
        var (a, aRoom) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 2);   // đã ghi phí 500.000, chưa thu ⇒ còn nợ
        _rig.SeedTransaction(a, aRoom, aRoom, 500_000, "ROOM_DAY");
        var (b, bRoom) = _rig.SeedBooking("BK-2026-00002", checkIn: D.AddHours(14), days: 1);   // thu đủ ⇒ không
        _rig.SeedTransaction(b, bRoom, bRoom, 400_000, "ROOM_DAY");
        _rig.SeedTransaction(b, null, null, -400_000, nature: 1, paymentKind: 0);
        var (c, cRoom) = _rig.SeedBooking("BK-2026-00003", checkIn: D.AddHours(14), days: 1);   // chưa ghi gì, còn tiền phòng dự kiến ⇒ KHÔNG còn nợ (theo Transaction)
        _rig.SeedPrice(cRoom, D, 300_000);
        var (d, _) = _rig.SeedBooking("BK-2026-00004");                                          // cọc trước ⇒ đang dư ⇒ không
        _rig.SeedTransaction(d, null, null, -100_000, nature: 1, paymentKind: 1);
        var r = _rig.Request();

        var rows = (await r.Service.SearchPagedAsync(Query())).Data;
        var owing = (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Shortcut = [EReservationShortcut.Owing] })).Data.Select(x => x.Id).OrderBy(x => x);
        var chips = await r.Service.CountAsync(Query());

        owing.Should().Equal(rows.Where(x => x.TotalAmount > 0).Select(x => x.Id).OrderBy(x => x), "chip «Còn nợ» = các dòng có «Tổng» > 0");
        owing.Should().Equal(a);
        chips.Data.Single(x => x.Status == EReservationShortcut.Owing).Count.Should().Be(1);
    }

    [Fact]
    public async Task OLocCot_TrangThaiVaDoiTac_ChonNhieu_IN_VaVoiLoiTat()
    {
        var other = SecondPartner();
        var booked = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var checkin = Order("BK-2026-00002", EReservationRoomStatus.Checkin);
        var cancel = Order("BK-2026-00003", EReservationRoomStatus.Cancel);
        var otherBooked = Order("BK-2026-00004", EReservationRoomStatus.Booked, other);
        var r = _rig.Request();

        async Task<int[]> Ids(ReservationSearchPagedCommand c) => [.. (await r.Service.SearchPagedAsync(c)).Data.Select(x => x.Id).OrderBy(x => x)];

        (await Ids(new() { Status = [EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin] })).Should().Equal(new[] { booked, checkin, otherBooked }.OrderBy(x => x), "nhiều trạng thái = IN");
        (await Ids(new() { PartnerId = [_rig.Partner, other], Status = [EReservationRoomStatus.Booked] })).Should().Equal(new[] { booked, otherBooked }.OrderBy(x => x), "nhiều đối tác = IN, VÀ với trạng thái");
        (await Ids(new() { PartnerId = [other] })).Should().Equal(otherBooked);
        (await Ids(new() { Status = [EReservationRoomStatus.Cancel], Shortcut = [EReservationShortcut.InHouse] })).Should().BeEmpty("lối tắt VÀ với ô lọc cột");
        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { Status = [EReservationRoomStatus.Booked, EReservationRoomStatus.Cancel] });
        chips.Data[0].Count.Should().Be(3, "số lối tắt theo bộ lọc nhiều trạng thái");
        var command = new ReservationSearchPagedCommand { FilterMeta = true, Status = [EReservationRoomStatus.Booked] };
        await r.Service.SearchPagedAsync(command);
        command.SearchState().Fields!.Single(x => x.Name == "status").Operators.Should().Contain("in");
        _ = cancel;
        var group2 = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "OTA"), ("Name", "OTA"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerGroupId = {group2} WHERE Id = {otherBooked}");
        (await Ids(new() { PartnerGroupId = [group2] })).Should().Equal(otherBooked);
        (await Ids(new() { PartnerGroupId = [group2, _rig.Group] })).Should().HaveCount(4, "nhiều nhóm đối tác = IN");
    }

    // ═════════════ Màn chọn đơn Folio (dev 2026-12-09): lọc Tên đặt phòng · đơn Đang ở đứng đầu ═════════════

    private void Named(int reservation, string name) => _rig.Base.Execute($"UPDATE \"Reservation\" SET BookingName = '{name}' WHERE Id = {reservation}");

    // SQLite không dùng bảng so sánh bỏ dấu của lõi (AccentInsensitiveFilter chỉ đúng nghĩa trên SQL Server) ⇒ ở đây gõ đúng dấu; bỏ dấu kiểm trên CSDL thật.
    [Fact]
    public async Task TenDatPhong_Chua_Duoi2KyTuKhongLoc_Qua100BaoLoi_ApCaHangChip()
    {
        var group = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var family = Order("BK-2026-00002", EReservationRoomStatus.Checkin);
        Named(group, "Đoàn Hoàng Long");
        Named(family, "Gia đình Trần");
        var r = _rig.Request();

        async Task<int[]> Ids(string name) => [.. (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { BookingName = name })).Data.Select(x => x.Id).OrderBy(x => x)];

        (await Ids("  Hoàng Long ")).Should().Equal(new[] { group }, "cắt khoảng trắng, khớp chuỗi con");
        (await Ids("Gia đình")).Should().Equal(family);
        (await Ids("G")).Should().Equal(new[] { group, family }.OrderBy(x => x), "dưới 2 ký tự = không lọc (cùng luật ô Số phòng)");
        var chips = await r.Service.CountAsync(new ReservationSearchPagedCommand { BookingName = "Hoàng Long" });
        chips.Data[0].Count.Should().Be(1, "số lối tắt đếm trên CÙNG bộ lọc");

        var tooLong = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { BookingName = new string('a', 101) });
        tooLong.Status.Should().BeFalse();
        tooLong.Message.Should().Be(ReservationRules.MsgSearchLong);
    }

    [Fact]
    public async Task DangOLenDau_RoiDaDat_RoiConLai_PhanTrangDung_NguoiDungChonCotSapThiTheoCot()
    {
        var bookedOld = Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var inHouseOld = Order("BK-2026-00002", EReservationRoomStatus.Checkin);
        var checkedOut = Order("BK-2026-00003", EReservationRoomStatus.Checkout);
        var bookedNew = Order("BK-2026-00004", EReservationRoomStatus.Booked);
        var inHouseNew = Order("BK-2026-00005", EReservationRoomStatus.Checkin);
        var cancelled = Order("BK-2026-00006", EReservationRoomStatus.Cancel);
        var r = _rig.Request();

        async Task<int[]> Ids(ReservationSearchPagedCommand c) => [.. (await r.Service.SearchPagedAsync(c)).Data.Select(x => x.Id)];

        (await Ids(new() { InHouseFirst = true })).Should().Equal(new[] { inHouseNew, inHouseOld, bookedNew, bookedOld, cancelled, checkedOut }, "Đang ở → Đã đặt → còn lại; cùng nhóm Id giảm dần");
        (await Ids(new())).Should().Equal(new[] { cancelled, inHouseNew, bookedNew, checkedOut, inHouseOld, bookedOld }, "không gửi ⇒ thứ tự cũ (Id giảm dần) — danh sách Đặt phòng giữ nguyên");
        (await Ids(new() { InHouseFirst = true, SortBy = "BookingReference", SortType = "asc" })).Should()
            .Equal(new[] { bookedOld, inHouseOld, checkedOut, bookedNew, inHouseNew, cancelled }, "người dùng chọn cột sắp thì theo cột đó");

        var extra = Enumerable.Range(7, 18).Select(i => Order($"BK-2026-{i:00000}", EReservationRoomStatus.Booked)).ToList();   // 24 đơn ⇒ hai trang 20
        var page1 = await Ids(new() { InHouseFirst = true, PageSize = 20 });
        page1.Should().Equal(new[] { inHouseNew, inHouseOld }.Concat(extra.OrderByDescending(x => x)), "nhóm tính trên TOÀN tập rồi mới cắt trang");
        (await Ids(new() { InHouseFirst = true, PageSize = 20, PageIndex = 2 })).Should().Equal(new[] { bookedNew, bookedOld, cancelled, checkedOut }, "trang sau nối tiếp đúng thứ tự, không lặp, không sót");
    }
}
