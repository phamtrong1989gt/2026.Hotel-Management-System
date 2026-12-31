using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Sửa CHỮ (dev duyệt 2026-12-12, không đổi luật / mã / điều kiện chặn): hai câu chặn nối thêm gợi ý khi tiền đã thu nằm ngoài bill cần xử lý.
/// (1) R-08-09-34 — vướng <c>SO_DU_BILL</c> của CHÍNH Folio phòng, bill còn DƯƠNG và sổ quỹ chung đang ÂM (tiền đã thu ở sổ quỹ chung); thu đính phòng nhưng ở Folio phòng thì KHÔNG gợi ý.
/// (2) R-08-03-13 — chặn hoàn tiền <c>REFUND_CAP</c> khi bill đích không thừa nhưng bill khác của đơn đang thừa.
/// Mỗi nhánh có cả trường hợp KHÔNG có gợi ý và khẳng định câu gốc đứng nguyên ở đầu.
/// </summary>
public sealed class FolioCollectedElsewhereHintTests : IDisposable
{
    private const string Hint = "Tiền đã thu đang ở sổ quỹ chung: thu ở Folio của phòng, hoặc dùng «Chia cho các phòng»";

    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<List<FolioGateIssue>> BillIssues(FolioRequest request, int room)
        => (await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, room, FolioRig.Today.AddDays(2), false, null))).Where(x => x.Code == "SO_DU_BILL").ToList();

    // ───────────── R-08-09-34: gợi ý ở SO_DU_BILL của Folio phòng ─────────────

    [Fact]
    public async Task SoDuBill_BillConNo_ThuOSoQuyChungKhongDinhPhong_NoiGoiYSauCauGoc()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -500_000m, nature: 1, paymentKind: 0);   // thu ở sổ quỹ chung, chưa đính phòng
        var request = _rig.Request(FolioRig.Owner);

        var issue = (await BillIssues(request, _rig.Room)).Where(x => x.FolioReservationRoomId == _rig.Room).Should().ContainSingle().Which;

        var original = $"Trang 1 của Folio phòng chưa xếp còn nợ 500.000";
        issue.Message.Should().Be($"{original}. {Hint}");
        issue.Message.Should().StartWith(original, "câu gốc R-08-09-34 đứng nguyên ở đầu");
        (issue.Level, issue.FolioReservationRoomId, issue.Page, issue.Balance).Should().Be((FolioGateLevel.Block, _rig.Room, 1, 500_000m), "cấu trúc vướng không đổi");
    }

    [Fact]
    public async Task SoDuBill_BillConNo_ThuDinhPhongOFolioPhongKhac_SoQuyChungKhongAm_KhongGoiY()
    {
        var other = _rig.SeedRoom(_rig.Reservation);   // còn phòng đang ở khác ⇒ chỉ kiểm bill của Folio phòng này
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);   // thu ĐÍNH phòng này nhưng ghi ở Folio khác (sổ quỹ chung vẫn 0)
        var request = _rig.Request(FolioRig.Owner);

        var issue = (await BillIssues(request, _rig.Room)).Should().ContainSingle().Which;

        issue.Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 500.000", "tiền không nằm ở sổ quỹ chung ⇒ không nói «ở sổ quỹ chung»");
    }

    [Fact]
    public async Task SoDuBill_BillConNo_ThuThieuNgayFolioPhong_SoQuyChungKhongAm_KhongGoiY()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -200_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);   // khách trả thiếu NGAY Folio phòng
        var request = _rig.Request(FolioRig.Owner);

        var issue = (await BillIssues(request, _rig.Room)).Should().ContainSingle().Which;

        issue.Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 300.000", "tiền thu đã ở Folio phòng ⇒ không gợi ý");
    }

    [Fact]
    public async Task SoDuBill_BillConNo_KhongCoTienThuNaoNgoaiFolio_GiuNguyenCauGoc()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 7_000m);                       // sổ quỹ chung còn DƯƠNG: không phải tiền đã thu
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -9_000m, nature: 1, paymentKind: 0, useRoom: other);   // thu của PHÒNG KHÁC không tính cho phòng này
        var request = _rig.Request(FolioRig.Owner);

        var issue = (await BillIssues(request, _rig.Room)).Should().ContainSingle().Which;

        issue.Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 20.000", "không có tiền đã thu ngoài Folio ⇒ không gợi ý");
    }

    [Fact]
    public async Task SoDuBill_BillAm_KhongGoiYDuSoQuyChungAm()
    {
        _ = _rig.SeedRoom(_rig.Reservation);   // còn phòng đang ở khác ⇒ chỉ kiểm bill của Folio phòng này
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -20_000m, useRoom: _rig.Room);   // Folio phòng đang THỪA (không phải khách còn nợ)
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -1_000m, nature: 1, paymentKind: 0);
        var request = _rig.Request(FolioRig.Owner);

        var issue = (await BillIssues(request, _rig.Room)).Where(x => x.FolioReservationRoomId == _rig.Room).Should().ContainSingle().Which;

        issue.Message.Should().Be($"Trang 1 của Folio phòng chưa xếp thừa 20.000", "bill không dương ⇒ không gợi ý");
    }

    [Fact]
    public async Task SoDuBill_ChiGoiYOVuongCuaChinhFolioPhong_KhongThemChoBillKhacKhiLaPhongCuoi()
    {
        var closed = _rig.SeedRoom(_rig.Reservation, status: 4);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, closed, _rig.WaterService, 3_000m);                                   // Folio phòng đã trả còn nợ
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -500_000m, nature: 1, paymentKind: 0);       // thu ở sổ quỹ chung
        var request = _rig.Request(FolioRig.Owner);

        var issues = await BillIssues(request, _rig.Room);   // phòng cuối ⇒ kiểm cả MAIN và Folio phòng đã trả

        issues.Single(x => x.FolioReservationRoomId == _rig.Room).Message.Should().EndWith(Hint);
        issues.Single(x => x.FolioReservationRoomId == closed).Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 3.000", "vướng của Folio khác không thêm gợi ý");
        issues.Single(x => x.FolioReservationRoomId is null).Message.Should().Be("Trang 1 của sổ quỹ chung thừa 500.000");
    }

    // ───────────── R-08-09-38: cùng gợi ý ở cổng Huỷ / NoShow ─────────────

    [Fact]
    public async Task Huy_PhiHuyOFolioPhongConNo_CocONamSoQuyChung_NoiGoiYChiOVuongFolioPhong()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room);                 // phí huỷ ghi ở Folio phòng
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -200_000m, nature: 1, paymentKind: 1);             // cọc ở sổ quỹ chung
        var request = _rig.Request(FolioRig.Owner);

        var issues = (await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room]))).Where(x => x.Code == "SO_DU_BILL").ToList();   // phòng cuối ⇒ kiểm cả MAIN

        issues.Single(x => x.FolioReservationRoomId == _rig.Room).Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 100.000. {Hint}");
        issues.Single(x => x.FolioReservationRoomId is null).Message.Should().Be("Trang 1 của sổ quỹ chung thừa 200.000", "vướng của sổ quỹ chung không thêm gợi ý");
    }

    [Fact]
    public async Task Huy_BillPhongConNo_SoQuyChungKhongAm_GiuNguyenCauGoc()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room);

        var issue = (await _rig.Request(FolioRig.Owner).Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room]))).Where(x => x.Code == "SO_DU_BILL").Should().ContainSingle().Which;

        issue.Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 100.000", "không có tiền đã thu ở sổ quỹ chung ⇒ không gợi ý");
    }

    [Fact]
    public async Task Huy_PhiHuyDuKienChuaGhi_CocONamSoQuyChung_GoiYTheoSoDuDaCongPhiDuKien()
    {
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -200_000m, nature: 1, paymentKind: 1);             // cọc ở sổ quỹ chung; Folio phòng chưa có gì
        var request = _rig.Request(FolioRig.Owner);

        var withoutFee = (await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room]))).Where(x => x.Code == "SO_DU_BILL").ToList();
        var withFee = (await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room]) { PlannedAmounts = [new FolioPlannedAmount(_rig.Room, 1, 100_000m)] })).Where(x => x.Code == "SO_DU_BILL").ToList();

        withoutFee.Should().ContainSingle("chỉ còn cọc ở sổ quỹ chung").Which.FolioReservationRoomId.Should().BeNull();
        withFee.Single(x => x.FolioReservationRoomId == _rig.Room).Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 100.000. {Hint}", "phí dự kiến cộng vào bill phòng, cọc vẫn ở sổ quỹ chung");
        withFee.Single(x => x.FolioReservationRoomId is null).Message.Should().Be("Trang 1 của sổ quỹ chung thừa 200.000");
    }

    // ───────────── R-08-03-13: gợi ý ở REFUND_CAP ─────────────

    private async Task<(string Message, long RowsBefore)> RefundAsync(decimal amount, int? folioRoom = -1, int page = 1)
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        var before = _rig.Transactions();
        var response = await request.Service.PostPayment(_rig.Payment(refund, amount, kind: 2, requestId: "h-1", folioRoom: folioRoom, page: page));
        await _rig.AssertRejectedAsync(request, response, "REFUND_CAP", before);
        return (response.Message, before);
    }

    [Fact]
    public async Task HoanTien_BillDichKhongThua_SoQuyChungDangThua_NoiGoiYSauCauGoc()
    {
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -100_000m, nature: 1, paymentKind: 0);

        var (message, _) = await RefundAsync(50_000m);

        message.Should().Be("Hoàn tiền vượt số khách đang thừa 0. Tiền thừa đang ở sổ quỹ chung (100.000), hãy hoàn ở đó");
        message.Should().StartWith("Hoàn tiền vượt số khách đang thừa 0", "câu gốc R-08-03-13 đứng nguyên ở đầu");
    }

    [Fact]
    public async Task HoanTien_BillDichConNo_BillKhacDangThua_VanNoiGoiY()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, useRoom: _rig.Room);   // bill đích còn nợ 20,000 (số dư dương ⇒ thừa = 0)
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -60_000m, nature: 1, paymentKind: 0);

        var (message, _) = await RefundAsync(10_000m);

        message.Should().Be("Hoàn tiền vượt số khách đang thừa 0. Tiền thừa đang ở sổ quỹ chung (60.000), hãy hoàn ở đó");
    }

    [Fact]
    public async Task HoanTien_BillDichChinhNoDangThua_KhongGoiYDuBillKhacCungThua()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -100_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -30_000m, nature: 1, paymentKind: 0);

        var (message, _) = await RefundAsync(150_000m);

        message.Should().Be("Hoàn tiền vượt số khách đang thừa 100.000", "bill đích có thừa ⇒ chỉ câu gốc");
    }

    [Fact]
    public async Task HoanTien_KhongBillNaoThua_GiuNguyenCauGoc()
    {
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 5_000m);

        var (message, _) = await RefundAsync(10_000m);

        message.Should().Be("Hoàn tiền vượt số khách đang thừa 0");
    }

    [Fact]
    public async Task HoanTien_GoiYBillThuaNhieuNhat_TenFolioPhongVaTrang_BoQuaFolioDaDongVaBillDaHuy()
    {
        var other = _rig.SeedRoom(_rig.Reservation);                    // phòng đang ở khác
        var closed = _rig.SeedRoom(_rig.Reservation, status: 4);        // phòng đã trả: không ghi được nữa
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -40_000m, nature: 1, paymentKind: 0, useRoom: other, page: 2);
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -90_000m, nature: 1, paymentKind: 0, useRoom: other, page: 3);
        _rig.SeedTransaction(_rig.Reservation, closed, _rig.CardService, -500_000m, nature: 1, paymentKind: 0);          // thừa nhiều hơn nhưng Folio đã đóng sổ
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -900_000m, nature: 1, paymentKind: 0, page: 100);  // bill đã huỷ (trang 100) không tính

        var (message, _) = await RefundAsync(10_000m);

        message.Should().Be($"Hoàn tiền vượt số khách đang thừa 0. Tiền thừa đang ở Folio phòng chưa xếp, trang 3 (90.000), hãy hoàn ở đó");
    }
}
