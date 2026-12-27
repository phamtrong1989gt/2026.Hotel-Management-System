using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI hai phần đọc thêm cho giao diện (dev 2026-12-09): (1) phần Folio của danh sách chọn đơn — mã phòng, Folio còn nợ CHỈ khi số dư gộp đang che, Id khách sạn khác bị bỏ qua;
/// (2) số tồn của hộp Thêm dịch vụ — kho của dịch vụ (trống ⇒ Kho chính), tại ngày hệ thống, sản phẩm không theo dõi kho để trống.
/// </summary>
public sealed class FolioListSummaryTests : IDisposable
{
    private const string Stamp = "2026-11-20 00:00:00";

    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private int Room(string code)
        => _rig.Base.SeedRaw("Room", ("HotelId", 1), ("ZoneId", 0), ("FloorId", 0), ("RoomTypeId", 0), ("Code", code), ("HousekeepingStatus", 0), ("Order", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private void Assign(int reservationRoom, int room)
        => _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET \"RoomId\" = {room} WHERE \"Id\" = {reservationRoom}");

    private int Warehouse(string code)
        => _rig.Base.SeedRaw("Warehouse", ("HotelId", 1), ("Code", code), ("Name", code), ("IsActive", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private void Movement(int product, int warehouse, int type, string quantity, DateTime day)
        => _rig.Base.SeedRaw("StockMovement", ("HotelId", 1), ("ProductId", product), ("WarehouseId", warehouse), ("Type", type), ("Quantity", quantity), ("Date", FolioRig.Text(day)), ("CreatedDate", Stamp), ("CreatedUser", 0));

    [Fact]
    public async Task OrderSummaries_MaPhongDaGan_FolioNoBiSoGopChe_BoTrangHuy()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        var cancelledRoom = _rig.SeedRoom(_rig.Reservation, status: 2);
        Assign(second, Room("205"));
        Assign(_rig.Room, Room("103"));
        Assign(cancelledRoom, Room("999"));
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 300_000m);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, -500_000m, nature: 1, paymentKind: 1);    // MAIN thừa cọc
        _rig.SeedTransaction(_rig.Reservation, second, _rig.WaterService, 900_000m, page: 100);                    // trang huỷ — không tính

        var response = await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery { ReservationIds = [_rig.Reservation] });

        response.Status.Should().BeTrue(response.Message);
        var row = response.Data.Should().ContainSingle().Which;
        row.RoomCodes.Should().Equal("103", "205");
        (row.HiddenOwingCount, row.HiddenOwingAmount).Should().Be((1, 300_000m));
    }

    [Fact]
    public async Task OrderSummaries_HaiPhongDonCungMotPhong_GopMa_KhongTinhLaChuaGan()
    {
        var shared = Room("101");
        var second = _rig.SeedRoom(_rig.Reservation, status: 1);   // đợt sau cùng phòng (CSDL chỉ cấm hai phòng-đơn cùng ĐANG Ở một phòng)
        _rig.SeedRoom(_rig.Reservation, status: 1);
        Assign(_rig.Room, shared);
        Assign(second, shared);

        var response = await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery { ReservationIds = [_rig.Reservation] });

        var row = response.Data.Should().ContainSingle().Which;
        row.RoomCodes.Should().Equal("101");
        row.UnassignedRooms.Should().Be(1, "chỉ phòng của đơn thứ ba chưa gán số");
    }

    [Fact]
    public async Task OrderSummaries_DonHuyHetPhong_TinhMoiPhongKeCaChuaGan()
    {
        var booking = _rig.SeedOtherBooking(1, "BK-HUY");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET \"Status\" = 2 WHERE \"Id\" = {booking.Room}");   // huỷ, đã gán 301
        Assign(booking.Room, Room("301"));
        _rig.SeedRoom(booking.Reservation, status: 2);   // huỷ, chưa gán
        _rig.SeedRoom(booking.Reservation, status: 0);   // không đến, chưa gán

        var response = await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery { ReservationIds = [booking.Reservation] });

        var row = response.Data.Should().ContainSingle().Which;
        row.RoomCodes.Should().Equal(new[] { "301" }, "hết phòng còn hiệu lực ⇒ lấy mọi phòng của đơn của đơn, đơn huỷ vẫn hiện được số phòng");
        row.UnassignedRooms.Should().Be(2);
    }

    [Fact]
    public async Task OrderSummaries_CoPhongConHieuLuc_ChuaGanDaHuyBoQua_PhongDaTraVanTinh()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET \"Status\" = 3, \"RoomId\" = NULL WHERE \"Id\" = {_rig.Room}");   // phòng đang ở duy nhất còn hiệu lực, chưa gán số — không dựa vào mặc định của rig
        var checkedOut = _rig.SeedRoom(_rig.Reservation, status: 4);
        Assign(checkedOut, Room("402"));
        _rig.SeedRoom(_rig.Reservation, status: 2);   // huỷ, chưa gán — không tính
        _rig.SeedRoom(_rig.Reservation, status: 0);   // không đến, chưa gán — không tính

        var response = await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery { ReservationIds = [_rig.Reservation] });

        var row = response.Data.Should().ContainSingle().Which;
        row.RoomCodes.Should().Equal(new[] { "402" }, "phòng đã Check-out vẫn là phòng của đơn");
        row.UnassignedRooms.Should().Be(1, "chỉ phòng của đơn đang ở của đơn gieo sẵn chưa gán số");
    }

    [Fact]
    public async Task OrderSummaries_SoGopDaNoiDung_KhongBaoThem_IdKhachSanKhacBiBoQua()
    {
        var other = _rig.SeedOtherBooking(2, "BK-OTHER");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 300_000m);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 20_000m);
        _rig.SeedTransaction(other.Reservation, other.Room, _rig.WaterService, 700_000m, hotelId: 2);

        var response = await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery { ReservationIds = [_rig.Reservation, other.Reservation, 987_654, -1] });

        var row = response.Data.Should().ContainSingle().Which;
        row.ReservationId.Should().Be(_rig.Reservation);
        row.RoomCodes.Should().BeEmpty("phòng của đơn chưa gán số phòng");
        (row.HiddenOwingCount, row.HiddenOwingAmount).Should().Be((0, 0m));
        (await _rig.Request().Service.GetOrderSummaries(new FolioOrderSummaryQuery())).Data.Should().BeEmpty();
    }

    [Fact]
    public async Task PostContext_SoTon_TheoKhoCuaDichVu_TaiNgayHeThong_SanPhamKhongTheoDoiDeTrong()
    {
        var main = Warehouse("KHO_CHINH");
        var bar = Warehouse("KHO_BAR");
        var atMain = _rig.SeedService(_rig.RevenueType, "MINI", "Minibar", billItems: true);
        var atBar = _rig.SeedService(_rig.RevenueType, "BAR", "Quầy bar", billItems: true);
        _rig.Base.Execute($"UPDATE \"Service\" SET \"WarehouseId\" = {bar} WHERE \"Id\" = {atBar}");
        var beer = _rig.SeedProduct("BIA", "Bia", 20_000m, atMain);
        var snack = _rig.SeedProduct("SNACK", "Snack", 15_000m, atMain);
        _rig.Base.SeedRaw("ProductsService", ("ProductId", beer), ("ServiceId", atBar));
        _rig.Base.Execute($"UPDATE \"Product\" SET \"UseWarehouse\" = 1 WHERE \"Id\" = {beer}");
        Movement(beer, main, 0, "10.0", FolioRig.Today.AddDays(-1));
        Movement(beer, main, 1, "3.0", FolioRig.Today);
        Movement(beer, main, 0, "50.0", FolioRig.Today.AddDays(1));   // sau ngày hệ thống — không tính
        Movement(beer, bar, 0, "2.0", FolioRig.Today);

        var response = await _rig.Request().Service.GetPostContext(new FolioPostContextQuery { ReservationId = _rig.Reservation, Kind = "service" });

        response.Status.Should().BeTrue(response.Message);
        var products = response.Data.Services.Single(x => x.Id == atMain).Products;
        products.Single(x => x.ProductId == beer).Stock.Should().Be(7m);
        products.Single(x => x.ProductId == snack).Stock.Should().BeNull();
        response.Data.Services.Single(x => x.Id == atBar).Products.Single().Stock.Should().Be(2m);
    }

    [Fact]
    public async Task PostContext_DonViTinh_TheoDanhMuc_SanPhamChuaKhaiDeTrong()
    {
        var minibar = _rig.SeedService(_rig.RevenueType, "MINI", "Minibar", billItems: true);
        var beer = _rig.SeedProduct("BIA", "Bia", 20_000m, minibar);
        var snack = _rig.SeedProduct("SNACK", "Snack", 15_000m, minibar);
        var can = _rig.Base.SeedRaw("Unit", ("HotelId", 1), ("Code", "LON"), ("Name", "Lon"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        _rig.Base.Execute($"UPDATE \"Product\" SET \"UnitId\" = {can} WHERE \"Id\" = {beer}");

        var response = await _rig.Request().Service.GetPostContext(new FolioPostContextQuery { ReservationId = _rig.Reservation, Kind = "service" });

        response.Status.Should().BeTrue(response.Message);
        var products = response.Data.Services.Single(x => x.Id == minibar).Products;
        products.Single(x => x.ProductId == beer).UnitName.Should().Be("Lon");
        products.Single(x => x.ProductId == snack).UnitName.Should().BeNull();
    }

    [Fact]
    public async Task PostContext_DichVuGhiOChoKhac_ChiHienKemNoiGhi_VanKhongGhiDuocTuHopDichVu()
    {
        var compensation = _rig.SeedService(_rig.RevenueType, "DENBU", "Đền bù", binding: "COMPENSATION");
        var nights = _rig.SeedService(_rig.RevenueType, "TIENPHONG", "Tiền phòng", binding: "ROOM_DAY");
        var cancelFee = _rig.SeedService(_rig.RevenueType, "PHIHUY", "Phí huỷ", binding: "CANCEL_FEE");
        var discount = _rig.SeedService(_rig.RevenueType, "GIAM", "Giảm giá", discount: true);

        var response = await _rig.Request().Service.GetPostContext(new FolioPostContextQuery { ReservationId = _rig.Reservation, Kind = "service" });

        response.Status.Should().BeTrue(response.Message);
        response.Data.ElsewhereServices.Select(x => (x.Id, x.Route, x.BindingCode)).Should().BeEquivalentTo(new (int, string, string?)[]
        {
            (compensation, "compensation", "COMPENSATION"), (nights, "roomCharge", "ROOM_DAY"), (cancelFee, "cancelFee", "CANCEL_FEE"), (discount, "discount", null),
        });
        response.Data.ElsewhereServices.Should().OnlyContain(x => x.ServiceTypeId == _rig.RevenueType && x.ServiceTypeName == "Dịch vụ");
        var ids = new[] { compensation, nights, cancelFee, discount };
        response.Data.Services.Select(x => x.Id).Should().Contain(_rig.WaterService).And.NotContain(ids, "hiện mờ không có nghĩa là ghi được (R-08-02-5)");

        var posted = 0;
        foreach (var id in ids)
        {
            var request = _rig.Request(FolioRig.Owner);
            var rejected = await request.Service.PostService(_rig.Service(id, 1m, $"elsewhere-{++posted}"));
            await _rig.AssertRejectedAsync(request, rejected, "SERVICE_ROUTE", 0);
        }

        var payment = await _rig.Request().Service.GetPostContext(new FolioPostContextQuery { ReservationId = _rig.Reservation, Kind = "payment", PaymentKind = 0 });
        payment.Data.ElsewhereServices.Should().BeEmpty("chỉ hộp Thêm dịch vụ cần danh sách này");
    }
}
