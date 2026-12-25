using App.Modules.PMS.Application;
using FluentAssertions;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// R-08-11-39 qua <c>FolioService.CancelTransaction</c> THẬT (F-08-04): Receivable GỐC đã được phân bổ bởi phiếu thu CHƯA đảo ⇒ chặn CẢ lệnh <c>RECEIVABLE_ALLOCATED</c> kèm <c>BlockedIds</c>, không ghi;
/// đảo phiếu (K21) rồi huỷ ⇒ được; Receivable chưa phân bổ ⇒ huỷ được. Đối chứng đột biến: Folio KHÔNG tiêm bộ kiểm ⇒ lệnh lọt (chứng minh test bắt được việc bỏ kiểm).
/// R-08-11-54 (dev 2026-12-23): huỷ Receivable làm công nợ đối tác SAU huỷ nhỏ hơn 0 (phiếu thu không phân bổ vào Receivable đó) ⇒ <c>DEBT_NEGATIVE_AFTER_CANCEL</c>, chặn cả lệnh, không ghi; sau huỷ đúng 0 hoặc dương ⇒ được.
/// </summary>
public sealed class PartnerReceiptFolioCancelTests : IDisposable
{
    private readonly PartnerReceiptRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Đơn của giàn Folio (phòng-đơn Checkin) chuyển sang đối tác A rồi gieo một Receivable hôm nay ở Folio phòng-đơn, trang 1.</summary>
    private int SeedReceivableOnFolio(decimal amount = 100m)
    {
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerId = {_rig.PartnerA} WHERE Id = {_rig.Folio.Reservation}");
        return _rig.Folio.SeedTransaction(_rig.Folio.Reservation, _rig.Folio.Room, _rig.ReceivableService, -amount, nature: 1, paymentKind: 3);
    }

    private async Task<int> AllocateAsync(int tx, decimal amount, string requestId)
    {
        var created = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, amount, requestId, null, null, (tx, amount)));
        created.Status.Should().BeTrue(created.Message);
        return created.Data.ReceiptId;
    }

    [Fact]
    public async Task HuyReceivableDaPhanBo_ChanCaLenh_KemBlockedIds_KhongGhi()
    {
        var tx = SeedReceivableOnFolio();
        await AllocateAsync(tx, 60m, "pr-1");
        var before = _rig.Transactions();

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-1", "Ghi nhầm", tx));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeReceivableAllocated, response.Message);
        response.Message.Should().Contain(PartnerReceiptRules.MsgReceivableAllocated);
        response.Data.BlockedIds.Should().Equal(tx);
        _rig.Transactions().Should().Be(before, "từ chối cả lệnh, không ghi dòng đảo dấu");
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id = {tx}").Should().Equal("1");
    }

    [Fact]
    public async Task DaoPhieuThuRoiHuy_DuocHuy()
    {
        var tx = SeedReceivableOnFolio();
        var receipt = await AllocateAsync(tx, 60m, "pr-2");
        (await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(receipt, "rv-2"))).Status.Should().BeTrue();

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-2", "Ghi nhầm", tx));

        response.Status.Should().BeTrue(response.Message);
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id = {tx}").Should().Equal("100");
    }

    [Fact]
    public async Task ReceivableChuaPhanBo_HuyDuoc()
    {
        var tx = SeedReceivableOnFolio();

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-3", "Ghi nhầm", tx));

        response.Status.Should().BeTrue(response.Message);
    }

    [Fact]
    public async Task DoiChungDotBien_FolioKhongTiemBoKiem_LenhLot()
    {
        var tx = SeedReceivableOnFolio();
        await AllocateAsync(tx, 60m, "pr-4");

        var response = await _rig.FolioCancelService(withCheck: false, withDebtCheck: false).CancelTransaction(_rig.Folio.Cancel("c-4", "Ghi nhầm", tx));

        response.Status.Should().BeTrue("bỏ kiểm ⇒ huỷ lọt — chính ca này làm test chặn ở trên có nghĩa");
    }

    [Fact]
    public async Task HuyReceivable_PhieuThuKhongPhanBo_CongNoSauHuyAm_ChanCaLenh_KemBlockedIds_KhongGhi()
    {
        var tx = SeedReceivableOnFolio(100m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-5"))).Status.Should().BeTrue();   // thu 60, KHÔNG phân bổ ⇒ công nợ 40
        var before = _rig.Transactions();

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-5", "Ghi nhầm", tx));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, response.Message);
        response.Message.Should().Contain("âm 60", "công nợ sau huỷ = 40 − 100 = −60, câu báo viết số kiểu Việt và không hiện mã kỹ thuật");
        response.Data.BlockedIds.Should().Equal(tx);
        _rig.Transactions().Should().Be(before, "từ chối cả lệnh, không ghi dòng đảo dấu");
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id = {tx}").Should().Equal("1");
    }

    [Fact]
    public async Task HuyReceivable_CongNoSauHuyDungBangKhong_Duoc()
    {
        var tx = SeedReceivableOnFolio(100m);
        SeedReceivableOnFolio(60m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-6"))).Status.Should().BeTrue();   // nợ 160, thu 60 ⇒ 100; huỷ 100 ⇒ đúng 0

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-6", "Ghi nhầm", tx));

        response.Status.Should().BeTrue(response.Message);
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id = {tx}").Should().Equal("100");
    }

    [Fact]
    public async Task HuyReceivable_CongNoSauHuyConDuong_Duoc()
    {
        SeedReceivableOnFolio(100m);
        var small = SeedReceivableOnFolio(30m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-7"))).Status.Should().BeTrue();   // nợ 130, thu 60 ⇒ 70; huỷ 30 ⇒ 40

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-7", "Ghi nhầm", small));

        response.Status.Should().BeTrue(response.Message);
    }

    [Fact]
    public async Task HuyNhieuReceivableCungDoiTac_CongNoSauHuyAm_ChanCaLenh_ChiGiaoDichLamGiamCongNo()
    {
        var big = SeedReceivableOnFolio(100m);
        var small = SeedReceivableOnFolio(50m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-8"))).Status.Should().BeTrue();   // nợ 150, thu 60 ⇒ 90; huỷ cả hai ⇒ −60

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-8", "Ghi nhầm", big, small));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, response.Message);
        response.Data.BlockedIds.Should().BeEquivalentTo(new[] { big, small }, "cả hai Receivable của đối tác nằm trong BlockedIds (ca cộng dồn riêng ở test HuyHaiReceivableCungDoiTac_…)");
        (await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-8b", "Ghi nhầm", small))).Status.Should().BeTrue("huỷ riêng dòng 50 ⇒ công nợ 40, được");
    }

    [Fact]
    public async Task HuyHaiReceivableCungDoiTac_MoiCaiRiengDuoc_CongLaiAm_ChanCaHai_KhongSoTungDong()
    {
        var a = SeedReceivableOnFolio(30m);
        var b = SeedReceivableOnFolio(30m);
        SeedReceivableOnFolio(30m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 40m, "pr-10"))).Status.Should().BeTrue();   // nợ 90, thu 40 ⇒ 50; huỷ riêng một dòng 30 ⇒ 20 (được); huỷ cả hai ⇒ 50 − 60 = −10

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-10", "Ghi nhầm", a, b));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, response.Message);
        response.Message.Should().Contain("âm 10", "công nợ sau huỷ = 50 − 60 = −10; mỗi dòng riêng đều dương nên chỉ cộng dồn theo đối tác mới bắt được");
        response.Data.BlockedIds.Should().BeEquivalentTo(new[] { a, b });
        (await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-10b", "Ghi nhầm", a))).Status.Should().BeTrue("huỷ riêng dòng 30 ⇒ công nợ 20, được");
    }

    [Fact]
    public async Task PhieuThuKhongPhanBo_BiDaoRoiHuyReceivable_ChanTruocKhiDao_DuocSauKhiDao()
    {
        var tx = SeedReceivableOnFolio(100m);
        var receipt = (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-11"))).Data.ReceiptId;   // thu 60 KHÔNG phân bổ ⇒ công nợ 40 (phiếu CÓ phân bổ sẽ bị R-08-11-39 che, không thử được điều kiện công nợ)

        var blocked = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-11", "Ghi nhầm", tx));
        (await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(receipt, "rv-11"))).Status.Should().BeTrue();   // đảo phiếu ⇒ công nợ 100
        var allowed = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-11b", "Ghi nhầm", tx));

        blocked.Status.Should().BeFalse();
        blocked.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, blocked.Message);
        allowed.Status.Should().BeTrue(allowed.Message + " — phiếu đã đảo thì không còn tính vào công nợ, huỷ xong công nợ đúng 0");
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id = {tx}").Should().Equal("100");
    }

    [Fact]
    public async Task CongNoDaAmSan_HuyThemReceivable_VanChan_KhongBoQuaViAmTuTruoc()
    {
        var big = SeedReceivableOnFolio(100m);
        var small = SeedReceivableOnFolio(30m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-12"))).Status.Should().BeTrue();   // nợ 130, thu 60 ⇒ 70
        (await _rig.FolioCancelService(withDebtCheck: false).CancelTransaction(_rig.Folio.Cancel("c-12", "Ghi nhầm", big))).Status.Should().BeTrue();   // dữ liệu cũ / đường chưa kiểm: huỷ 100 ⇒ công nợ −30

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-12b", "Ghi nhầm", small));

        response.Status.Should().BeFalse("công nợ đã âm sẵn (−30) mà huỷ thêm 30 ⇒ −60: vẫn chặn, không coi «đã âm rồi nên thôi»");
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, response.Message);
        response.Message.Should().Contain("âm 60");
        response.Data.BlockedIds.Should().Equal(small);
    }

    [Fact]
    public async Task ReceivableDaHuyNamCungLenh_KhongTinhHaiLan_ReceivableConLaiKhongBiChanOan()
    {
        var cancelled = SeedReceivableOnFolio(100m);
        var other = SeedReceivableOnFolio(30m);
        SeedReceivableOnFolio(100m);
        (await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-13", "Ghi nhầm", cancelled))).Status.Should().BeTrue();   // nợ 230 ⇒ 130; dòng này đã ở trang 100, ra khỏi công nợ
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "pr-13"))).Status.Should().BeTrue();   // thu 10 ⇒ công nợ 120

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-13b", "Ghi nhầm", cancelled, other));

        response.Status.Should().BeFalse("dòng đã huỷ không huỷ lại được (GATE-07)");
        response.Data.BlockedIds.Should().Equal(cancelled);   // dòng còn lại KHÔNG bị chặn oan: nếu tính cả dòng đã huỷ thì 120 − 100 − 30 = −10 và other bị kéo vào
        response.Data.ResultCode.Should().NotBe(PartnerReceiptRules.CodeDebtNegativeAfterCancel);
        (await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-13c", "Ghi nhầm", other))).Status.Should().BeTrue("riêng dòng 30 ⇒ công nợ 90, được");
    }

    [Fact]
    public async Task KiemCongNo_GoiThang_DongDaHuyTrongDanhSach_KhongTinhHaiLan()
    {
        var cancelled = SeedReceivableOnFolio(100m);
        var other = SeedReceivableOnFolio(30m);
        SeedReceivableOnFolio(100m);
        (await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-16", "Ghi nhầm", cancelled))).Status.Should().BeTrue();   // nợ 230 ⇒ 130; dòng này ra khỏi công nợ (trang 100)
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "pr-16"))).Status.Should().BeTrue();   // thu 10 ⇒ công nợ 120

        var negative = await _rig.DebtCancelCheck().GetNegativeAfterCancelAsync([cancelled, other], PartnerReceiptRig.Today);

        negative.Should().BeEmpty("dòng đã huỷ không trừ lần hai: 120 − 30 = 90 ≥ 0; tính cả dòng đã huỷ thì 120 − 130 = −10 và cả hai bị đánh dấu");
    }

    [Fact]
    public async Task PhieuThuCuaKhachSanKhac_KhongTinhVaoCongNoCuaKhachSanNay()
    {
        var tx = SeedReceivableOnFolio(100m);
        SeedReceivableOnFolio(100m);   // công nợ khách sạn 1 = 200, không có phiếu thu
        _rig.Base.SeedRaw("PartnerReceipt", ("HotelId", 2), ("PartnerId", _rig.PartnerA), ("ServiceId", _rig.ReceivableService), ("Kind", 0), ("Amount", 500m), ("DateSystem", "2026-11-01 00:00:00"), ("CreatedDate", "2026-11-01 00:00:00"), ("CreatedUser", 0));   // dữ liệu lệch H1: phiếu của khách sạn 2 mang PartnerId của đối tác khách sạn 1

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-14", "Ghi nhầm", tx));

        response.Status.Should().BeTrue(response.Message + " — nếu phiếu 500 của khách sạn khác bị tính thì 200 − 500 − 100 < 0 và huỷ bị chặn oan");
    }

    [Fact]
    public async Task GiaoDichCongNoCuaKhachSanKhac_KhongTinhVaoCongNoCuaKhachSanNay()
    {
        var tx = SeedReceivableOnFolio(100m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-15"))).Status.Should().BeTrue();   // nợ 100, thu 60 ⇒ 40 ⇒ huỷ 100 thành −60
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "H2-LECH", hotelId: 2), 1000m, PartnerReceiptRig.Today, hotelId: 2);   // dữ liệu lệch H1: Receivable của khách sạn 2 mang PartnerId của đối tác khách sạn 1

        var response = await _rig.FolioCancelService().CancelTransaction(_rig.Folio.Cancel("c-15", "Ghi nhầm", tx));

        response.Status.Should().BeFalse("công nợ khách sạn 1 vẫn là 40; nếu tính nhầm Receivable 1000 của khách sạn 2 thì công nợ 1040 và huỷ lọt");
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeDebtNegativeAfterCancel, response.Message);
    }

    [Fact]
    public async Task DoiChungDotBien_FolioKhongTiemBoKiemCongNo_LenhLotLamCongNoAm()
    {
        var tx = SeedReceivableOnFolio(100m);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "pr-9"))).Status.Should().BeTrue();

        var response = await _rig.FolioCancelService(withDebtCheck: false).CancelTransaction(_rig.Folio.Cancel("c-9", "Ghi nhầm", tx));

        response.Status.Should().BeTrue("bỏ kiểm công nợ ⇒ huỷ lọt và công nợ đối tác thành −60 — chính ca này làm test chặn ở trên có nghĩa");
    }
}
