using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// CÔ LẬP KHÁCH SẠN và ĐƠN (IDOR; R-08-01-1, R-08-02-2, R-08-04-2): id đơn / dịch vụ / sản phẩm / giao dịch của khách sạn KHÁC bị từ chối <c>HOTEL_MISMATCH</c> ở máy chủ và KHÔNG ghi gì; id giao dịch của đơn KHÁC cùng khách sạn cũng bị từ chối
/// (chỉ so <c>ReservationId</c> chặn được); đọc id khách sạn khác ⇒ «Dữ liệu không tồn tại». Đột biến đã chạy: bỏ so <c>ReservationId</c> của giao dịch ở Huỷ và ở Điều chỉnh.
/// </summary>
public sealed class FolioIsolationTests : IDisposable
{
    private readonly FolioRig _rig = new();
    private readonly int _otherHotelReservation;
    private readonly int _otherHotelService;
    private readonly int _otherHotelTransaction;
    private readonly int _sameHotelTransaction;
    private readonly int _sameHotelMainTransaction;

    public FolioIsolationTests()
    {
        var (reservation, room) = _rig.SeedOtherBooking(2, "BK-H2");
        _otherHotelReservation = reservation;
        _otherHotelService = _rig.SeedService(_rig.RevenueType, "H2", "Dịch vụ khách sạn 2", price: 1_000m, hotelId: 2);
        _otherHotelTransaction = _rig.SeedTransaction(reservation, room, _otherHotelService, 5_000m, hotelId: 2);
        var (second, secondRoom) = _rig.SeedOtherBooking(1, "BK-2");
        _sameHotelTransaction = _rig.SeedTransaction(second, secondRoom, _rig.WaterService, 7_000m);
        _sameHotelMainTransaction = _rig.SeedTransaction(second, null, _rig.WaterService, 9_000m);   // Folio MAIN của đơn kia: qua được kiểm Folio của đơn ĐANG MỞ nên chỉ so ReservationId chặn được
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private long Rows => _rig.Transactions();

    [Fact]
    public async Task Ghi_DonCuaKhachSanKhac_HOTEL_MISMATCH_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var command = _rig.Service(_rig.WaterService, 1m, "x-1");
        command.ReservationId = _otherHotelReservation;
        var before = Rows;

        var response = await request.Service.PostService(command);

        await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", before);
        response.Message.Should().Be("Dữ liệu không tồn tại");
    }

    [Fact]
    public async Task Ghi_DichVuCuaKhachSanKhac_HOTEL_MISMATCH_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var before = Rows;

        var response = await request.Service.PostService(_rig.Service(_otherHotelService, 1m, "x-2"));

        await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", before);
    }

    [Fact]
    public async Task Ghi_SanPhamCuaKhachSanKhac_BiTuChoi_KhongGhi()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BUFFET", "Quầy bar", billItems: true);
        var own = _rig.SeedProduct("P1", "Bia", 5_000m, service);
        var foreign = _rig.SeedProduct("P9", "Bia khách sạn 2", 5_000m, service, hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);
        var before = Rows;

        var response = await request.Service.PostService(_rig.Service(service, 0, "x-3", products: [new FolioProductLine { ProductId = own, Quantity = 1m }, new FolioProductLine { ProductId = foreign, Quantity = 1m }]));

        await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", before);
    }

    [Fact]
    public async Task Huy_VaDieuChinh_GiaoDichKhachSanKhac_HOTEL_MISMATCH_GocNguyenVen()
    {
        var request = _rig.Request(FolioRig.Owner);
        var before = Rows;
        var adjust = new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [_otherHotelTransaction], Mode = "quantity", Quantity = 1m, Reason = "x", ExpectedDate = FolioRig.Today, RequestId = "a-1" };

        var cancel = await request.Service.CancelTransaction(_rig.Cancel("c-1", "x", _otherHotelTransaction));
        var adjusted = await request.Service.AdjustPartial(adjust);

        await _rig.AssertRejectedAsync(request, cancel, "HOTEL_MISMATCH", before);
        await _rig.AssertRejectedAsync(request, adjusted, "HOTEL_MISMATCH", before);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE Id = {_otherHotelTransaction} AND Page = 1 AND ReferentId IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task Huy_GiaoDichCuaDonKhacCungKhachSan_HOTEL_MISMATCH_GocNguyenVen()
    {
        var request = _rig.Request(FolioRig.Owner);
        var before = Rows;

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "x", _sameHotelTransaction));
        var onMain = await request.Service.CancelTransaction(_rig.Cancel("c-2", "x", _sameHotelMainTransaction));

        await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", before);
        await _rig.AssertRejectedAsync(request, onMain, "HOTEL_MISMATCH", before);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE Id = {_sameHotelTransaction} AND Page = 1 AND ReferentId IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task DieuChinh_GiaoDichCuaDonKhacCungKhachSan_HOTEL_MISMATCH()
    {
        var request = _rig.Request(FolioRig.Owner);
        var before = Rows;
        var adjust = new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [_sameHotelMainTransaction], Mode = "percent", Percent = 10m, Reason = "x", ExpectedDate = FolioRig.Today, RequestId = "a-1" };

        var response = await request.Service.AdjustPartial(adjust);

        await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", before);
    }

    [Fact]
    public async Task Doc_IdKhachSanKhac_KhongThayDuLieu()
    {
        var request = _rig.Request(FolioRig.Owner);

        var detail = await request.Service.GetTransaction(_otherHotelTransaction);
        var folio = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _otherHotelReservation });
        var rows = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _otherHotelReservation, FolioKey = 0 });
        var bills = await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _otherHotelReservation });
        var info = await request.Service.GetPageInfo(new FolioPageInfoQuery { ReservationId = _otherHotelReservation, FolioKey = 0, Page = 1 });
        var context = await request.Service.GetPostContext(new FolioPostContextQuery { ReservationId = _otherHotelReservation });

        new[] { detail.Status, folio.Status, rows.Status, bills.Status, info.Status, context.Status }.Should().OnlyContain(x => !x);
        detail.Message.Should().Be("Dữ liệu không tồn tại");
        folio.Message.Should().Be("Dữ liệu không tồn tại");
    }

    [Fact]
    public async Task ThongTinKhach_DonKhachSanKhac_BiTuChoi_KhongTaoDongKhongXoaDong()
    {
        var request = _rig.Request(FolioRig.Owner);

        var save = await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _otherHotelReservation, Page = 1, ReceiverName = "A", RequestId = "pi-1" });
        var clear = await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _otherHotelReservation, Reason = "x" });

        save.Status.Should().BeFalse();
        save.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        clear.Status.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(0);
    }
}
