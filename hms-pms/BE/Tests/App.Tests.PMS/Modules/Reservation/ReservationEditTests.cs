using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Sửa đơn F-06-04 (đợt 2, A-113): sửa thông tin đơn (dấu phiên bản, người đặt D88, OnlineCode), Xác nhận đặt phòng, thêm phòng K03 (CF-10, giá, Tồn, INV-15), cập nhật phòng-đơn (cận ngày, rút ngắn cần quyền, đêm đã có tiền phòng),
/// đổi nhóm nguồn khách / đối tác / loại phòng (khoá Checkout, công nợ, chỉ tính lại giá ≥ ngày hệ thống, IDOR). Mọi ca ghi kiểm KHÔNG ghi gì khi bị chặn.
/// Đột biến đã chạy 2026-12-01 (bản sao ngoài cây git — lessons #3), mỗi ca đều ĐỎ: bỏ so dấu phiên bản ⇒ <c>SuaDon_DauPhienBanLech</c>; bỏ kiểm đêm đã có tiền phòng ⇒ <c>RutNgan_DemBiCatDaCoTienPhong</c>;
/// tính lại giá không trừ đêm đã có tiền phòng ⇒ <c>DoiNhom_ChiTinhLaiDem…</c>; bỏ chặn từng có công nợ ⇒ <c>DoiDoiTac_TungCoCongNo…</c>.
/// </summary>
public sealed class ReservationEditTests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();

    private UpdateReservationCommand Edit(int reservation, string name = "Khách", string? phone = null, string? email = "a@b.vn", string? note = null, string? online = null, DateTime? stamp = null, string requestId = "ed-1") => new()
    {
        ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedUpdatedDate = stamp, OrdererFullName = name, OrdererPhone = phone, OrdererEmail = email,
        PaymentId = _rig.Payment, IsVisitors = false, IsBreakfast = false, AutoMoveToMain = false, Note = note, OnlineCode = online, RequestId = requestId,
    };

    private EditReservationRoomCommand EditRoom(int room, DateTime checkIn, DateTime checkOut, EReservationRoomStatus status = EReservationRoomStatus.Booked, string? reason = null, int? roomId = null, string requestId = "er-1") => new()
    {
        ReservationRoomId = room, ExpectedStatus = status, ExpectedDate = Today, CheckInTime = checkIn, CheckOutTime = checkOut, Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false,
        ShortenStayReason = reason, RoomId = roomId, RequestId = requestId,
    };

    private void SetEmail(int reservation, string? phone = null) => _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererEmail = 'a@b.vn', OrdererPhone = {(phone is null ? "NULL" : $"'{phone}'")} WHERE Id = {reservation}");

    // ─────────────── Sửa thông tin đơn ───────────────

    [Fact]
    public async Task SuaDon_DauPhienBanLech_ErrState_LuuTheoRequestId_KhongDoiGi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        SetEmail(reservation);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET UpdatedDate = '2026-11-20 10:00:00' WHERE Id = {reservation}");
        var r = _rig.Request();
        var result = await r.Service.Edit(Edit(reservation, name: "Tên mới", stamp: null));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-STATE", "người sửa sau KHÔNG ghi đè im lặng (R-06-04-7)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND OrdererFullName = 'Khách'").Should().Be(1);
        _rig.Requests().Should().Be(1, "ERR-STATE lưu theo RequestId");
    }

    [Fact]
    public async Task SuaDon_LamTrongCaDienThoaiVaEmail_Chan_KhongDoiUpdatedDate()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        SetEmail(reservation);
        var result = await _rig.Request().Service.Edit(Edit(reservation, email: null, note: "x"));

        result.Data.ResultCode.Should().Be("ORDERER_CONTACT_REQUIRED");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND UpdatedDate IS NULL AND Note IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task SuaDon_DienThoaiCuSaiMauKhongDoi_VanLuuDuoc_NguoiDatChiGhiDaDoi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        SetEmail(reservation, phone: "abc!!");
        var r = _rig.Request();
        var result = await r.Service.Edit(Edit(reservation, name: "Nguyễn Văn Mới", phone: "abc!!", note: "đến muộn"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Note = 'đến muộn' AND UpdatedUser = {ReservationRig.ActorId}").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Edit: Người đặt: đã đổi'").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%Nguyễn Văn Mới%'").Should().Be(0, "dữ liệu cá nhân KHÔNG vào nhật ký (R-06-04-30)");
        r.Events.Published.Should().BeEmpty("sửa thông tin đơn KHÔNG phát sự kiện (R-06-04-4)");
    }

    [Fact]
    public async Task SuaDon_DienThoaiDoiSaiMau_Chan()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        SetEmail(reservation, phone: "0903111222");
        var result = await _rig.Request().Service.Edit(Edit(reservation, phone: "abc!!"));
        result.Data.ResultCode.Should().Be("PHONE_INVALID");
    }

    [Fact]
    public async Task SuaDon_OnlineCodeDaGanDonKhac_Chan()
    {
        var (other, _) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OnlineCode = 'OTA-1' WHERE Id = {other}");
        var (reservation, _) = _rig.SeedBooking("BK-2026-00002");
        SetEmail(reservation);
        var result = await _rig.Request().Service.Edit(Edit(reservation, online: "OTA-1"));

        result.Data.ResultCode.Should().Be("ONLINE_CODE_DUPLICATE");
        result.Message.Should().Contain("BK-2026-00001");
    }

    [Fact]
    public async Task SuaDon_DonKhachSanKhac_KhongThay_KhongDoi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var result = await _rig.Request().Service.Edit(Edit(reservation));
        result.Status.Should().BeFalse("IDOR: đơn của khách sạn khác");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND UpdatedDate IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task XacNhanDatPhong_DonTamGiu_BoTamGiu_PhatLaiEv01_DonThuong_ErrState()
    {
        var (held, _) = _rig.SeedBooking("BK-2026-00001", hold: true);
        var r = _rig.Request();
        var ok = await r.Service.ConfirmHold(new ConfirmHoldCommand { ReservationId = held, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ch-1" });

        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {held} AND IsHold = 0 AND HoldUntil IS NULL AND UpdatedDate IS NOT NULL").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationCreatedEvent).Which.Event.As<ReservationCreatedEvent>().IsHold.Should().BeFalse();

        var (plain, _) = _rig.SeedBooking("BK-2026-00002");
        var again = await _rig.Request().Service.ConfirmHold(new ConfirmHoldCommand { ReservationId = plain, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "ch-2" });
        again.Data.ResultCode.Should().Be("ERR-STATE", "đơn không tạm giữ (R-06-04-24)");
    }

    // ─────────────── Thêm phòng K03 ───────────────

    private AddReservationRoomCommand AddRoom(int reservation, int? roomId = null, string date = Today, string requestId = "ar-1") => new()
    {
        ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = date, RoomTypeId = _rig.Type, RoomId = roomId,
        CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12), IsBreakfast = false, RequestId = requestId,
    };

    [Fact]
    public async Task ThemPhong_GhiPhongDonBooked_GiaTungDem_NhatKyAddRoom_Ev20()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();
        var result = await r.Service.AddRoom(AddRoom(reservation), true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE ReservationId = {reservation} AND Status = 1 AND StatusDateSystem IS NULL").Should().Be(2);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {result.Data.ReservationRoomId} AND CAST(Price AS REAL) = 500000 AND IsEffective = 1").Should().Be(2);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'AddRoom:%'").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationChangedEvent).Which.Event.As<ReservationChangedEvent>().Kind.Should().Be("THEM_PHONG");
        r.Journal.Should().StartWith(["date:65:tx=True", "availability:65:tx=True"], "khoá tồn TRƯỚC khi đọc Tồn (A-109)");
    }

    [Fact]
    public async Task ThemPhong_VuotCF10_TinhCaPhongDonDaHuy_ErrLimit_KemCau()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 1 WHERE Id = {reservation}");
        _rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 1 WHERE Id = 1");
        var result = await _rig.Request().Service.AddRoom(AddRoom(reservation), true);

        result.Data.ResultCode.Should().Be("ERR-LIMIT");
        result.Message.Should().Contain("Phòng Cancelled hoặc No-show vẫn tính vào giới hạn");
        _rig.ReservationRooms().Should().Be(1);
    }

    [Fact]
    public async Task ThemPhong_ThieuGia_Chan_KhongGhi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(1));
        var result = await r.Service.AddRoom(AddRoom(reservation), true);

        result.Data.ResultCode.Should().Be("THIEU_GIA");
        _rig.ReservationRooms().Should().Be(1);
        _rig.Prices().Should().Be(0);
    }

    [Fact]
    public async Task ThemPhong_PhongDangDuocGiu_ErrRoom()
    {
        _rig.SeedBooking("BK-2026-00009", roomId: _rig.Room101);
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");   // (decisions #95) loại còn Tồn ⇒ lỗi là phòng 101 đang bị giữ, không phải HET_PHONG
        var result = await _rig.Request().Service.AddRoom(AddRoom(reservation, roomId: _rig.Room101), true);

        result.Data.ResultCode.Should().Be("ERR-ROOM");
        _rig.ReservationRooms().Should().Be(2);
    }

    [Fact]
    public async Task ThemPhong_NgayHeThongDaDoi_ErrDay_KhongLuuTheoRequestId()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var result = await _rig.Request().Service.AddRoom(AddRoom(reservation, date: "2026-11-20"), true);
        result.Data.ResultCode.Should().Be("ERR-DAY");
        _rig.Requests().Should().Be(0);
    }

    // ─────────────── Cập nhật phòng-đơn ───────────────

    [Fact]
    public async Task DoiNgay_Booked_KeoDai_ThemDongGia_Ev20DoiNgay()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedPrice(room, ReservationRig.Today, 400_000);
        _rig.SeedPrice(room, ReservationRig.Today.AddDays(1), 400_000);
        var r = _rig.Request();
        var result = await r.Service.EditRoom(EditRoom(room, ReservationRig.Today.AddHours(14), ReservationRig.Today.AddDays(3).AddHours(12)), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1").Should().Be(3);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationChangedEvent).Which.Event.As<ReservationChangedEvent>().Kind.Should().Be("DOI_NGAY");
    }

    [Fact]
    public async Task DoiNgay_RutNgan_DemBiCatDatIsEffectiveFalse_KhongXoa()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", days: 3);
        for (var i = 0; i < 3; i++)
            _rig.SeedPrice(room, ReservationRig.Today.AddDays(i), 400_000);
        var result = await _rig.Request().Service.EditRoom(EditRoom(room, ReservationRig.Today.AddHours(14), ReservationRig.Today.AddDays(1).AddHours(12)), false);

        result.Status.Should().BeTrue(result.Message);
        _rig.Prices().Should().Be(3, "KHÔNG xoá dòng (R-06-04-13)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 0").Should().Be(2);
    }

    [Fact]
    public async Task RutNgan_Checkin_KhongCoQuyen_NotAllowed_CoQuyenThieuLyDo_ReasonRequired_DuThiGhi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var room = _rig.SeedRoom(reservation, status: 3, roomId: _rig.Room101, checkIn: ReservationRig.Today.AddDays(-1).AddHours(14), days: 4);
        var newOut = ReservationRig.Today.AddDays(1).AddHours(12);
        var input = EditRoom(room, ReservationRig.Today.AddDays(-1).AddHours(14), newOut, EReservationRoomStatus.Checkin);

        (await _rig.Request().Service.EditRoom(input, false)).Data.ResultCode.Should().Be("NOT_ALLOWED", "rút ngắn cần mã ShortenStay (default: deny)");
        input.RequestId = "er-2";
        (await _rig.Request().Service.EditRoom(input, true)).Data.ResultCode.Should().Be("REASON_REQUIRED");
        input.RequestId = "er-3";
        input.ShortenStayReason = "  khách đổi kế hoạch  ";
        var r = _rig.Request();
        var ok = await r.Service.EditRoom(input, true);

        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{ReservationRig.Text(newOut)}'").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%lý do rút ngày trả ''khách đổi kế hoạch''%'").Should().Be(1);
    }

    [Fact]
    public async Task Checkin_NgayTraNhoHonNgayHeThongCong1_Chan()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var room = _rig.SeedRoom(reservation, status: 3, roomId: _rig.Room101, checkIn: ReservationRig.Today.AddDays(-1).AddHours(14), days: 3);
        var result = await _rig.Request().Service.EditRoom(EditRoom(room, ReservationRig.Today.AddDays(-1).AddHours(14), ReservationRig.Today.AddHours(12), EReservationRoomStatus.Checkin, "x"), true);
        result.Data.ResultCode.Should().Be("CHECKOUT_BELOW_CUTOFF");
    }

    [Fact]
    public async Task RutNgan_DemBiCatDaCoTienPhong_NightHasCharge_KhongDoi()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", checkIn: ReservationRig.Today.AddDays(-2).AddHours(14), days: 4);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RoomId = {_rig.Room101} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var i = -2; i < 2; i++)
            _rig.SeedPrice(room, ReservationRig.Today.AddDays(i), 400_000, status: 3);
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today.AddDays(-2));
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today.AddDays(-1));
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today);
        // Rút về ngày hệ thống + 1: cắt đêm 22/11 (chưa có tiền) ⇒ qua; cận ngày giữ đêm hôm nay.
        var ok = await _rig.Request().Service.EditRoom(EditRoom(room, ReservationRig.Today.AddDays(-2).AddHours(14), ReservationRig.Today.AddDays(1).AddHours(12), EReservationRoomStatus.Checkin, "đổi kế hoạch", requestId: "er-ok"), true);
        ok.Status.Should().BeTrue(ok.Message);

        // Phòng-đơn Booked có đêm hôm nay đã ghi tiền phòng: rút ngắn bỏ đêm đó ⇒ chặn.
        var (reservation2, room2) = _rig.SeedBooking("BK-2026-00002", days: 2);
        _rig.SeedPrice(room2, ReservationRig.Today, 400_000);
        _rig.SeedPrice(room2, ReservationRig.Today.AddDays(1), 400_000);
        _rig.SeedTransaction(reservation2, room2, room2, 400_000, "ROOM_DAY", ReservationRig.Today);
        var blocked = await _rig.Request().Service.EditRoom(EditRoom(room2, ReservationRig.Today.AddDays(1).AddHours(14), ReservationRig.Today.AddDays(2).AddHours(12), requestId: "er-bad"), false);

        blocked.Data.ResultCode.Should().Be("NIGHT_HAS_CHARGE");
        blocked.Message.Should().Contain("21/11/2026");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room2} AND IsEffective = 0").Should().Be(0);
    }

    [Fact]
    public async Task DoiNgay_PhongDaGanTrungLich_ErrRoom()
    {
        _rig.SeedBooking("BK-2026-00009", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddDays(2).AddHours(14));
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var result = await _rig.Request().Service.EditRoom(EditRoom(room, ReservationRig.Today.AddHours(14), ReservationRig.Today.AddDays(4).AddHours(12)), false);

        result.Data.ResultCode.Should().Be("ERR-ROOM");
        result.Message.Should().Contain("BK-2026-00009");
    }

    // ─────────────── Đổi nhóm nguồn khách / đối tác / loại phòng ───────────────

    [Fact]
    public async Task DoiNhom_ChiTinhLaiDemTuNgayHeThong_GiuDemCuVaDemDaCoTienPhong()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", checkIn: ReservationRig.Today.AddDays(-1).AddHours(14), days: 3);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RoomId = {_rig.Room101} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var i = -1; i < 2; i++)
            _rig.SeedPrice(room, ReservationRig.Today.AddDays(i), 400_000, status: 3);
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today.AddDays(-1));
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today);
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "DN"), ("Name", "Doanh nghiệp"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner = _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "DN1"), ("Name", "Doanh nghiệp 1"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;
        var result = await r.Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = partner, PartnerGroupId = group, Reason = "đổi hợp đồng", ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedDate = Today, RequestId = "pg-1",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND CAST(Price AS REAL) = 650000").Should().Be(1, "chỉ đêm 22/11: đêm 20/11 trước ngày hệ thống, đêm 21/11 đã có tiền phòng (R-06-04-16)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND PartnerGroupId = {group}").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationChangedEvent).Which.Event.As<ReservationChangedEvent>().Kind.Should().Be("DOI_DOI_TAC");
    }

    [Fact]
    public async Task DoiDoiTac_ThieuLyDo_DaCoPhongCheckout_Chan()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        ChangeReservationPartnerCommand Cmd(string? reason, string id) => new() { ReservationId = reservation, PartnerId = _rig.Partner, PartnerGroupId = _rig.Group, Reason = reason, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = id };
        (await _rig.Request().Service.ChangePartner(Cmd("   ", "pg-1"), true)).Data.ResultCode.Should().Be("REASON_REQUIRED");

        _rig.SeedRoom(reservation, status: 4);
        (await _rig.Request().Service.ChangePartner(Cmd("x", "pg-2"), true)).Data.ResultCode.Should().Be("PARTNER_LOCKED");
    }

    [Fact]
    public async Task DoiDoiTac_TungCoCongNo_Chan_DoiTacKhachSanKhac_Chan_HopLe_GhiNhom()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        var group2 = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner2 = _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group2), ("Code", "CT1"), ("Name", "Công ty A"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        ChangeReservationPartnerCommand Cmd(int partner, string id) => new() { ReservationId = reservation, PartnerId = partner, Reason = "khách đổi công ty", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = id };

        (await _rig.Request().Service.ChangePartner(Cmd(_rig.OtherPartner, "cp-0"), true)).Status.Should().BeFalse("đối tác khách sạn khác (IDOR)");
        var ok = await _rig.Request().Service.ChangePartner(Cmd(partner2, "cp-1"), true);
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND PartnerId = {partner2} AND PartnerGroupId = {group2}").Should().Be(1);

        _rig.SeedTransaction(reservation, null, null, -100_000, nature: 1, paymentKind: 3);   // Receivable (kể cả đã huỷ vẫn chặn — R-06-04-18)
        var stamp = (await _rig.Request().Service.GetById(reservation)).Data.UpdatedDate;
        var cmd = Cmd(_rig.Partner, "cp-2");
        cmd.ExpectedUpdatedDate = stamp;
        (await _rig.Request().Service.ChangePartner(cmd, true)).Data.ResultCode.Should().Be("PARTNER_HAS_RECEIVABLE");
    }

    [Fact]
    public async Task DoiLoaiPhong_PhongDaGanKhacLoai_VeTrong_ChiBooked()
    {
        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "901");
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedPrice(room, ReservationRig.Today, 400_000, physicalRoom: _rig.Room101);
        var r = _rig.Request();
        var result = await r.Service.ChangeRoomType(new ChangeReservationRoomTypeCommand
        {
            ReservationRoomId = room, RoomTypeId = otherType, PriceMode = 0, Reason = "khách đổi ý", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "rt-1",
        });

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomTypeId = {otherType} AND RoomId IS NULL").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND RoomId IS NULL AND CAST(Price AS REAL) = 400000").Should().Be(1, "PriceMode 0 giữ giá đã bán");
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationChangedEvent).Which.Event.As<ReservationChangedEvent>().Kind.Should().Be("DOI_LOAI_PHONG");
    }

    public void Dispose() => _rig.Dispose();
}
