using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using FluentAssertions;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// K21 «Đảo phiếu thu công nợ» (R-08-11-35…37, 50): chỉ GHI THÊM phiếu Kind 1, phiếu gốc và phân bổ giữ nguyên, công nợ + phần còn nợ trở lại; không đảo hai lần / không đảo phiếu đảo; lý do bắt buộc; IDOR khách sạn khác.
/// </summary>
public sealed class PartnerReceiptReverseTests : IDisposable
{
    private readonly PartnerReceiptRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<(int Receipt, int Tx)> SeedPaidAsync()
    {
        var order = _rig.SeedOrder(_rig.PartnerA, "BK-R");
        var tx = _rig.SeedReceivable(order, 100m, PartnerReceiptRig.Today.AddDays(-20));
        var created = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 80m, "seed", null, null, (tx, 60m)));
        created.Status.Should().BeTrue(created.Message);
        return (created.Data.ReceiptId, tx);
    }

    [Fact]
    public async Task DaoPhieu_GhiThemPhieuDao_GocVaPhanBoGiuNguyen_CongNoTroLai()
    {
        var (receipt, tx) = await SeedPaidAsync();
        (await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA)).Data.Debt.Should().Be(20m);
        var request = _rig.Request();

        var response = await request.Service.Reverse(PartnerReceiptRig.Reverse(receipt, "rv1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.DebtAfter.Should().Be(100m);
        _rig.Base.Rows($"SELECT Kind || '|' || CAST(Amount AS INTEGER) || '|' || ReversesReceiptId || '|' || Note || '|' || (PaymentRef IS NULL) FROM \"PartnerReceipt\" WHERE Id = {response.Data.ReceiptId}")
            .Should().Equal($"1|80|{receipt}|Ghi nhầm số tiền|1");
        _rig.Receipts().Should().Be(2);
        _rig.Allocations().Should().Be(1, "phiếu đảo không có dòng phân bổ; dòng cũ KHÔNG xoá (R-08-11-8)");
        request.Journal.Should().Equal("time:S:tx=True", $"partner:{_rig.PartnerA}:X:tx=True");
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{response.Data.ReceiptId}'").Should().ContainSingle(x => x.StartsWith("ReversePartnerReceipt") && x.Contains($"đảo phiếu thu {receipt}"));

        var lines = await _rig.Request().Service.SearchReceivablesAsync(new PartnerReceivableSearchPagedCommand { PartnerId = _rig.PartnerA });
        lines.Data.Single().Outstanding.Should().Be(100m);
        var receipts = await _rig.Request().Service.SearchReceiptsAsync(new PartnerReceiptSearchPagedCommand { PartnerId = _rig.PartnerA });
        receipts.Data.Single(x => x.Id == receipt).IsReversed.Should().BeTrue();
        (await _rig.Request().AllocationCheck.GetAllocatedAsync([tx])).Should().BeEmpty("phân bổ của phiếu đã đảo thôi chặn huỷ / đảo dấu (R-08-11-39)");
    }

    [Fact]
    public async Task DaoHaiLan_Chan_DaoPhieuDao_Chan()
    {
        var (receipt, _) = await SeedPaidAsync();
        var first = await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(receipt, "rv1"));

        var again = await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(receipt, "rv2"));
        var ofReversal = await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(first.Data.ReceiptId, "rv3"));

        again.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeReverseNotAllowed);
        ofReversal.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeReverseNotAllowed);
        _rig.Receipts().Should().Be(2);
        (await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA)).Data.Debt.Should().Be(100m, "đảo hai lần không cộng công nợ hai lần");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task ThieuLyDo_Chan(string? reason)
    {
        var (receipt, _) = await SeedPaidAsync();

        var response = await _rig.Request().Service.Reverse(PartnerReceiptRig.Reverse(receipt, "nr", reason));

        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeReasonRequired);
        response.Field.Should().Be("Reason");
        _rig.Receipts().Should().Be(1);
    }

    [Fact]
    public async Task PhieuKhachSanKhac_TuChoi()
    {
        var (receipt, _) = await SeedPaidAsync();

        var response = await _rig.Request(departmentId: 22).Service.Reverse(PartnerReceiptRig.Reverse(receipt, "idor"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeHotelMismatch);
        _rig.Receipts().Should().Be(1);
    }

    [Fact]
    public async Task KiemPhanBo_TraDungGiaoDichDangPhanBo_BoQuaMaKhongCo()
    {
        var (_, tx) = await SeedPaidAsync();

        (await _rig.Request().AllocationCheck.GetAllocatedAsync([tx, 999_999])).Should().BeEquivalentTo([tx]);
    }
}
