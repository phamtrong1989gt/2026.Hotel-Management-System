using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Hộp CHI TIẾT ĐƠN thiết kế lại 2026-12-03 (dev chốt UI-06-01-10…15; ui-design-detail mục 4): B1 lưới giá, B2 sửa giá theo đêm (R-06-04-17 ĐỔI), cột IsManual + R-06-04-16 bỏ qua đêm giá tay,
/// B3 tiền của đơn, B4 tab Thanh toán, B5 lịch sử gộp, B6 số dư Folio phòng-đơn. Folio THẬT trên cùng SQLite (lessons #3).
/// </summary>
public sealed class ReservationDetailRedesignTests : IDisposable
{
    private const string Today = "2026-11-21";
    private const string Reason = "thoả thuận đại lý";
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static string Text(DateTime value) => ReservationRig.Text(value);

    /// <summary>Đơn Booked + một phòng-đơn nhận hôm qua, 4 đêm (D-1 … D+2) giá 500.000 mỗi đêm.</summary>
    private (int Reservation, int Room) SeedStay(string reference = "BK-2026-00001", int status = 1, int? roomId = null, decimal price = 500_000)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: roomId, checkIn: D.AddDays(-1).AddHours(14), days: 4);
        if (status != 1)
        {
            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {status} WHERE Id = {room}");
            _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {status} WHERE Id = {reservation}");
        }

        for (var i = -1; i <= 2; i++)
            _rig.SeedPrice(room, D.AddDays(i), price, status: status);
        return (reservation, room);
    }

    private void MarkManual(int room, DateTime night, decimal price)
        => _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsManual = 1, IsNET = 1, Price = {ReservationRig.Dec(price)} WHERE ReservationRoomId = {room} AND Date = '{Text(night.Date)}'");

    private decimal PriceOf(int room, DateTime night)
        => _rig.Base.Count($"SELECT CAST(Price AS INTEGER) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 AND Date = '{Text(night.Date)}'");

    private long ManualOf(int room, DateTime night)
        => _rig.Base.Count($"SELECT IsManual FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 AND Date = '{Text(night.Date)}'");

    private static EditRoomPricesCommand Cmd(int reservation, string requestId, EReservationRoomStatus expected, params (int Room, DateTime Night, decimal? Price)[] cells) => new()
    {
        ReservationId = reservation, Reason = Reason, ExpectedDate = Today, RequestId = requestId,
        Items = cells.GroupBy(c => c.Room).Select(g => new EditRoomPricesItem
        {
            ReservationRoomId = g.Key, ExpectedStatus = expected, Nights = g.Select(c => new EditRoomPricesNight { Date = c.Night, Price = c.Price }).ToList(),
        }).ToList(),
    };

    private int SeedLog(int reservation, string action, DateTime at)
        => _rig.Base.SeedRaw("Log", ("Action", action), ("Object", "Reservation"), ("ObjectId", reservation.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("ObjectType", "x"),
            ("CreatedDate", Text(at)), ("SystemUserId", ReservationRig.ActorId), ("DepartmentId", ReservationRig.Dept1), ("Type", 0));

    // ═════════════ B1 — lưới giá ═════════════

    [Fact]
    public async Task B1_LuoiGia_MotLanGoi_CoTungDem_TongDong_TongTheoDem_KhoaDong()
    {
        var (reservation, room) = SeedStay(status: 3, roomId: _rig.Room101);
        MarkManual(room, D.AddDays(2), 450_000);
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);   // đêm D đã ghi tiền phòng
        var finalRoom = _rig.SeedRoom(reservation, status: 4, checkIn: D.AddDays(-1).AddHours(14), days: 1);
        _rig.SeedPrice(finalRoom, D.AddDays(-1), 300_000, status: 4);
        var hourly = _rig.SeedRoom(reservation, status: 1, checkIn: D.AddHours(9), days: 0, rental: 1);

        var result = await _rig.Request().Service.GetPriceGrid(new ReservationRoomSearchCommand { ReservationId = reservation });

        result.Status.Should().BeTrue(result.Message);
        var grid = result.Data;
        grid.SystemDate.Should().Be(D);
        grid.Nights.Should().Equal(D.AddDays(-1), D, D.AddDays(1), D.AddDays(2));
        grid.Total.Should().Be(3);
        var row = grid.Rows.Single(x => x.ReservationRoomId == room);
        row.Cells.Select(x => x.LockReason).Should().Equal("PAST", "POSTED", "NONE", "NONE");
        row.Cells.Single(x => x.Date == D).IsPosted.Should().BeTrue();
        row.Cells.Single(x => x.Date == D.AddDays(2)).IsManual.Should().BeTrue();
        row.HasManualNights.Should().BeTrue();
        row.Editable.Should().BeTrue();
        row.RowTotal.Should().Be(1_950_000);
        row.RoomCode.Should().Be("101");
        grid.Rows.Single(x => x.ReservationRoomId == finalRoom).RowLockReason.Should().Be("FINAL");
        grid.Rows.Single(x => x.ReservationRoomId == hourly).Should().Match<App.Modules.PMS.Application.DTO.ReservationPriceGridRowDTO>(x => x.RowLockReason == "HOURLY" && x.Cells.Count == 0 && !x.Editable);
        grid.FooterByDate.Single(x => x.Date == D.AddDays(-1)).Total.Should().Be(800_000);
        grid.FooterTotal.Should().Be(2_250_000);
    }

    [Fact]
    public async Task B1_LuoiGia_KhongN1_SoLenhSqlKhongTangTheoSoPhongDon()
    {
        int SeedOrder(string reference, int rooms)
        {
            var (reservation, first) = _rig.SeedBooking(reference, checkIn: D.AddHours(14), days: 3);
            var ids = new List<int> { first };
            for (var i = 1; i < rooms; i++)
                ids.Add(_rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 3));
            foreach (var id in ids)
            {
                for (var n = 0; n < 3; n++)
                    _rig.SeedPrice(id, D.AddDays(n), 500_000);
                _rig.SeedTransaction(reservation, id, id, 500_000, "ROOM_DAY", D);
            }

            return reservation;
        }

        var small = SeedOrder("BK-2026-00001", 2);
        var large = SeedOrder("BK-2026-00002", 60);
        var counter = new ReservationSqlCounter();
        var r = _rig.Request(spy: counter);
        (await r.Service.GetPriceGrid(new ReservationRoomSearchCommand { ReservationId = small, PageSize = 100 })).Status.Should().BeTrue();   // làm nóng bộ nhớ đệm khách sạn

        counter.Enabled = true;
        (await r.Service.GetPriceGrid(new ReservationRoomSearchCommand { ReservationId = small, PageSize = 100 })).Data.Rows.Should().HaveCount(2);
        var smallCount = counter.Commands.Count;
        counter.Commands.Clear();
        var big = await r.Service.GetPriceGrid(new ReservationRoomSearchCommand { ReservationId = large, PageSize = 100 });

        big.Data.Rows.Should().HaveCount(60);
        big.Data.Rows.Should().OnlyContain(x => x.Cells.Count == 3 && x.Cells[0].IsPosted);
        counter.Commands.Count.Should().Be(smallCount, "lưới giá đọc theo lô — 60 phòng-đơn không thêm lệnh SQL nào so với 2 (không N+1)");
    }

    [Fact]
    public async Task B6_SearchRooms_DienSoDuFolioCuaPhongDon()
    {
        var (reservation, room) = SeedStay();
        var other = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 1);
        _rig.SeedTransaction(reservation, room, room, 300_000, "ROOM_DAY", D);
        _rig.SeedTransaction(reservation, room, room, -100_000, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(reservation, null, null, -50_000, nature: 1, paymentKind: 1);   // sổ quỹ chung không thuộc phòng-đơn nào

        var rows = (await _rig.Request().Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation })).Data;

        rows.Single(x => x.Id == room).FolioBalance.Should().Be(200_000);
        rows.Single(x => x.Id == other).FolioBalance.Should().Be(0);
    }

    // ═════════════ B2 — sửa giá theo đêm ═════════════

    [Fact]
    public async Task B2_Luu_GiaTay_IsNET_IsManual_NhatKyTungDemKemLyDo_DauPhongDon_ThuTuKhoa()
    {
        var (reservation, room) = SeedStay();
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);
        var r = _rig.Request();
        var logs = _rig.Logs();

        var result = await r.Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), 450_000), (room, D.AddDays(2), 420_000)));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.ChangedNights.Should().Be(2);
        result.Data.Diff.Should().Be(-130_000);
        PriceOf(room, D.AddDays(1)).Should().Be(450_000);
        PriceOf(room, D.AddDays(2)).Should().Be(420_000);
        ManualOf(room, D.AddDays(1)).Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsManual = 1 AND IsNET = 1").Should().Be(2, "giá nhập tay LUÔN đã gồm thuế phí (BR-M06-204)");
        PriceOf(room, D).Should().Be(500_000, "đêm không gửi không đổi");
        (_rig.Logs() - logs).Should().Be(2, "một dòng nhật ký MỖI đêm đổi");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'EditRoomPrice: phòng %{PmsText.RoomMark(room)}: giá%' AND Action LIKE '%lý do ''{Reason}''%' AND ObjectId = '{reservation}'").Should().Be(2);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND UpdatedDate IS NOT NULL").Should().Be(1, "dấu phiên bản mới cho hộp khác đang mở (R-06-04-7)");
        var order = r.Journal.Where(x => x.StartsWith("date:") || x.StartsWith("reservation:") || x.StartsWith("reservationRoom:")).Select(x => x.Split(':')[0]).ToList();
        order.Should().Equal("date", "reservation", "reservationRoom");
    }

    [Fact]
    public async Task B2_DemDaGhiTienPhong_BiLoai_NightLocked_KhongGhiGi()
    {
        var (reservation, room) = SeedStay();
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);
        var r = _rig.Request();
        var logs = _rig.Logs();

        var result = await r.Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D, 450_000), (room, D.AddDays(1), 450_000)));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("NIGHT_LOCKED");
        result.Data.Excluded.Should().ContainSingle(x => x.Date == D && x.Reason == "POSTED").Which.Message.Should().Contain("đã có giao dịch tiền phòng").And.Contain("huỷ giao dịch tiền phòng ở Folio trước khi sửa giá", "dev chốt 2026-12-04: câu nói cách xử lý");
        PriceOf(room, D.AddDays(1)).Should().Be(500_000, "không lưu nửa vời");
        _rig.Logs().Should().Be(logs);
        _rig.Requests().Should().Be(0, "từ chối kèm danh sách KHÔNG lưu theo RequestId");
    }

    [Fact]
    public async Task B2_DemTruocNgayHeThong_BiLoaiPast()
    {
        var (reservation, room) = SeedStay();

        var result = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(-1), 450_000)));

        result.Data.ResultCode.Should().Be("NIGHT_LOCKED");
        result.Data.Excluded.Should().ContainSingle(x => x.Reason == "PAST");
        PriceOf(room, D.AddDays(-1)).Should().Be(500_000);
    }

    [Fact]
    public async Task B2_PhongDonNhomCuoi_ThueGio_NgoaiThoiGianO_BiLoai()
    {
        var (reservation, room) = SeedStay();
        var done = _rig.SeedRoom(reservation, status: 4, checkIn: D.AddHours(14), days: 2);
        _rig.SeedPrice(done, D.AddDays(1), 500_000, status: 4);
        var hourly = _rig.SeedRoom(reservation, status: 1, checkIn: D.AddHours(9), days: 0, rental: 1);
        var r = _rig.Request();

        var preview = await r.Service.PreviewRoomPrices(new EditRoomPricesCommand
        {
            ReservationId = reservation,
            Items =
            [
                new EditRoomPricesItem { ReservationRoomId = done, Nights = [new EditRoomPricesNight { Date = D.AddDays(1), Price = 1 }] },
                new EditRoomPricesItem { ReservationRoomId = hourly, Nights = [new EditRoomPricesNight { Date = D, Price = 1 }] },
                new EditRoomPricesItem { ReservationRoomId = room, Nights = [new EditRoomPricesNight { Date = D.AddDays(9), Price = 1 }] },
            ],
        });

        preview.Status.Should().BeTrue(preview.Message);
        preview.Data.Excluded.Select(x => x.Reason).Should().BeEquivalentTo(["FINAL", "HOURLY", "NOT_IN_STAY"]);
        preview.Data.Changes.Should().BeEmpty();
    }

    [Fact]
    public async Task B2_XemTruoc_LietKeDemBiLoaiVaChenhLech_KhongGhiKhongKhoa()
    {
        var (reservation, room) = SeedStay();
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);
        var r = _rig.Request();
        var logs = _rig.Logs();

        var preview = await r.Service.PreviewRoomPrices(Cmd(reservation, "", EReservationRoomStatus.Booked, (room, D.AddDays(-1), 1), (room, D, 1), (room, D.AddDays(1), 600_000)));

        preview.Status.Should().BeTrue(preview.Message);
        preview.Data.Changes.Should().ContainSingle(x => x.Date == D.AddDays(1) && x.OldPrice == 500_000 && x.NewPrice == 600_000 && x.Source == "MANUAL");
        preview.Data.Excluded.Select(x => x.Reason).Should().BeEquivalentTo(["PAST", "POSTED"]);
        preview.Data.Diff.Should().Be(100_000);
        PriceOf(room, D.AddDays(1)).Should().Be(500_000);
        _rig.Logs().Should().Be(logs);
        r.Journal.Should().NotContain(x => x.StartsWith("date:") || x.StartsWith("reservation:"), "xem trước KHÔNG khoá");
    }

    [Fact]
    public async Task B2_TraLaiBangGia_DatIsManualFalse_GiaVW08_ThieuGiaThiChan()
    {
        var (reservation, room) = SeedStay();
        MarkManual(room, D.AddDays(1), 450_000);
        MarkManual(room, D.AddDays(2), 450_000);
        var r = _rig.Request();
        r.DayPrices.Price = 520_000;
        r.DayPrices.Missing.Add(D.AddDays(2));

        var missing = await r.Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), null), (room, D.AddDays(2), null)));
        missing.Data.ResultCode.Should().Be("THIEU_GIA");
        missing.Data.MissingRate.Should().ContainSingle(x => x.Date == D.AddDays(2));
        PriceOf(room, D.AddDays(1)).Should().Be(450_000);

        var ok = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-2", EReservationRoomStatus.Booked, (room, D.AddDays(1), null)));
        ok.Status.Should().BeTrue(ok.Message);
        ok.Data.Changes.Single().Source.Should().Be("RATE");
        PriceOf(room, D.AddDays(1)).Should().Be(500_000, "FakeDayPriceLookup mới tạo trả 500.000");
        ManualOf(room, D.AddDays(1)).Should().Be(0);
        ManualOf(room, D.AddDays(2)).Should().Be(1);
    }

    [Fact]
    public async Task B2_PhongDonGiaTay_TraLaiHetDem_QuayVeBangGia()
    {
        var (reservation, room) = SeedStay();
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET IsDefaultPrice = 0, Price = 450000 WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsManual = 1 WHERE ReservationRoomId = {room}");
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);

        var partial = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), null)));
        partial.Status.Should().BeTrue(partial.Message);
        _rig.Base.Count($"SELECT IsDefaultPrice FROM \"ReservationRoom\" WHERE Id = {room}").Should().Be(0, "còn đêm giá tay (D-1, D, D+2) ⇒ cờ hiển thị vẫn «giá tay» (đêm thêm về sau LUÔN theo bảng giá — decisions #97)");

        var stamp = _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND UpdatedDate IS NOT NULL");
        stamp.Should().Be(1);
        _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsManual = 0 WHERE ReservationRoomId = {room} AND Date < '{Text(D.AddDays(1))}'");   // đêm quá khứ / đã ghi coi như đã theo bảng giá
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET UpdatedDate = NULL WHERE Id = {room}");
        var all = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-2", EReservationRoomStatus.Booked, (room, D.AddDays(2), null)));
        all.Status.Should().BeTrue(all.Message);
        _rig.Base.Count($"SELECT IsDefaultPrice FROM \"ReservationRoom\" WHERE Id = {room}").Should().Be(1, "không còn đêm giá tay nào ⇒ phòng-đơn quay về bảng giá (decisions #86)");
    }

    [Fact]
    public async Task B2_CungRequestId_GuiLai_ErrDup_KhongGhiLaiNhatKy()
    {
        var (reservation, room) = SeedStay();
        var command = Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), 450_000));
        (await _rig.Request().Service.EditRoomPrices(command)).Status.Should().BeTrue();
        var logs = _rig.Logs();

        var again = await _rig.Request().Service.EditRoomPrices(command);

        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.ChangedNights.Should().Be(1);
        _rig.Logs().Should().Be(logs);
    }

    [Fact]
    public async Task B2_DauPhienBanLech_ErrState_KhongGhiDe_NguoiThuHai()
    {
        var (reservation, room) = SeedStay();
        (await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), 450_000)))).Status.Should().BeTrue();

        // Người thứ hai nạp lưới TRƯỚC lần lưu trên (UpdatedDate còn trống) rồi lưu sau ⇒ ERR-STATE, không ghi đè im lặng.
        var second = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-2", EReservationRoomStatus.Booked, (room, D.AddDays(1), 300_000)));

        second.Status.Should().BeFalse();
        second.Data.ResultCode.Should().Be("ERR-STATE");
        PriceOf(room, D.AddDays(1)).Should().Be(450_000);
    }

    [Fact]
    public async Task B2_DemBiGhiTienPhongSauXemTruoc_LuuBiTuChoiKemDanhSachMoi()
    {
        var (reservation, room) = SeedStay();
        var command = Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D, 450_000));
        (await _rig.Request().Service.PreviewRoomPrices(command)).Data.Changes.Should().ContainSingle();
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);   // thu ngân ghi tiền phòng đêm D trong lúc lễ tân đang sửa

        var result = await _rig.Request().Service.EditRoomPrices(command);

        result.Data.ResultCode.Should().Be("NIGHT_LOCKED");
        result.Data.Excluded.Should().ContainSingle(x => x.Reason == "POSTED");
        PriceOf(room, D).Should().Be(500_000);
    }

    [Fact]
    public async Task B2_LyDo_NgayHeThong_GiaSai_TrungDem_PhongDonDonKhac_BiChan()
    {
        var (reservation, room) = SeedStay();
        var (_, otherRoom) = SeedStay("BK-2026-00002");
        var r = _rig.Request();

        var noReason = Cmd(reservation, "rp-1", EReservationRoomStatus.Booked, (room, D.AddDays(1), 1));
        noReason.Reason = "   ";
        (await r.Service.EditRoomPrices(noReason)).Data.ResultCode.Should().Be("REASON_REQUIRED");

        var wrongDay = Cmd(reservation, "rp-2", EReservationRoomStatus.Booked, (room, D.AddDays(1), 1));
        wrongDay.ExpectedDate = "2026-11-20";
        (await _rig.Request().Service.EditRoomPrices(wrongDay)).Data.ResultCode.Should().Be("ERR-DAY");

        (await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-3", EReservationRoomStatus.Booked, (room, D.AddDays(1), 1.5m)))).Data.ResultCode.Should().Be("PRICE_INVALID");
        (await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-4", EReservationRoomStatus.Booked, (room, D.AddDays(1), 1), (room, D.AddDays(1), 2)))).Data.ResultCode.Should().Be("INPUT_INVALID");
        var foreign = await _rig.Request().Service.EditRoomPrices(Cmd(reservation, "rp-5", EReservationRoomStatus.Booked, (otherRoom, D.AddDays(1), 1)));
        foreign.Status.Should().BeFalse();
        foreign.Message.Should().Be(ReservationPriceGridRules.MsgRoomNotInReservation);
        PriceOf(otherRoom, D.AddDays(1)).Should().Be(500_000);
    }

    // ═════════════ IsManual — R-06-04-16 bỏ qua đêm giá tay; F-06-02 / F-06-04 ghi IsManual ═════════════

    [Fact]
    public async Task R_06_04_16_DoiNhom_BoQuaDemGiaTay_TinhLaiDemBangGia_CungPhongDon()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 3);
        for (var i = 0; i < 3; i++)
            _rig.SeedPrice(room, D.AddDays(i), 400_000);
        MarkManual(room, D.AddDays(1), 350_000);
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "DN"), ("Name", "Doanh nghiệp"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner = _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "DN1"), ("Name", "Doanh nghiệp 1"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;

        var result = await r.Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = partner, PartnerGroupId = group, Reason = "đổi hợp đồng", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "pg-1",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        PriceOf(room, D).Should().Be(650_000);
        PriceOf(room, D.AddDays(2)).Should().Be(650_000);
        PriceOf(room, D.AddDays(1)).Should().Be(350_000, "đêm giá tay giữ nguyên (R-06-04-16 ĐỔI 2026-12-03)");
    }

    [Fact]
    public async Task F_06_02_TaoDonGiaTay_GhiIsManual_ThemPhongGiaTay_GhiIsManual()
    {
        var command = _rig.Create();
        command.Lines![0].UseManualPrice = true;
        command.Lines[0].ManualPrice = 700_000;
        command.Lines[0].ManualPriceReason = "Khách quen";
        var created = await _rig.Request().Service.CreateReservation(command, true);
        created.Status.Should().BeTrue(created.Message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsManual = 1").Should().Be(2, "mọi đêm của dòng giá tay là đêm giá tay");

        var plain = await _rig.Request().Service.CreateReservation(_rig.Create(requestId: "req-2"), true);
        plain.Status.Should().BeTrue(plain.Message);
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsManual = 0").Should().Be(2, "đêm theo bảng giá không đánh dấu");
    }

    // ═════════════ B3 — tiền của đơn · B4 — tab Thanh toán ═════════════

    private (int Reservation, int Room) SeedMoney()
    {
        var (reservation, room) = SeedStay(roomId: _rig.Room101);
        _rig.SeedTransaction(reservation, room, room, 500_000, "ROOM_DAY", D);                              // tiền phòng đêm D
        _rig.SeedTransaction(reservation, room, room, -300_000, nature: 1, paymentKind: 0);                  // thanh toán
        _rig.SeedTransaction(reservation, null, null, -200_000, nature: 1, paymentKind: 1);                  // cọc ở sổ quỹ chung
        _rig.SeedTransaction(reservation, room, room, 50_000, nature: 1, paymentKind: 2);                    // hoàn tiền (lưu dương)
        var cancelled = _rig.SeedTransaction(reservation, room, room, -100_000, nature: 1, paymentKind: 0, page: 100);
        var reversal = _rig.SeedTransaction(reservation, room, room, 100_000, nature: 1, paymentKind: 0, page: 100);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET ReferentType = 1, ReferentId = {cancelled} WHERE Id = {reversal}");
        return (reservation, room);
    }

    [Fact]
    public async Task B3_TienCuaDon_KhopCongThucFolio_SoDuVW06()
    {
        var (reservation, _) = SeedMoney();
        var r = _rig.Request();

        var money = (await ReservationDetailFactory.Detail(r).GetMoneySummary(reservation)).Data;

        money.RoomPlanned.Should().Be(2_000_000);
        money.RoomPosted.Should().Be(500_000);
        money.RoomNotPosted.Should().Be(1_500_000, "3 đêm chưa có tiền phòng");
        money.PaidNet.Should().Be(450_000, "300.000 + 200.000 − 50.000; cặp huỷ trang 100 tự triệt tiêu");
        money.PaymentTotal.Should().Be(300_000);
        money.DepositTotal.Should().Be(200_000);
        money.RefundTotal.Should().Be(50_000);
        money.PartnerDebtTotal.Should().Be(0);
        money.Balance.Should().Be((await r.BalanceView.GetOrderBalanceAsync(reservation))!.Balance).And.Be(50_000);
        money.ExpectedToCollect.Should().Be(1_550_000);
    }

    [Fact]
    public async Task B4_GiaoDich_MoiFolio_DichVuVaThanhToan_DongHuyGanCo_AnDongDaoDau()
    {
        var (reservation, _) = SeedMoney();
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        var all = (await detail.GetTransactions(reservation)).Data;
        var payments = all.Items.Where(x => x.Nature == 1).ToList();
        payments.Should().HaveCount(4, "3 hiệu lực + 1 đã huỷ; dòng đảo dấu KHÔNG hiện");
        payments.Should().ContainSingle(x => x.IsCancelled && x.Page == 100);
        all.Items.Should().Contain(x => x.Nature == 0, "tab Giao dịch có cả dịch vụ");
        all.Folios.Select(x => x.Key).Should().StartWith(0).And.OnlyHaveUniqueItems();
        all.Folios.Should().Contain(x => x.RoomCode == "101");
        all.Items.Should().OnlyContain(x => all.Folios.Any(f => f.Key == x.FolioKey), "mọi dòng thuộc một Folio trả kèm");
        all.Items.Where(x => !x.IsCancelled).Sum(x => x.Total).Should().Be((await _rig.Request().BalanceView.GetOrderBalanceAsync(reservation))!.Balance, "cộng dòng hiệu lực = số dư đơn");
        all.Truncated.Should().BeFalse();
    }

    [Fact]
    public async Task B4_GiaoDich_TraThueSuatVaTyLePhiPhucVu_CuaTungDong()
    {
        var (reservation, room) = SeedMoney();
        var minibar = _rig.SeedTransaction(reservation, room, room, 100_000);                                // dịch vụ thứ hai, tỷ lệ KHÁC dòng tiền phòng
        _rig.Base.Execute($"UPDATE \"Transaction\" SET TaxRate = '8.5', ServiceRate = '5.0' WHERE ReservationId = {reservation} AND Nature = 0 AND Id <> {minibar}");
        _rig.Base.Execute($"UPDATE \"Transaction\" SET TaxRate = '10.0', ServiceRate = '0.0' WHERE Id = {minibar}");
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        var items = (await detail.GetTransactions(reservation)).Data.Items;

        var services = items.Where(x => x.Nature == 0).ToList();
        services.Should().HaveCount(2);
        var second = services.Single(x => x.Id == minibar);
        (second.TaxRate, second.ServiceRate).Should().Be((10m, 0m), "tỷ lệ của ĐÚNG dòng đó, không chép từ dòng khác");
        var first = services.Single(x => x.Id != minibar);
        (first.TaxRate, first.ServiceRate).Should().Be((8.5m, 5m), "tab Giao dịch ghi phần trăm thuế / phí của dòng dịch vụ, giữ số lẻ (dev 2026-12-25)");
        items.Where(x => x.Nature == 1).Should().NotBeEmpty().And.OnlyContain(x => x.TaxRate == 0 && x.ServiceRate == 0, "thanh toán không có thuế / phí");
    }

    [Fact]
    public async Task B3_B4_DonKhachSanKhac_KhongTonTai()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        (await detail.GetMoneySummary(reservation)).Message.Should().Be(ReservationRules.MsgNotFound);
        (await detail.GetTransactions(reservation)).Message.Should().Be(ReservationRules.MsgNotFound);
        (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation }, true, true)).Message.Should().Be(ReservationRules.MsgNotFound);
    }

    // ═════════════ B5 — lịch sử gộp ═════════════

    [Fact]
    public async Task B5_LichSu_GopBaNguon_LocLoai_LocPhong_TaiThemKhongTrungKhongSot_TheoQuyen()
    {
        var (reservation, room) = SeedStay(roomId: _rig.Room101);
        var other = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 1);
        var t0 = D.AddHours(8);
        SeedLog(reservation, $"Create: tạo đơn BK-2026-00001 gồm 2 phòng-đơn ('Theo ngày'), đối tác 'Khách lẻ'", t0);
        for (var i = 0; i < 3; i++)   // ba dòng CÙNG thời điểm (AddLogsAsync ghi một lần) — con trỏ phải phân biệt theo Id
            SeedLog(reservation, $"EditRoomPrice: phòng-đơn {room}: giá {ReservationRules.ShowDate(D.AddDays(i))}: '500,000' → '450,000' (giá tay, đã gồm thuế phí), lý do '{Reason}'", t0.AddHours(1));
        SeedLog(reservation, $"ChangeRoom: phòng-đơn {room} của đơn BK-2026-00001: RoomId: '101' → '102'", t0.AddHours(2));
        SeedLog(reservation, $"EditRoom: phòng-đơn {other}: Adults: '1' → '2'", t0.AddHours(3));
        _rig.Base.SeedRaw("RoomMoveHistory", ("ReservationRoomId", room), ("HotelId", 1), ("FromRoomId", _rig.Room101), ("ToRoomId", _rig.Room102), ("MovedDate", Text(t0.AddHours(2))),
            ("Reason", "Khách đổi ý"), ("CreatedDate", Text(t0.AddHours(2))), ("CreatedUser", ReservationRig.ActorId));
        var batch = _rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", "M06-BATCH_CHECKIN"), ("Status", 3), ("ReservationId", reservation), ("CreatedDate", Text(t0.AddHours(4))), ("CreatedUser", ReservationRig.ActorId));
        _rig.Base.SeedRaw("BatchOperationItem", ("BatchId", batch), ("ItemNo", 1), ("TargetId", other), ("Result", 1));
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        var first = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Take = 3 }, true, true)).Data;
        first.Items.Select(x => x.Kind).Should().Equal("BATCH", "LOG", "MOVE");
        first.Items[0].BatchId.Should().Be(batch);
        first.Items[2].Should().Match<App.Modules.PMS.Application.DTO.ReservationHistoryItemDTO>(x => x.Reason == "Khách đổi ý" && x.RoomLabel == "P.101" && x.Detail == "P.101 → P.102");
        first.HasMore.Should().BeTrue();
        var keys = first.Items.Select(x => x.Key).ToList();
        string? cursor = first.NextCursor;
        while (cursor is not null)
        {
            var next = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Take = 2, Cursor = cursor }, true, true)).Data;
            keys.AddRange(next.Items.Select(x => x.Key));
            cursor = next.NextCursor;
        }

        keys.Should().HaveCount(7, "1 lô + 1 EditRoom + 1 đổi phòng + 3 giá + 1 tạo đơn; dòng nhật ký ChangeRoom không lặp mục đổi phòng").And.OnlyHaveUniqueItems();

        var prices = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Kinds = "PRICE" }, true, true)).Data.Items;
        prices.Should().HaveCount(3).And.OnlyContain(x => x.Kind == "PRICE" && x.Title == "Sửa giá theo đêm" && x.Reason == Reason && x.ReservationRoomId == room);
        prices[0].Changes.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.ReservationHistoryChangeDTO>(c => c.OldValue == "500,000" && c.NewValue == "450,000" && c.Label.StartsWith("Giá đêm"));

        var byRoom = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, ReservationRoomId = other }, true, true)).Data.Items;
        byRoom.Select(x => x.Kind).Should().BeEquivalentTo(["BATCH", "LOG"]);

        var noLog = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation }, canReadLog: false, canReadBatch: false)).Data;
        noLog.Items.Should().OnlyContain(x => x.Kind == "MOVE");
        noLog.AllowedKinds.Should().Equal("MONEY", "MOVE");
        (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, Kinds = "XYZ" }, true, true)).Status.Should().BeFalse();
    }

    [Fact]
    public async Task B5_LichSu_DongCuVaMoi_CungDon_LocPhongThayCaHai()
    {
        var (reservation, room) = SeedStay(roomId: _rig.Room101);
        var other = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 1);
        var t0 = D.AddHours(8);
        var oldLine = SeedLog(reservation, $"EditRoom: phòng-đơn {room}: Adults: '1' → '2'", t0);
        var newLine = SeedLog(reservation, $"EditRoom: phòng 101 {PmsText.RoomMark(room)}: Người lớn: '2' → '3'", t0.AddHours(1));
        SeedLog(reservation, $"EditRoom: phòng 102 {PmsText.RoomMark(other)}: Người lớn: '1' → '2'", t0.AddHours(2));
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        var items = (await detail.GetHistory(new ReservationHistoryQuery { ReservationId = reservation, ReservationRoomId = room }, true, true)).Data.Items;

        items.Where(x => x.Kind == "LOG").Should().HaveCount(2, $"dòng {oldLine} (dạng cũ) và dòng {newLine} (dạng mới) cùng một phòng")
            .And.OnlyContain(x => x.ReservationRoomId == room && !x.Detail!.Contains("[#", StringComparison.Ordinal));
        items.SelectMany(x => x.Changes).Select(x => x.NewValue).Should().BeEquivalentTo(["2", "3"]);
    }

    [Fact]
    public void B5_TachCauNhatKy_HanhDong_PhongDon_ThayDoi_LyDo()
    {
        var (action, room, _, changes, reason) = ReservationHistoryRules.ParseLog("ChangePartner: đơn BK-2026-00001: PartnerId: 'A' → 'B', lý do 'đổi hợp đồng'");
        action.Should().Be("ChangePartner");
        room.Should().BeNull();
        reason.Should().Be("đổi hợp đồng");
        changes.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.ReservationHistoryChangeDTO>(c => c.Field == "PartnerId" && c.Label == "Đối tác" && c.OldValue == "A" && c.NewValue == "B");

        var (other, otherRoom, detail, none, noReason) = ReservationHistoryRules.ParseLog("câu tự do không theo mẫu");
        other.Should().Be("Khác");
        otherRoom.Should().BeNull();
        detail.Should().Be("câu tự do không theo mẫu");
        none.Should().BeEmpty();
        noReason.Should().BeNull();
        ReservationHistoryRules.TryParseCursor("abc", out _).Should().BeFalse();
    }

    [Fact]
    public void LuatKhoaO_ThuTu_DaGhi_TruocNgay_NhomCuoi_ThueGio()
    {
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkout, ERentalType.Day, D.AddDays(-1), D, posted: true).Should().Be("POSTED");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkout, ERentalType.Day, D.AddDays(-1), D, posted: false).Should().Be("PAST");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkout, ERentalType.Day, D, D, posted: false).Should().Be("FINAL");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Booked, ERentalType.Hour, D, D, posted: false).Should().Be("HOURLY");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Checkin, ERentalType.Day, D, D, posted: false).Should().Be("NONE");
        ReservationPriceGridRules.CellLock(EReservationRoomStatus.Booked, ERentalType.Day, D.AddDays(3), null, posted: false).Should().Be("PAST", "chưa có ngày hệ thống ⇒ khoá (fail-closed)");
        ReservationPriceGridRules.PriceValid(9_999_999_999_999m).Should().BeTrue();
        ReservationPriceGridRules.PriceValid(10_000_000_000_000m).Should().BeFalse();
        ReservationPriceGridRules.PriceValid(-1).Should().BeFalse();
    }
}
