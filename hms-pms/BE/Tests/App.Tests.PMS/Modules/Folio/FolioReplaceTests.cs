using App.Modules.PMS.Application.Command;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI Huỷ và ghi lại (K18, F-08-04 R-08-04-29…43; ĐỢT 2 · A-111): điều kiện đủ để thay, đảo dấu + ghi mới TRONG MỘT giao dịch, trần Refund tính NHƯ THỂ giao dịch cũ đã huỷ, cổng ca tiền mặt của người sửa, mã tham chiếu, dịch vụ ngừng dùng, ERR-STATE, IDOR, nguyên tử.
/// Mỗi nhánh có ĐỘT BIẾN (bỏ kiểm ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioReplaceTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static async Task<Entity> RowAsync(FolioRequest request, int id) => (await request.RowsAsync()).Single(x => x.Id == id);

    [Fact]
    public async Task ThayDoanhThu_DoiSoLuong_HuyCuDaoDau_GhiMoiTrongMotGiaoDich_LienKetThayThe()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");

        var response = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m, reason: "  Ghi nhầm số lượng "));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.CancelledIds.Should().Equal(old);
        response.Data.BillBalance.Should().Be(60_000m);
        var rows = await request.RowsAsync();
        var oldRow = rows.Single(x => x.Id == old);
        var reversal = rows.Single(x => x.ReferentType == 1);
        var created = rows.Single(x => x.Id == response.Data.ReplacementId);
        (oldRow.Page, oldRow.ReferentType, oldRow.ReferentId, oldRow.Total).Should().Be((100, (byte?)0, (int?)reversal.Id, 40_000m), "gốc đổi ĐÚNG ba cột, Total giữ nguyên");
        (reversal.Page, reversal.Total, reversal.ReferentId, reversal.Note, reversal.HasRealCash).Should().Be((100, -40_000m, (int?)old, "Ghi nhầm số lượng", true));
        (created.Page, created.Total, created.Quantity, created.ReferentId, created.ReferentType, created.DateSystem, created.ShiftId).Should().Be((1, 60_000m, 3m, (int?)old, (byte?)3, FolioRig.Today, (int?)null));
        response.Data.TransactionIds.Should().Equal(reversal.Id, created.Id);
        rows.Sum(x => x.Total).Should().Be(60_000m, "cặp gốc + đảo dấu triệt tiêu; chỉ còn giao dịch mới");
        (await request.Service.GetTransaction(old)).Data.ReplacedById.Should().Be(created.Id, "«Đã được thay bởi»");
        (await request.Service.GetTransaction(created.Id)).Data.ReferentType.Should().Be((byte)3, "«Thay thế [mã cũ]»");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'ReplaceTransaction'").Should().Be(2, "nhật ký cho CẢ hai giao dịch");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Số lượng: 2 sang 3%'").Should().Be(1);
    }

    [Fact]
    public async Task Thay_ChuaDoiOGiNao_NO_CHANGE_KhongGhi_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService));

        await _rig.AssertRejectedAsync(request, response, "NO_CHANGE", rowsBefore);
        response.Message.Should().Be("Chưa có thay đổi nào; không huỷ và ghi lại");
        _rig.Requests().Should().Be(1);
        (await RowAsync(request, old)).Page.Should().Be(1);
    }

    [Fact]
    public async Task Thay_DoiBillDich_SoDuHaiBillDoiDung_GiaoDichCuDuocHuyDungBill()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");

        var response = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService, page: 3));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var bills = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation })).Data;
        bills.Where(x => x.Page != 100).Select(x => (x.Page, x.Balance)).Should().Equal([(3, 40_000m)], "trang 1 hết giao dịch hiệu lực (cặp huỷ nằm ở trang 100)");
    }

    [Fact]
    public async Task Thay_KhongDuDieuKien_TheoTungLoai_MaVaCauLyDo_KhongGhiGi()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);
        var cancelled = await _rig.PostAsync(request, _rig.WaterService, 1m, "s0");
        (await request.Service.CancelTransaction(_rig.Cancel("c0", "Sai", cancelled))).Status.Should().BeTrue();
        var withAdjustment = await _rig.PostAsync(request, _rig.WaterService, 3m, "s1");
        (await request.Service.AdjustPartial(new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [withAdjustment], Mode = "quantity", Quantity = 1m, Reason = "Trả", ExpectedDate = FolioRig.Today, RequestId = "adj" })).Status.Should().BeTrue();
        var otherDay = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, dateSystem: "2026-11-20 00:00:00");
        var onClosed = _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 5_000m);
        var discount = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -5_000m, isDiscount: true);
        var compensation = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -5_000m, bindingCode: "COMPENSATION");
        var roomFee = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, bindingCode: "ROOM_DAY");
        var cancelFee = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, bindingCode: "CANCEL_FEE");
        var adjusted = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, postMode: 1);
        var receivable = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -5_000m, nature: 1, paymentKind: 3);
        var line = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -5_000m, referentId: withAdjustment, referentType: 2);
        var rowsBefore = _rig.Transactions();

        var cases = new (int Id, string Code, byte? ReferentType, int? ReferentId, int Page)[]
        {
            (cancelled, "ALREADY_CANCELLED", 0, (await RowAsync(request, cancelled)).ReferentId, 100),
            (withAdjustment, "HAS_ADJUSTMENT", null, null, 1), (otherDay, "DAY_CLOSED", null, null, 1), (onClosed, "FOLIO_CLOSED", null, null, 1),
            (discount, "REPLACE_NOT_ALLOWED", null, null, 1), (compensation, "REPLACE_NOT_ALLOWED", null, null, 1), (roomFee, "REPLACE_NOT_ALLOWED", null, null, 1), (cancelFee, "REPLACE_NOT_ALLOWED", null, null, 1),
            (adjusted, "REPLACE_NOT_ALLOWED", null, null, 1), (receivable, "REPLACE_NOT_ALLOWED", null, null, 1), (line, "REPLACE_NOT_ALLOWED", 2, withAdjustment, 1),
        };
        foreach (var (id, code, referentType, referentId, page) in cases)
        {
            var command = _rig.ReplaceService(id, "r-" + id, _rig.WaterService, quantity: 9m);
            command.ExpectedUpdated = new FolioExpectedState { Page = page, FolioReservationRoomId = id == onClosed ? closedRoom : _rig.Room, ReferentId = referentId, ReferentType = referentType };
            var response = await request.Service.ReplaceTransaction(command);
            await _rig.AssertRejectedAsync(request, response, code, rowsBefore);
            response.Data.BlockedIds.Should().Equal([id], $"giao dịch {id} ({code}) phải được liệt kê");
        }
    }

    [Fact]
    public async Task Thay_GiaoDichDaDoiTrangTrongLucMoHop_ERR_STATE_LuuTheoRequestId_PhatLaiCauCu()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        (await request.Service.MoveTransaction(_rig.Move("mv", "page", 2, null, old))).Status.Should().BeTrue();   // người khác chuyển trang sau khi hộp mở
        var rowsBefore = _rig.Transactions();

        var state = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m));
        var again = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m));

        state.Data.ResultCode.Should().Be("ERR-STATE");
        again.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Transactions().Should().Be(rowsBefore);
        (await RowAsync(request, old)).Page.Should().Be(2);
    }

    [Fact]
    public async Task ThayThanhToan_DoiSoTien_DaoDauDungDau_BillCuaHaiBenDung()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Data.TransactionIds.Single();

        var response = await request.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-1", _rig.CardService, 80_000m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var rows = await request.RowsAsync();
        rows.Single(x => x.ReferentType == 1).Total.Should().Be(100_000m, "đảo dấu của thanh toán −100,000 là +100,000");
        var created = rows.Single(x => x.Id == response.Data.ReplacementId);
        (created.Total, created.Price, created.PaymentKind, created.Nature, created.ReferentType).Should().Be((-80_000m, -80_000m, (byte?)0, (byte)1, (byte?)3));
        response.Data.BillBalance.Should().Be(-80_000m);
    }

    [Fact]
    public async Task ThayHoanTien_TranTinhNhuTheGiaoDichCuDaHuy_CungSoTienThiDuoc_VuotThiREFUND_CAP()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Status.Should().BeTrue();
        var refundId = (await request.Service.PostPayment(_rig.Payment(refund, 100_000m, kind: 2, requestId: "h"))).Data.TransactionIds.Single();   // bill = 0
        var rowsBefore = _rig.Transactions();

        var tooMuch = await request.Service.ReplaceTransaction(_rig.ReplacePayment(refundId, "r-1", refund, 120_000m));
        await _rig.AssertRejectedAsync(request, tooMuch, "REFUND_CAP", rowsBefore);
        var same = await request.Service.ReplaceTransaction(_rig.ReplacePayment(refundId, "r-2", refund, 100_000m, note: "Sửa ghi chú"));

        tooMuch.Message.Should().Be("Hoàn tiền vượt số khách đang thừa 100,000");
        same.Status.Should().BeTrue(same.Message + request.Errors);
        same.Data.BillBalance.Should().Be(0m);
        (await request.RowsAsync()).Single(x => x.Id == same.Data.ReplacementId).Note.Should().Be("Sửa ghi chú");
    }

    [Fact]
    public async Task ThayTienMat_NguoiSuaCanCaMoCuaChinhMinh_DaoDauVaGiaoDichMoiVaoCaCuaNguoiSua_GocGiuCaCu()
    {
        var shiftOwner = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var owner = _rig.Request(FolioRig.Owner);
        var old = (await owner.Service.PostPayment(_rig.Payment(_rig.CashService, 300_000m, requestId: "p"))).Data.TransactionIds.Single();
        var manager = _rig.Request(FolioRig.Manager);
        var rowsBefore = _rig.Transactions();

        var noShift = await manager.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-1", _rig.CashService, 250_000m));
        await _rig.AssertRejectedAsync(manager, noShift, "CA_CHUA_MO", rowsBefore);
        var shiftManager = await _rig.Shift.OpenAsync(FolioRig.Manager, 500_000m);
        var ok = await manager.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-2", _rig.CashService, 250_000m));

        ok.Status.Should().BeTrue(ok.Message + manager.Errors);
        var rows = await manager.RowsAsync();
        rows.Single(x => x.Id == old).ShiftId.Should().Be(shiftOwner, "giao dịch gốc GIỮ ca của người ghi");
        var reversal = rows.Single(x => x.ReferentType == 1);
        var created = rows.Single(x => x.Id == ok.Data.ReplacementId);
        (reversal.ShiftId, reversal.Total, reversal.HasRealCash, reversal.IsCash).Should().Be((shiftManager, 300_000m, true, true), "dòng đảo dấu thuộc ca của NGƯỜI SỬA (R-10-02-19)");
        (created.ShiftId, created.Total, created.IsCash).Should().Be((shiftManager, -250_000m, true));
        var ownerAggregate = await manager.Cash.AggregateAsync(shiftOwner);
        var managerAggregate = await manager.Cash.AggregateAsync(shiftManager);
        (ownerAggregate.CashIn, ownerAggregate.CashOut).Should().Be((300_000m, 0m), "số của ca người ghi KHÔNG đổi");
        (managerAggregate.CashIn, managerAggregate.CashOut).Should().Be((250_000m, 300_000m));
    }

    [Fact]
    public async Task ThayTienMat_BangChuyenKhoan_GiaoDichCuLaTienMatVanCanCaMoCuaNguoiSua_KhongCoCaThiCA_CHUA_MO()
    {
        await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var owner = _rig.Request(FolioRig.Owner);
        var old = (await owner.Service.PostPayment(_rig.Payment(_rig.CashService, 300_000m, requestId: "p"))).Data.TransactionIds.Single();
        var manager = _rig.Request(FolioRig.Manager);
        var rowsBefore = _rig.Transactions();

        var response = await manager.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-1", _rig.CardService, 300_000m));

        await _rig.AssertRejectedAsync(manager, response, "CA_CHUA_MO", rowsBefore);
        (await manager.RowsAsync()).Single(x => x.Id == old).Page.Should().Be(1, "dòng đảo dấu của tiền mặt cũ cần ca MỞ của người sửa dù giao dịch mới là chuyển khoản");
    }

    [Fact]
    public async Task Thay_DichVuMoiNgungSuDung_HoacDichVuCuDaNgung_SERVICE_INACTIVE_KhongHuyCu()
    {
        var other = _rig.SeedService(_rig.RevenueType, "NUOC2", "Nước ngọt", price: 10_000m);
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        _rig.Base.Execute($"UPDATE \"Service\" SET Status = 0 WHERE Id = {other}");
        var rowsBefore = _rig.Transactions();

        var toInactive = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", other, quantity: 2m));
        await _rig.AssertRejectedAsync(request, toInactive, "SERVICE_INACTIVE", rowsBefore);
        _rig.Base.Execute($"UPDATE \"Service\" SET Status = 0 WHERE Id = {_rig.WaterService}");
        var unchangedInactive = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-2", _rig.WaterService, quantity: 5m));

        toInactive.Message.Should().Be("Dịch vụ Nước ngọt đã ngừng sử dụng, hãy chọn dịch vụ khác");
        await _rig.AssertRejectedAsync(request, unchangedInactive, "SERVICE_INACTIVE", rowsBefore);
        (await RowAsync(request, old)).Page.Should().Be(1, "giao dịch cũ còn hiệu lực ở trang gốc");
    }

    [Fact]
    public async Task ThayThanhToan_MaThamChieu_ChiKiemKhiDoiDichVuHoacDoiMa_GiuNguyenThiKhongKiem()
    {
        var needsRef = _rig.SeedPaymentService("CKR", 0, requireRef: true);
        var request = _rig.Request(FolioRig.Owner);
        var old = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Data.TransactionIds.Single();
        _rig.Base.Execute($"UPDATE \"Service\" SET RequirePaymentRef = 1 WHERE Id = {_rig.CardService}");   // cờ bật SAU khi giao dịch đã ghi (không có mã)
        var rowsBefore = _rig.Transactions();

        var changeService = await request.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-1", needsRef, 100_000m));
        changeService.Status.Should().BeFalse();
        _rig.Transactions().Should().Be(rowsBefore, "thiếu mã khi đổi sang dịch vụ có cờ ⇒ không huỷ cũ, không ghi mới");
        var keep = await request.Service.ReplaceTransaction(_rig.ReplacePayment(old, "r-2", _rig.CardService, 90_000m));   // giữ dịch vụ và mã (đều trống) ⇒ KHÔNG kiểm cờ

        changeService.Message.Should().Be("Hãy nhập mã tham chiếu thanh toán");
        keep.Status.Should().BeTrue(keep.Message + request.Errors);
        var again = _rig.ReplacePayment(keep.Data.ReplacementId!.Value, "r-3", _rig.CardService, 90_000m, paymentRef: "CT-9");
        again.ExpectedUpdated = new FolioExpectedState { Page = 1, FolioReservationRoomId = _rig.Room, ReferentId = old, ReferentType = 3 };   // giao dịch thay thế mang liên kết Replace
        var newRef = await request.Service.ReplaceTransaction(again);
        newRef.Status.Should().BeTrue(newRef.Message + request.Errors);
        (await request.RowsAsync()).Single(x => x.Id == newRef.Data.ReplacementId).PaymentRef.Should().Be("CT-9");
    }

    [Fact]
    public async Task Thay_DoiLoaiGiaoDichBiChan_VaDichVuDoanhThuKhongNhanMaThamChieu_Va_ThuNgoaiBill_BiChan()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        var payment = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Data.TransactionIds.Single();
        var revenue = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        var rowsBefore = _rig.Transactions();

        var changeKind = await request.Service.ReplaceTransaction(_rig.ReplacePayment(payment, "r-1", refund, 100_000m));
        var withRef = _rig.ReplaceService(revenue, "r-2", _rig.WaterService, quantity: 3m);
        withRef.PaymentRef = "X-1";
        var revenueWithRef = await request.Service.ReplaceTransaction(withRef);
        var badPage = await request.Service.ReplaceTransaction(_rig.ReplaceService(revenue, "r-3", _rig.WaterService, quantity: 3m, page: 7));

        await _rig.AssertRejectedAsync(request, changeKind, "BINDING_MISSING", rowsBefore);
        revenueWithRef.Message.Should().Be("Dịch vụ doanh thu không có mã tham chiếu thanh toán");
        await _rig.AssertRejectedAsync(request, badPage, "PAGE_INVALID", rowsBefore);
        (await request.RowsAsync()).Should().OnlyContain(x => x.Page == 1, "mọi kiểm chạy TRƯỚC mọi lệnh ghi ⇒ không đổi gì");
    }

    [Fact]
    public async Task Thay_BanTheoSanPham_DongDoiTruVaDongMoi_GiaTheoGiaNiemYetHienHanh()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BAR", "Quầy bar", billItems: true);
        var beer = _rig.SeedProduct("P1", "Bia", 5_000m, service);
        var nuts = _rig.SeedProduct("P2", "Lạc", 3_000m, service);
        var request = _rig.Request(FolioRig.Owner);
        var old = (await request.Service.PostService(_rig.Service(service, 0, "s1", products: [new FolioProductLine { ProductId = beer, Quantity = 2m }]))).Data.TransactionIds.Single();
        var command = _rig.ReplaceService(old, "r-1", service);
        command.Products = [new FolioProductLine { ProductId = beer, Quantity = 3m }, new FolioProductLine { ProductId = nuts, Quantity = 1m }];

        var response = await request.Service.ReplaceTransaction(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var items = request.Db.Set<App.Modules.PMS.Domain.TransactionItem>().ToList();
        items.Where(x => x.TransactionId == old).Sum(x => x.Quantity).Should().Be(2m, "dòng gốc KHÔNG xoá");
        items.Where(x => x.Quantity < 0).Select(x => (x.ProductId, x.Quantity, x.Total)).Should().Equal([(beer, -2m, -10_000m)], "dòng đối trừ của giao dịch đảo dấu");
        items.Where(x => x.TransactionId == response.Data.ReplacementId).Select(x => (x.ProductId, x.Quantity, x.Total)).Should().BeEquivalentTo([(beer, 3m, 15_000m), (nuts, 1m, 3_000m)]);
        response.Data.BillBalance.Should().Be(18_000m);
    }

    [Fact]
    public async Task Thay_GiaoDichKhachSanKhacDonKhacHoacDichVuKhachSanKhac_HOTEL_MISMATCH_VaDuocPhepKhiDungKhachSan()
    {
        var (otherOrder, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var foreignService = _rig.SeedService(_rig.RevenueType, "H2", "Dịch vụ H2", price: 1_000m, hotelId: 2);
        var sameHotelOtherOrder = _rig.SeedTransaction(otherOrder, otherRoom, _rig.WaterService, 7_000m);
        var foreignTx = _rig.SeedTransaction(foreignOrder, foreignRoom, foreignService, 5_000m, hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);
        var own = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var rowsBefore = _rig.Transactions();

        var crossOrder = await request.Service.ReplaceTransaction(_rig.ReplaceService(sameHotelOtherOrder, "a", _rig.WaterService, quantity: 2m));
        var crossHotel = await request.Service.ReplaceTransaction(_rig.ReplaceService(foreignTx, "b", _rig.WaterService, quantity: 2m));
        var foreignServiceUse = await request.Service.ReplaceTransaction(_rig.ReplaceService(own, "c", foreignService, quantity: 2m));
        var foreignFolio = await request.Service.ReplaceTransaction(_rig.ReplaceService(own, "d", _rig.WaterService, quantity: 2m, folioRoom: foreignRoom));

        foreach (var response in new[] { crossOrder, crossHotel, foreignServiceUse, foreignFolio })
            await _rig.AssertRejectedAsync(request, response, "HOTEL_MISMATCH", rowsBefore);
    }

    [Fact]
    public async Task Thay_GuiLaiCungRequestId_ErrDup_LechNgay_ErrDay_ThieuLyDo_BiChan_VaKhoaDocQuyenChiKhiLaHoanTien()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Status.Should().BeTrue();
        var refundId = (await request.Service.PostPayment(_rig.Payment(refund, 10_000m, kind: 2, requestId: "h"))).Data.TransactionIds.Single();
        request.Journal.Clear();

        var first = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "same", _rig.WaterService, quantity: 3m));
        var sharedLock = request.Journal.ToList();
        var dup = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "same", _rig.WaterService, quantity: 4m));
        var wrongDay = _rig.ReplaceService(old, "d", _rig.WaterService, quantity: 4m);
        wrongDay.ExpectedDate = FolioRig.Today.AddDays(1);
        var day = await request.Service.ReplaceTransaction(wrongDay);
        var noReason = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "e", _rig.WaterService, quantity: 4m, reason: " "));
        request.Journal.Clear();
        var refunded = await request.Service.ReplaceTransaction(_rig.ReplacePayment(refundId, "r", refund, 10_000m, note: "x"));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        sharedLock[1].Should().Be($"reservation:{_rig.Reservation}:S:tx=True", "giao dịch doanh thu ⇒ khoá chia sẻ");
        dup.Data.ResultCode.Should().Be("ERR-DUP");
        day.Data.ResultCode.Should().Be("ERR-DAY");
        noReason.Message.Should().Be("Phải nhập lý do huỷ và ghi lại");
        refunded.Status.Should().BeTrue(refunded.Message + request.Errors);
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True", "Refund ⇒ khoá ĐỘC QUYỀN ngay từ đầu (R-08-04-38)");
        request.Journal[^1].Should().StartWith($"transactions:{refundId}").And.EndWith("tx=True");
    }
}
