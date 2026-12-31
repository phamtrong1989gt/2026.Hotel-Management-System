using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Các ca soát: quay lại nội dung cũ, áp dở rồi thử lại, hai phiên bản áp đồng thời, giữ đơn khi lỗi, ngày nhận đã qua, huỷ bị chặn.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderFixTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static HotelLinkBooking B(string type = "New", int quantity = 1, decimal rate = 1_000_000m, int nights = 2, int arrivalOffset = 1)
        => ChannelOrderRig.Booking(type: type, quantity: quantity, rate: rate, nights: nights, arrivalOffset: arrivalOffset);

    private long Priced(decimal price) => _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsEffective = 1 AND CAST(Price AS REAL) = {price:0}");

    private void Expect(EChannelOrderStatus status, string? reason = null)
    {
        var order = _rig.Order();
        (order.Status, order.ReasonCode).Should().Be((status, reason), order.ReasonMessage);
    }

    /// <summary>Loại phòng thứ hai «SUITE» có <paramref name="rooms"/> phòng.</summary>
    private (int Zone, int Floor, int Type) Suite(int rooms)
    {
        var (zone, floor, type) = _rig.Rig.Base.SeedBasics(1, "S");
        for (var i = 1; i <= rooms; i++)
            _rig.Rig.Base.SeedRoom(1, zone, floor, type, $"S0{i}");
        var side = _rig.Side();
        side.Reservation.Db.Add(new ChannelRoomMap { HotelId = 1, ChannelRoomCode = "SUITE", RoomTypeId = type, CreatedDate = ReservationRig.Today });
        side.Reservation.Db.SaveChanges();
        return (zone, floor, type);
    }

    private long Booked(int type) => _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 1 AND RoomTypeId = {type}");

    private static HotelLinkBooking WithSuite(int suites, string type = "Modified")
    {
        var booking = ChannelOrderRig.Booking(type: type);
        var line = ChannelOrderRig.Booking(quantity: suites, room: "SUITE").Rooms![0];
        booking.Rooms!.Add(line);
        return booking;
    }

    [Fact]
    public async Task SuaQuayVeBanCu_ApLai_KeoThemKhongSinhDong()
    {
        var a = B("Modified");
        var b = B("Modified", rate: 900_000m);
        await _rig.Pull(B());
        await _rig.Pull(a);
        await _rig.Pull(b);
        Priced(900_000m).Should().Be(2);

        await _rig.Pull(a);

        Expect(EChannelOrderStatus.Applied);
        Priced(1_000_000m).Should().Be(2, "khách sửa quay lại giá cũ");
        var rows = _rig.Orders();
        await _rig.Pull(a);
        await _rig.Pull(a);
        _rig.Orders().Should().Be(rows);
    }

    [Fact]
    public async Task DanhSachTraCaLichSu_LapBaLuot_VanDungOBanCuoi()
    {
        var b = B("Modified", rate: 900_000m);
        var c = B("Modified", rate: 800_000m);
        for (var i = 0; i < 3; i++)
            await _rig.Pull(b, c);

        _rig.Orders().Should().Be(2);
        Priced(800_000m).Should().Be(2);
        Priced(900_000m).Should().Be(0);
    }

    [Fact]
    public async Task ApSuaDoDang_ThuLai_DuPhong()
    {
        var suite = Suite(1);
        await _rig.Pull(B(quantity: 2));

        await _rig.Pull(WithSuite(2));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.Partial);
        _rig.Order().ReasonMessage.Should().Contain("thiếu 1 phòng");
        _rig.Rig.Base.SeedRoom(1, suite.Zone, suite.Floor, suite.Type, "S02");
        await _rig.Side().Service.Retry(new() { Id = _rig.Order().Id });

        Expect(EChannelOrderStatus.Applied);
        (Booked(_rig.Rig.Type), Booked(suite.Type)).Should().Be((1, 2));
    }

    [Fact]
    public async Task ApSuaDoDang_NhanVienHuyBot_ThuLai_VanDuPhong()
    {
        var suite = Suite(1);
        await _rig.Pull(B(quantity: 2));
        await _rig.Pull(WithSuite(2));
        _rig.Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 5 WHERE RoomTypeId = {suite.Type}");
        _rig.Rig.Base.SeedRoom(1, suite.Zone, suite.Floor, suite.Type, "S02");

        await _rig.Side().Service.Retry(new() { Id = _rig.Order().Id });

        Expect(EChannelOrderStatus.Applied);
        (Booked(_rig.Rig.Type), Booked(suite.Type)).Should().Be((1, 2));
    }

    [Theory]
    [InlineData("New")]
    [InlineData("Modified")]
    public async Task KhongDienThoaiLanEmail_VanVaoDatPhong(string type)
    {
        HotelLinkBooking NoContact(string kind, decimal rate)
        {
            var booking = B(kind, rate: rate);
            booking.Guests = new HotelLinkGuest { FirstName = "An", LastName = "Trần" };
            return booking;
        }

        await _rig.Pull(NoContact("New", 1_000_000m));
        if (type == "Modified")
            await _rig.Pull(NoContact(type, 900_000m));

        Expect(EChannelOrderStatus.Applied);
        _rig.Rig.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task HuyVeKhiDonMoiDangAp_CuoiCungDatPhongBiHuy()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PartnerId = NULL");
        await _rig.Pull(B());
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET PartnerId = {_rig.Rig.Partner}");
        var id = _rig.Order().Id;
        var side = _rig.Side(wrap: inner => new Hooked(inner) { BeforeCreate = async () => await _rig.Pull(B("Cancelled")) });
        (await side.Applier.ClaimAsync(id, [EChannelOrderStatus.NeedAction], 1, true)).Should().BeTrue();

        await side.Applier.ApplyClaimedAsync(id, 1, null);
        await _rig.Side().Applier.ApplyDueAsync(null);

        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(0);
        Expect(EChannelOrderStatus.Applied);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ApDuHetPhong_GapLoiTam_TraVeChoNguoi(bool busy)
    {
        await _rig.Pull(B(quantity: 3));
        var id = _rig.Order().Id;
        var fail = new ChannelReservationGatewayResult { Code = busy ? ChannelReservationGatewayCodes.Busy : ChannelReservationGatewayCodes.SystemError, Retryable = !busy };
        var side = _rig.Side(wrap: inner => new Hooked(inner) { CreateResult = fail });

        var result = await side.Service.ApplyOverbook(new() { Id = id, Reason = "đồng ý" });

        result.Data!.ReasonMessage.Should().Be(ChannelOrderReasons.MsgPressAgain);
        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.NoRooms);
        _rig.Order().NextAttemptAt.Should().BeNull();
        _rig.Count("SELECT COUNT(*) FROM \"ChannelOrderEvent\" WHERE Action = 'OVERBOOK'").Should().Be(0);
    }

    [Fact]
    public async Task ApDuHetPhong_BanSuaChuaTungCoDatPhong_DiDuongTao()
    {
        await _rig.Pull(B("Modified", quantity: 3));
        (await _rig.Side().Service.GetById(_rig.Order().Id)).Data!.CanOverbook.Should().BeTrue();

        await _rig.Side().Service.ApplyOverbook(new() { Id = _rig.Order().Id, Reason = "đồng ý" });

        Expect(EChannelOrderStatus.Applied);
        _rig.BookedRooms().Should().Be(3);
    }

    [Fact]
    public async Task GhiHopThuHong_ChuaCoiLaDaKeoXongLanDau()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnectionState\" SET FirstLivePullDone = 0");
        _rig.Rig.Base.Execute("CREATE TRIGGER hong BEFORE INSERT ON \"ChannelOrderEvent\" BEGIN SELECT RAISE(ABORT, 'hong'); END");

        await _rig.Pull(B());

        _rig.Orders().Should().Be(0, "dòng đơn, sự kiện và thay bản cũ trong một giao dịch");
        _rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE FirstLivePullDone = 1").Should().Be(0);
        _rig.Link.Acked.Should().BeEmpty();
    }

    [Fact]
    public async Task GanDatPhongHong_DonGiuNguyen_JobKhongTuAp()
    {
        await _rig.Pull(B(quantity: 3));
        var id = _rig.Order().Id;
        var side = _rig.Side(wrap: inner => new Hooked(inner) { LinkThrows = true });

        var result = await side.Service.MarkHandled(new() { Id = id, Reason = "đã đặt tay", BookingCode = "BK" });

        result.Status.Should().BeFalse();
        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.NoRooms);
        _rig.Order().NextAttemptAt.Should().BeNull();
        await _rig.Side().Applier.ApplyDueAsync(null);
        _rig.Rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task DonDangOKhongDoiNgayNhan_VanSuaDuoc_DoiVeQuaKhuThiDeNguoiLam()
    {
        await _rig.Pull(B(nights: 4));
        _rig.Rig.Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{ReservationRig.Text(ReservationRig.Today.AddDays(2))}' WHERE HotelId = 1");

        await _rig.Pull(B("Modified", quantity: 2, nights: 4, rate: 900_000m));

        Expect(EChannelOrderStatus.Applied);
        _rig.BookedRooms().Should().Be(2);

        await _rig.Pull(B("Modified", quantity: 2, nights: 4, arrivalOffset: 0));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.PastArrival);
    }

    [Fact]
    public async Task DonMoiNgayNhanDaQua_LyDoRieng_VaBaoDaNhan()
    {
        await _rig.Pull(B(arrivalOffset: -1));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.PastArrival);
        _rig.Order().ReasonMessage.Should().Be(ChannelOrderReasons.MsgPastArrival);
        _rig.Rig.Reservations().Should().Be(0);
        _rig.Link.Acked.Should().Equal("HL-1");
    }

    [Fact]
    public async Task MacDinhDaChonBiNgung_ThieuCauHinh()
    {
        _rig.Rig.Base.Execute($"UPDATE \"Partner\" SET Status = 0 WHERE Id = {_rig.Rig.Partner}");

        await _rig.Pull(B());

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.MissingDefaults);
    }

    [Fact]
    public async Task BanChayThu_KhongThayDonThatDangVuong()
    {
        await _rig.Pull(B(quantity: 3));
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET Mode = {(int)EChannelMode.Test}");

        await _rig.Pull(B("Modified", quantity: 1));

        _rig.Orders(EChannelOrderStatus.NeedAction).Should().Be(1);
        _rig.Orders(EChannelOrderStatus.TestOnly).Should().Be(1);
    }

    [Fact]
    public async Task DaBoQua_KenhSua_HoiLaiNguoi_ThuLaiThiAp_HuyThiApNhuThuong()
    {
        await _rig.Pull(B(quantity: 3));
        await _rig.Side().Service.Ignore(new() { Id = _rig.Order().Id, Reason = "đơn thử" });
        _rig.Link.Acked.Clear();

        await _rig.Pull(B("Modified"));

        Expect(EChannelOrderStatus.NeedAction, ChannelOrderReasons.IgnoredBefore);
        _rig.Rig.Reservations().Should().Be(0);
        _rig.Link.Acked.Should().Equal("HL-1");
        await _rig.Side().Service.Retry(new() { Id = _rig.Order().Id });
        Expect(EChannelOrderStatus.Applied);

        await _rig.Pull(B("Cancelled"));
        Expect(EChannelOrderStatus.Applied);
        _rig.BookedRooms().Should().Be(0);
    }

    [Theory]
    [InlineData(0, null, true)]
    [InlineData(1, null, true)]
    public void DonConChoAp_ChuaBaoDaNhan(int attempts, DateTime? next, bool holds)
        => ChannelOrderRules.HoldsAck(new App.Modules.PMS.Domain.ChannelOrder { Status = EChannelOrderStatus.Pending, Attempts = attempts, NextAttemptAt = next }).Should().Be(holds);

    [Theory]
    [InlineData(1, ChannelOrderReasons.BillBalance)]
    [InlineData(2, ChannelOrderReasons.Partial)]
    public async Task HuyBiChanDoBill(int quantity, string reason)
    {
        await _rig.Pull(B(quantity: quantity));
        var reservation = (int)_rig.Count("SELECT Id FROM \"Reservation\"");
        var room = (int)_rig.Count("SELECT MAX(Id) FROM \"ReservationRoom\"");
        _rig.Rig.SeedTransaction(reservation, room, room, 100_000m);

        await _rig.Pull(B("Cancelled", quantity: quantity));

        Expect(EChannelOrderStatus.NeedAction, reason);
        _rig.BookedRooms().Should().Be(1);
    }

    [Fact]
    public async Task SuaKeoDaiTrungLich_BoXepPhong_CoDongLichSu()
    {
        await _rig.Pull(B());
        _rig.Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {_rig.Rig.Room101}");
        _rig.Rig.SeedBooking("BK-SAU", _rig.Rig.Room101, checkIn: ReservationRig.Today.AddDays(3).AddHours(14), days: 1);

        await _rig.Pull(B("Modified", nights: 3));

        Expect(EChannelOrderStatus.Applied);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 1 AND RoomId IS NULL").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"ChannelOrderEvent\" WHERE Note LIKE '%cần xếp lại%'").Should().Be(1);
    }

    [Fact]
    public async Task SuaDoiLoaiPhong_HuyCuThemMoi_CoDongLichSu()
    {
        var suite = Suite(1);
        await _rig.Pull(B());

        await _rig.Pull(ChannelOrderRig.Booking(type: "Modified", room: "SUITE"));

        Expect(EChannelOrderStatus.Applied);
        (Booked(_rig.Rig.Type), Booked(suite.Type)).Should().Be((0, 1));
        _rig.Count("SELECT COUNT(*) FROM \"ChannelOrderEvent\" WHERE Note LIKE 'Đã thêm một phòng loại%'").Should().Be(1);
    }

    [Fact]
    public async Task BaoDaNhanHong_LuotSauBaoLai()
    {
        _rig.Link.AckError = HotelLinkErrorKind.TamThoi;
        await _rig.Pull(B());
        _rig.Order().AckState.Should().Be(EChannelAckState.Waiting);

        _rig.Link.AckError = null;
        await _rig.Pull();

        _rig.Link.Acked.Should().Equal("HL-1");
        _rig.Order().AckState.Should().Be(EChannelAckState.Acked);
    }

    [Fact]
    public async Task QuaSoDem_VuotGioiHan_NgayGiaTrung_KhongHopLe_GiaBang0_ThieuGia()
    {
        var doubled = ChannelOrderRig.Booking("HL-TRUNG");
        doubled.Rooms![0].RoomRate!.RatePerNights!.Add(doubled.Rooms[0].RoomRate!.RatePerNights![0]);

        await _rig.Pull(ChannelOrderRig.Booking("HL-DAI", nights: ReservationRules.MaxStayNights + 1), doubled, ChannelOrderRig.Booking("HL-0", rate: 0));

        _rig.Order("HL-DAI").ReasonCode.Should().Be(ChannelOrderReasons.OverLimit, _rig.Order("HL-DAI").ReasonMessage);
        _rig.Order("HL-TRUNG").ReasonCode.Should().Be(ChannelOrderReasons.InvalidData, _rig.Order("HL-TRUNG").ReasonMessage);
        _rig.Order("HL-0").ReasonCode.Should().Be(ChannelOrderReasons.MissingPrice, _rig.Order("HL-0").ReasonMessage);
    }

    [Fact]
    public async Task DatPhongDaTaoMaHopThuChuaGhi_ApLaiKhongNhanDoi()
    {
        await _rig.Pull(B());
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL, ReservationId = NULL");

        await _rig.Side().Applier.ApplyDueAsync(null);

        Expect(EChannelOrderStatus.Applied);
        _rig.Order().ReservationId.Should().NotBeNull();
        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(1);
        _rig.Rig.Prices().Should().Be(2);
    }

    [Fact]
    public async Task TatCongTacGiuaLo_DonSauKhongGhi()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PartnerId = NULL");
        await _rig.Pull(B(), ChannelOrderRig.Booking("HL-2", arrivalOffset: 10));
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET PartnerId = {_rig.Rig.Partner}");
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL");
        var side = _rig.Side(wrap: inner => new Hooked(inner)
        {
            BeforeCreate = () => { _rig.Rig.Base.Execute("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0"); return Task.CompletedTask; },
        });

        await side.Applier.ApplyDueAsync(null);

        _rig.Orders(EChannelOrderStatus.Pending).Should().Be(1);
        _rig.Rig.Reservations().Should().Be(1);
    }

    /// <summary>Cổng thật có chèn lỗi / việc xen giữa.</summary>
    internal sealed class Hooked(IChannelReservationGateway inner) : IChannelReservationGateway
    {
        public Func<Task>? BeforeCreate { get; set; }

        public ChannelReservationGatewayResult? CreateResult { get; set; }

        public bool LinkThrows { get; set; }

        public Task<List<ChannelReservationGatewayReference>> FindByOnlineCodeAsync(string onlineCode, CancellationToken ct = default) => inner.FindByOnlineCodeAsync(onlineCode, ct);

        public async Task<ChannelReservationGatewayResult> CreateAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default)
        {
            if (BeforeCreate is { } hook)
            {
                BeforeCreate = null;
                await hook();
            }

            return CreateResult ?? await inner.CreateAsync(request, ct);
        }

        public Task<string?> ReferenceOfAsync(int reservationId, CancellationToken ct = default) => inner.ReferenceOfAsync(reservationId, ct);

        public Task<ChannelReservationGatewayResult> ModifyAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default) => inner.ModifyAsync(request, ct);

        public Task<ChannelReservationGatewayResult> CancelAsync(string onlineCode, string version, CancellationToken ct = default) => inner.CancelAsync(onlineCode, version, ct);

        public Task<ChannelReservationGatewayResult> LinkAsync(string onlineCode, string version, string bookingReference, CancellationToken ct = default)
            => LinkThrows ? throw new InvalidOperationException("hỏng giả") : inner.LinkAsync(onlineCode, version, bookingReference, ct);
    }
}
