using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Complaint;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Vòng sửa sau review Reservation 2026-12-03 (A-146, chuỗi BE-A — mục R1 + R2 «RunWriteAsync 1205» + phần BE của R4 «SearchPartners không lọc Status»):
/// (1) bế tắc 1205 / giao dịch bị CSDL huỷ ⇒ phát lại theo RequestId nếu lần gửi song song đã ghi, chưa có ⇒ ERR-BUSY + «ghi cùng lúc», không lưu, không log Error;
/// (2) tham chiếu khách sạn khác ⇒ HOTEL_MISMATCH, tham chiếu không còn ⇒ từ chối theo ô (không còn «lỗi hệ thống»);
/// (3) khoá CHIA SẺ hàng danh mục được tham chiếu TRONG giao dịch, TRƯỚC khi kiểm (thứ tự TimeSystem → [Tồn → Room] → danh mục → Reservation);
/// (4) nhật ký giá nhập tay ghi «giá bảng giá {x | trống} → giá nhập {y}», lý do; (5) nhóm nguồn khách Ngừng chặn khi CHỌN MỚI, giữ được nhóm đang gắn;
/// (6) Tồn của loại phòng đã Ngừng vẫn tính cho đơn CŨ; (7) SearchPartners <c>ActiveOnly</c>, SearchPartnerGroups, GetRoom; (8) minor: số chữ số điện thoại, nhật ký cờ / hình thức thuê, cờ «cần xếp lại» đọc theo lô.
/// Đột biến chạy trên BẢN SAO ngoài cây git (lessons #3) — kết quả ghi ở báo cáo vòng sửa.
/// </summary>
public sealed class ReservationA146Tests : IDisposable
{
    private const string Today = "2026-11-21";
    private const string Stamp = "2026-01-01 00:00:00";
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static IEnumerable<ListLogger<ReservationService>.LogEntry> ErrorsOf(ReservationRequest r) => r.ServiceLog.Entries.Where(e => e.Level >= LogLevel.Error);

    private long LogCount(string like) => _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '{like.Replace("'", "''")}'");

    private int SeedGroup(string code, bool active) => _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", code), ("Name", "Nhóm " + code), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedPartner(string code, int group, bool active, string? name = null)
        => _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", code), ("Name", name ?? "Đối tác " + code), ("IsDefault", 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    // ─────────────── (1) Bế tắc 1205 / giao dịch bị CSDL huỷ ───────────────

    [Fact]
    public async Task BeTac1205_ChuaCoRequestIdLuu_ErrBusyGhiCungLuc_KhongLuu_KhongLogError()
    {
        var r = _rig.Request();
        r.Locks.OnSystemDate = () => throw new FakeDeadlockException();

        var result = await r.Service.CreateReservation(_rig.Create(requestId: "dl-1"), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be(ReservationRules.CodeErrBusy);
        result.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.Requests().Should().Be(0, "ERR-BUSY do bế tắc KHÔNG lưu theo RequestId — bấm lại được");
        _rig.Reservations().Should().Be(0);
        ErrorsOf(r).Should().BeEmpty("bế tắc là lỗi tạm của CSDL, không phải «lỗi hệ thống»");
    }

    [Fact]
    public async Task GiaoDichBiCsdlHuy_KhiKhoaHang_ErrBusyGhiCungLuc_KhongLogError()
    {
        var r = _rig.Request();
        r.Locks.OnSystemDate = () => throw new ReservationTransactionAbortedException(new InvalidOperationException("Giao dịch đã bị CSDL huỷ"));

        var result = await r.Service.Edit(new UpdateReservationCommand
        {
            ReservationId = _rig.SeedBooking("BK-2026-00001").Reservation, ExpectedStatus = EReservationRoomStatus.Booked, OrdererFullName = "Khách", OrdererEmail = "a@b.vn",
            PaymentId = _rig.Payment, IsVisitors = false, IsBreakfast = false, AutoMoveToMain = false, RequestId = "ab-1",
        });

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be(ReservationRules.CodeErrBusy);
        result.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.Requests().Should().Be(0);
        ErrorsOf(r).Should().BeEmpty();
    }

    [Fact]
    public async Task BeTac1205_LanGuiSongSongCungRequestIdDaGhi_PhatLaiKetQuaDaLuu()
    {
        var r = _rig.Request();
        var winner = 0;
        r.Locks.OnSystemDate = async () =>
        {
            r.Locks.OnSystemDate = null;
            await r.Db.Database.CurrentTransaction!.CommitAsync();   // nhả kết nối dùng chung của SQLite để lần gửi song song chạy trọn
            var other = await _rig.Request().Service.CreateReservation(_rig.Create(requestId: "dl-2"), true);
            other.Status.Should().BeTrue(other.Message);
            winner = other.Data.ReservationId;
            throw new FakeDeadlockException();   // lần gửi này là nạn nhân bế tắc
        };

        var result = await r.Service.CreateReservation(_rig.Create(requestId: "dl-2"), true);

        result.Status.Should().BeTrue(result.Message);
        result.Data.IsDuplicate.Should().BeTrue("tra RequestId TRƯỚC khi báo bận: lần gửi song song đã ghi ⇒ phát lại");
        result.Data.ReservationId.Should().Be(winner);
        _rig.Reservations().Should().Be(1);
        ErrorsOf(r).Should().BeEmpty();
    }

    // ─────────────── (2) Khách sạn khác / tham chiếu không còn ───────────────

    [Fact]
    public async Task TaoDon_DoiTacKhachSanKhac_HotelMismatch_DoiTacKhongCon_TuChoiTheoO()
    {
        var r = _rig.Request();
        var other = _rig.Create(requestId: "hm-1");
        other.PartnerId = _rig.OtherPartner;
        var mismatch = await r.Service.CreateReservation(other, true);

        mismatch.Status.Should().BeFalse();
        mismatch.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        mismatch.Message.Should().Be(ReservationRules.MsgReferenceOtherHotel);
        ErrorsOf(r).Should().BeEmpty("vi phạm phạm vi không phải «lỗi hệ thống»");
        r.Hotel.Violation.Should().NotBeNull("bộ lọc HotelScopeViolationFilter vẫn trả 403");

        var gone = _rig.Create(requestId: "hm-2");
        gone.PartnerId = 987_654;
        var missing = await _rig.Request().Service.CreateReservation(gone, true);
        missing.Status.Should().BeFalse();
        missing.Field.Should().Be(nameof(CreateReservationCommand.PartnerId));
        missing.Message.Should().Be(ReservationRules.MsgPartnerGone);
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task DoiDoiTac_KhachSanKhac_HotelMismatch_KhongLogError()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();
        var result = await r.Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = _rig.OtherPartner, Reason = "đổi", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "cp-1",
        }, true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        result.Message.Should().Be(ReservationRules.MsgReferenceOtherHotel);
        ErrorsOf(r).Should().BeEmpty();
    }

    // ─────────────── (3) Khoá chia sẻ hàng danh mục trước khi kiểm ───────────────

    [Fact]
    public async Task TaoDon_KhoaDanhMucThamChieu_SauKhoaTon_TruocKhiGhi_TrongGiaoDich()
    {
        var status = _rig.Base.SeedRaw("BookingStatus", ("HotelId", 1), ("Code", "WEB"), ("Name", "Web"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var r = _rig.Request();
        var command = _rig.Create();
        command.BookingStatusId = status;
        var result = await r.Service.CreateReservation(command, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        var date = r.Journal.FindIndex(x => x.StartsWith("date:", StringComparison.Ordinal));
        var stock = r.Journal.FindIndex(x => x.StartsWith("availability:", StringComparison.Ordinal));
        var partner = r.Journal.IndexOf($"catalog:P{_rig.Partner}:G:Pay:BS:RT:tx=True");
        var rest = r.Journal.IndexOf($"catalog:P:G{_rig.Group}:Pay{_rig.Payment}:BS{status}:RT{_rig.Type}:tx=True");
        var read = r.Journal.IndexOf("stock-read");
        partner.Should().BeGreaterThan(stock, "khoá danh mục SAU khoá Tồn (cùng thứ tự với tạo đơn theo phòng: TimeSystem → Tồn → Room → danh mục)");
        stock.Should().BeGreaterThan(date);
        rest.Should().BeGreaterThan(partner, "đối tác khoá trước, rồi nhóm của nó + thanh toán + nguồn đặt + loại phòng");
        read.Should().BeGreaterThan(rest, "kiểm Tồn / giá chạy DƯỚI khoá danh mục");
    }

    [Fact]
    public async Task SuaDon_DoiNhom_DoiLoaiPhong_KhoaDanhMucTruocKhoaDon()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var r = _rig.Request();
        (await r.Service.Edit(new UpdateReservationCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, OrdererFullName = "Khách", OrdererEmail = "a@b.vn",
            PaymentId = _rig.Payment, IsVisitors = false, IsBreakfast = false, AutoMoveToMain = false, RequestId = "ed-1",
        })).Status.Should().BeTrue(r.Errors);
        r.Journal.Should().ContainInOrder("date:65:tx=True", $"catalog:P:G:Pay{_rig.Payment}:BS:RT:tx=True", $"reservation:{reservation}");

        var group = SeedGroup("DN", true);
        var partner = SeedPartner("DN1", group, true);
        var g = _rig.Request();
        (await g.Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = partner, PartnerGroupId = group, Reason = "đổi", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "pg-1",
            ExpectedUpdatedDate = (await _rig.Request().Service.GetById(reservation)).Data.UpdatedDate,
        }, true)).Status.Should().BeTrue(g.Errors);
        g.Journal.Should().ContainInOrder("date:65:tx=True", $"catalog:P{partner}:G:Pay:BS:RT:tx=True", $"catalog:P:G{group}:Pay:BS:RT:tx=True", $"reservation:{reservation}");

        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "901");   // (decisions #95) loại mới phải còn Tồn THẬT
        var t = _rig.Request();
        (await t.Service.ChangeRoomType(new ChangeReservationRoomTypeCommand
        {
            ReservationRoomId = room, RoomTypeId = otherType, PriceMode = 0, Reason = "đổi", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "rt-1",
        })).Status.Should().BeTrue(t.Errors);
        t.Journal.Should().ContainInOrder($"rooms:{_rig.Room101}:Exclusive", $"catalog:P:G:Pay:BS:RT{otherType}:tx=True", $"reservation:{reservation}", $"reservationRoom:{room}");
    }

    // ─────────────── (4) Nhật ký giá nhập tay ───────────────

    [Fact]
    public async Task GiaNhapTay_NhatKyGhiGiaBangGiaVaGiaNhap_DemThieuBangGiaGhiTrong()
    {
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today);
        var command = _rig.Create(nights: 3);
        command.Lines![0].UseManualPrice = true;
        command.Lines[0].ManualPrice = 700_000;
        command.Lines[0].ManualPriceReason = "Khách quen";

        var result = await r.Service.CreateReservation(command, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        LogCount("Giá nhập tay: loại phòng %: 21/11/2026 giá bảng giá trống → giá nhập 700.000; 22/11/2026–23/11/2026 giá bảng giá 500.000 → giá nhập 700.000; lý do 'Khách quen'%")
            .Should().Be(1, "R-06-02-13/33, INV-21: nhật ký nêu giá bảng giá (trống khi thiếu) và giá nhập, gộp đêm liền nhau cùng cặp giá");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE CAST(Price AS REAL) = 700000 AND IsNET = 1").Should().Be(3, "giá ghi vẫn là giá nhập (bảng giá chỉ để ghi nhật ký)");
    }

    // ─────────────── (5) Nhóm nguồn khách Ngừng ───────────────

    [Fact]
    public async Task NhomNgung_ChanKhiChonMoi_TaoDonVaDoiNhom_GiuDuocNhomDangGan()
    {
        var stopped = SeedGroup("NG", false);
        var create = _rig.Create(requestId: "gn-1");
        create.PartnerGroupId = stopped;
        var created = await _rig.Request().Service.CreateReservation(create, true);
        created.Status.Should().BeFalse();
        created.Field.Should().Be(nameof(CreateReservationCommand.PartnerGroupId));
        created.Message.Should().Be(ReservationRules.MsgPartnerGroupInactive);

        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var stoppedPartner = SeedPartner("NG1", stopped, true);
        var regroup = await _rig.Request().Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = stoppedPartner, PartnerGroupId = stopped, Reason = "đổi", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "gn-2",
        }, true);
        regroup.Status.Should().BeFalse();
        regroup.Message.Should().Be(ReservationRules.MsgPartnerGroupInactive);

        // Nhóm ĐANG gắn của đơn bị Ngừng: đổi sang đối tác khác CÙNG nhóm vẫn được (giữ giá trị cũ).
        _rig.Base.Execute($"UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = {_rig.Group}");
        var sameGroupPartner = SeedPartner("CU", _rig.Group, true);
        var keep = await _rig.Request().Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = sameGroupPartner, Reason = "đổi", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "gn-3",
        }, true);
        keep.Status.Should().BeTrue(keep.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND PartnerId = {sameGroupPartner} AND PartnerGroupId = {_rig.Group}").Should().Be(1);
    }

    // ─────────────── (6) Tồn của loại phòng đã Ngừng cho đơn cũ ───────────────

    [Fact]
    public async Task LoaiPhongNgung_TonVanTinhChoDonCu_KeoDaiKhongBaoVuotGia()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {_rig.Type}");

        var one = await _rig.Request().Service.GetAvailability(new ReservationAvailabilityQuery { RoomTypeId = _rig.Type, From = ReservationRig.Today, To = ReservationRig.Today.AddDays(2) });
        one.Data.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.ReservationAvailabilityDTO>(x => x.TotalRooms == 2 && x.HeldRooms == 1 && x.Available == 1);
        var all = await _rig.Request().Service.GetAvailability(new ReservationAvailabilityQuery { From = ReservationRig.Today, To = ReservationRig.Today.AddDays(2) });
        all.Data.Should().NotContain(x => x.RoomTypeId == _rig.Type, "ô Tồn của form tạo đơn (mọi loại) chỉ liệt kê loại đang Sử dụng");

        var r = _rig.Request();
        var extend = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(3).AddHours(12),
            Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RequestId = "ex-1",
        }, false);
        extend.Status.Should().BeTrue(r.Errors + extend.Message);
        extend.Data.Warnings.Should().NotContain(x => x.StartsWith("Vượt", StringComparison.Ordinal), "loại Ngừng vẫn còn 1 phòng trống thật — không báo vượt giả");
    }

    // ─────────────── (7) SearchPartners ActiveOnly · SearchPartnerGroups · GetRoom ───────────────

    [Fact]
    public async Task SearchPartners_ActiveOnly_LocTruocKhiCat20_MacDinhGiuHanhViCu()
    {
        var group = SeedGroup("AA", true);
        for (var i = 0; i < 25; i++)
            SeedPartner($"A{i:00}", group, false, $"A ngừng {i:00}");
        var live = SeedPartner("ZZ", group, true, "Z đang dùng");

        var form = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand { ActiveOnly = true });
        form.Data.Should().OnlyContain(x => x.Status).And.Contain(x => x.Id == live).And.Contain(x => x.Id == _rig.Partner);
        form.Data.Should().NotContain(x => x.Id == _rig.OtherPartner);

        var grid = await _rig.Request().Service.SearchPartners(new ReservationLookupCommand());
        grid.Data.Should().HaveCount(20).And.Contain(x => !x.Status, "ô lọc lưới (mặc định) vẫn thấy đối tác Ngừng");
        grid.Data.Should().NotContain(x => x.Id == live, "20 dòng đầu theo tên toàn đối tác Ngừng — lý do form phải lọc TRƯỚC khi cắt");
    }

    [Fact]
    public async Task SearchPartnerGroups_KhachSanDangLam_ActiveOnly_TuKhoa()
    {
        var stopped = SeedGroup("NG", false);
        var corp = SeedGroup("DN", true);

        var all = await _rig.Request().Service.SearchPartnerGroups(new ReservationLookupCommand());
        all.Status.Should().BeTrue(all.Message);
        all.Data.Select(x => x.Id).Should().BeEquivalentTo([_rig.Group, stopped, corp], "chỉ nhóm của khách sạn đang làm việc");
        all.Data.Single(x => x.Id == stopped).Status.Should().BeFalse();

        var active = await _rig.Request().Service.SearchPartnerGroups(new ReservationLookupCommand { ActiveOnly = true });
        active.Data.Select(x => x.Id).Should().BeEquivalentTo([_rig.Group, corp]);

        var keyed = await _rig.Request().Service.SearchPartnerGroups(new ReservationLookupCommand { Key = "DN" });
        keyed.Data.Select(x => x.Id).Should().Equal(corp);
        var keyedActive = await _rig.Request().Service.SearchPartnerGroups(new ReservationLookupCommand { Key = "Nhóm", ActiveOnly = true });
        keyedActive.Data.Select(x => x.Id).Should().Equal([corp], "từ khoá VÀ đang Sử dụng (ghép hai điều kiện)");
        var tooLong = await _rig.Request().Service.SearchPartnerGroups(new ReservationLookupCommand { Key = new string('x', 101) });
        tooLong.Status.Should().BeFalse();
    }

    [Fact]
    public async Task GetRoom_CungDtoMotDongSearchRooms_KhachSanKhac403_KhongCon()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedRoom(reservation);

        var one = await _rig.Request().Service.GetRoom(room);
        var page = await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation, PageSize = 20, PageIndex = 1 });
        one.Status.Should().BeTrue(one.Message);
        one.Data.Should().BeEquivalentTo(page.Data.Single(x => x.Id == room));

        var (_, foreign) = _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var r = _rig.Request();
        var denied = await r.Service.GetRoom(foreign);
        denied.Status.Should().BeFalse();
        r.Hotel.Violation.Should().NotBeNull("phòng của đơn khách sạn khác ⇒ 403 qua HotelScopeViolationFilter");
        ErrorsOf(r).Should().BeEmpty();

        (await _rig.Request().Service.GetRoom(987_654)).Message.Should().Be(ReservationRules.MsgNotFound);
    }

    [Fact]
    public async Task GetById_OrdererAnonymized_BanSaoDaCheHoacHoSoDaAnDanh()
    {
        var (plain, _) = _rig.SeedBooking("BK-2026-00001");
        var (masked, _) = _rig.SeedBooking("BK-2026-00002");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = 'ĐÃ ẨN DANH', OrdererPhone = NULL, OrdererEmail = NULL WHERE Id = {masked}");
        var (linked, _) = _rig.SeedBooking("BK-2026-00003");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererCustomerId = 900, OrdererEmail = 'a@b.vn' WHERE Id = {linked}");

        (await _rig.Request().Service.GetById(plain)).Data.OrdererAnonymized.Should().BeFalse();
        (await _rig.Request().Service.GetById(masked)).Data.OrdererAnonymized.Should().BeTrue("bản sao người đặt đã che theo EV-24");
        var r = _rig.Request();
        r.Customers.Add(1, 900, "Khách", anonymized: true);
        (await r.Service.GetById(linked)).Data.OrdererAnonymized.Should().BeTrue("hồ sơ VW-09 của người đặt đã ẩn danh hoá");
        var live = _rig.Request();
        live.Customers.Add(1, 900, "Khách");
        (await live.Service.GetById(linked)).Data.OrdererAnonymized.Should().BeFalse();
    }

    // ─────────────── (8) Minor ───────────────

    [Theory]
    [InlineData("0903111222", 11)]
    [InlineData("+84 903 111 222", 11)]
    [InlineData("0084903111222", 11)]
    [InlineData("903111222", 9)]
    [InlineData("(028) 3822-1234", 12)]
    public void SoChuSoDienThoai_SauChuanHoa_CungQuyTacCheckPhone(string phone, int digits)
        => ReservationRules.NormalizedDigits(phone).Should().Be(digits);

    [Fact]
    public async Task NhatKy_HinhThucThueVaCo_GhiBangChu()
    {
        (await _rig.Request().Service.CreateReservation(_rig.Create(), true)).Status.Should().BeTrue();
        LogCount("Create: tạo đơn % ('Theo ngày'), %").Should().Be(1, "ToDisplayName, không «Day»");

        var (reservation, _) = _rig.SeedBooking("BK-2026-00002");
        var r = _rig.Request();
        (await r.Service.Edit(new UpdateReservationCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, OrdererFullName = "Khách", OrdererEmail = "a@b.vn",
            PaymentId = _rig.Payment, IsVisitors = false, IsBreakfast = true, AutoMoveToMain = false, RequestId = "fl-1",
        })).Status.Should().BeTrue(r.Errors);
        LogCount("Edit: Có bữa sáng: 'không' → 'có'").Should().Be(1, "ChangeLogText.FlagText, không «False → True»");
    }

    [Fact]
    public async Task CanXepLai_DocKhoaPhongTheoLo_DungTungKhoangNgay()
    {
        var (reservation, early) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101, days: 1);
        var late = _rig.SeedRoom(reservation, roomId: _rig.Room102, checkIn: ReservationRig.Today.AddDays(5).AddHours(14), days: 1);
        _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", _rig.Room102), ("Type", 1), ("Reason", "bảo trì"), ("StartDate", ReservationRig.Text(ReservationRig.Today.AddDays(5))),
            ("PlannedEndDate", ReservationRig.Text(ReservationRig.Today.AddDays(7))), ("ActualEndDate", null), ("CreatedDate", Stamp), ("CreatedUser", 0));

        var page = await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation, PageSize = 20, PageIndex = 1 });

        page.Data.Single(x => x.Id == late).NeedsReassign.Should().BeTrue("phòng 102 bị khoá trong khoảng của chính phòng của đơn đó");
        page.Data.Single(x => x.Id == early).NeedsReassign.Should().BeFalse("khoá của 102 không giao khoảng của phòng của đơn 101");
    }
}
