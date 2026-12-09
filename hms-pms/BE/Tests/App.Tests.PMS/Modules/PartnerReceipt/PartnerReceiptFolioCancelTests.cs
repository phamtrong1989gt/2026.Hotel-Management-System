using App.Modules.PMS.Application;
using FluentAssertions;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// R-08-11-39 qua <c>FolioService.CancelTransaction</c> THẬT (F-08-04): Receivable GỐC đã được phân bổ bởi phiếu thu CHƯA đảo ⇒ chặn CẢ lệnh <c>RECEIVABLE_ALLOCATED</c> kèm <c>BlockedIds</c>, không ghi;
/// đảo phiếu (K21) rồi huỷ ⇒ được; Receivable chưa phân bổ ⇒ huỷ được. Đối chứng đột biến: Folio KHÔNG tiêm bộ kiểm ⇒ lệnh lọt (chứng minh test bắt được việc bỏ kiểm).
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

        var response = await _rig.FolioCancelService(withCheck: false).CancelTransaction(_rig.Folio.Cancel("c-4", "Ghi nhầm", tx));

        response.Status.Should().BeTrue("bỏ kiểm ⇒ huỷ lọt — chính ca này làm test chặn ở trên có nghĩa");
    }
}
