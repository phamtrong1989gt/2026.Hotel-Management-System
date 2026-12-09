using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Gắn / gỡ gắn đền bù đã ghi (F-13-02 R-13-02-22…27) và hoàn tiền sau Check-out (F-13-03 R-13-03-22…27) — CHỈ liên kết, đọc giao dịch qua VW-05 (A-116 DEV CHỐT 3): đúng đơn, đúng khách sạn, chưa huỷ, đúng loại, chưa gắn khiếu nại khác.
/// </summary>
public sealed class ComplaintLinkTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GanDenBu_GiaoDichHopLe_GanDuoc_KhongGhiTien_UngVienBienMat()
    {
        var (id, stamp) = await _rig.CreateAsync("l0");
        var tx = SeedCompensation(-30_000m);
        var before = _rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\"");

        var candidates = await _rig.Request().Service.CompensationCandidates(id);
        candidates.Data.Should().ContainSingle(x => x.Id == tx && x.Amount == 30_000m);

        var response = await _rig.Request().Service.LinkCompensation(Link(id, stamp, tx, "l1", reason: " gắn nhầm trước đó "));
        response.Status.Should().BeTrue(response.Message);
        (await _rig.StateAsync(id)).Transaction.Should().Be(tx);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\"").Should().Be(before, "gắn KHÔNG ghi tiền");
        (await _rig.Request().Service.CompensationCandidates(id)).Data.Should().BeEmpty("giao dịch đã gắn không còn là ứng viên");
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id").Should().Contain($"TransactionId: trống → {tx}").And.Contain("Lý do gắn: 'gắn nhầm trước đó'");
    }

    [Fact]
    public async Task GanDenBu_SaiDon_DoanhThuDuong_DaHuy_HoanTien_KhongDuDieuKien()
    {
        var (id, stamp) = await _rig.CreateAsync("n0");
        var (otherOrder, _) = _rig.Folio.SeedOtherBooking(1, "BK-9");
        var wrongOrder = _rig.Folio.SeedTransaction(otherOrder, null, _rig.CompensationService, -10_000m, bindingCode: "COMPENSATION");
        var positive = _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, 10_000m, bindingCode: "COMPENSATION");
        var cancelled = SeedCompensation(-10_000m, page: 100);
        _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, 10_000m, page: 100, referentId: cancelled, referentType: 1);
        var refund = SeedRefund(20_000m);

        foreach (var (tx, key) in new[] { (wrongOrder, "n1"), (positive, "n2"), (cancelled, "n3"), (refund, "n4") })
        {
            var response = await _rig.Request().Service.LinkCompensation(Link(id, stamp, tx, key));
            response.Data.ResultCode.Should().Be("TRANSACTION_NOT_ELIGIBLE", $"giao dịch {key}");
            response.Message.Should().Be("Giao dịch không đủ điều kiện để gắn vào khiếu nại này");
        }
        (await _rig.StateAsync(id)).Transaction.Should().BeNull();
    }

    [Fact]
    public async Task GanDenBu_DaGanKhieuNaiKhac_AlreadyLinked()
    {
        var (first, s1) = await _rig.CreateAsync("a0");
        var (second, s2) = await _rig.CreateAsync("a1", category: _rig.Category2);
        var tx = SeedCompensation(-5_000m);
        (await _rig.Request().Service.LinkCompensation(Link(first, s1, tx, "a2"))).Status.Should().BeTrue();

        var response = await _rig.Request().Service.LinkCompensation(Link(second, s2, tx, "a3"));
        response.Data.ResultCode.Should().Be("TRANSACTION_ALREADY_LINKED");
        response.Message.Should().Be("Giao dịch đền bù này đã gắn cho khiếu nại khác");
    }

    [Fact]
    public async Task GoGanDenBu_LyDoBatBuoc_DatTrong_GiaoDichConO_Folio_GanLaiDuoc()
    {
        var (id, stamp) = await _rig.CreateAsync("u0");
        var tx = SeedCompensation(-5_000m);
        var linked = await _rig.Request().Service.LinkCompensation(Link(id, stamp, tx, "u1"));

        var noReason = await _rig.Request().Service.UnlinkCompensation(Unlink(id, linked.Data.UpdatedDate!.Value, tx, "u2", " "));
        noReason.Field.Should().Be("Reason");
        noReason.Message.Should().Be("Bạn chưa nhập lý do gỡ gắn");

        var response = await _rig.Request().Service.UnlinkCompensation(Unlink(id, linked.Data.UpdatedDate!.Value, tx, "u3", "Gắn nhầm khiếu nại"));
        response.Status.Should().BeTrue(response.Message);
        (await _rig.StateAsync(id)).Transaction.Should().BeNull();
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE Id = {tx} AND Page = 1").Should().Be(1, "giao dịch vẫn còn ở Folio");
        (await _rig.Request().Service.CompensationCandidates(id)).Data.Should().ContainSingle(x => x.Id == tx);

        var empty = await _rig.Request().Service.UnlinkCompensation(Unlink(id, response.Data.UpdatedDate!.Value, null, "u4", "x"));
        empty.Data.ResultCode.Should().Be("NOT_LINKED");
    }

    [Fact]
    public async Task GanGoGan_KhiDaXong_ComplaintClosed_KhiLechMoc_ErrState()
    {
        var (id, stamp) = await _rig.CreateAsync("x0");
        var tx = SeedCompensation(-5_000m);
        var stale = await _rig.Request().Service.LinkCompensation(Link(id, stamp.AddSeconds(-1), tx, "x1"));
        stale.Data.ResultCode.Should().Be("ERR-STATE");

        var resolved = await _rig.Request().Service.Resolve(new ResolveComplaintCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ResolvedNote = "Xong", RequestId = "x2" });
        var closed = await _rig.Request().Service.LinkCompensation(Link(id, resolved.Data.UpdatedDate!.Value, tx, "x3", status: EComplaintStatus.Resolved));
        closed.Data.ResultCode.Should().Be("COMPLAINT_CLOSED");
        closed.Message.Should().Be("Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi gắn đền bù");
    }

    [Fact]
    public async Task GanHoanTien_DieuChinhRefundDuong_Duoc_RefundThuong_KhongDuoc_GoGan()
    {
        var (id, stamp) = await _rig.CreateAsync("h0");
        var normalRefund = SeedRefund(15_000m, postMode: 0);
        var adjustment = SeedRefund(20_000m);

        var candidates = await _rig.Request().Service.RefundCandidates(id);
        candidates.Data.Select(x => x.Id).Should().Equal(adjustment);

        var wrong = await _rig.Request().Service.LinkRefund(Link(id, stamp, normalRefund, "h1"));
        wrong.Data.ResultCode.Should().Be("TRANSACTION_NOT_ELIGIBLE");
        wrong.Message.Should().Be("Giao dịch hoàn tiền không đủ điều kiện để gắn vào khiếu nại này");

        var linked = await _rig.Request().Service.LinkRefund(Link(id, stamp, adjustment, "h2"));
        linked.Status.Should().BeTrue(linked.Message);
        var state = await _rig.StateAsync(id);
        state.Refund.Should().Be(adjustment);
        state.Transaction.Should().BeNull("gắn hoàn tiền không đụng TransactionId");

        var again = await _rig.Request().Service.LinkRefund(Link(id, state.Stamp, adjustment, "h3", expected: adjustment));
        again.Data.ResultCode.Should().Be("REFUND_EXISTS");

        var unlinked = await _rig.Request().Service.UnlinkRefund(Unlink(id, state.Stamp, adjustment, "h4", "Không liên quan"));
        unlinked.Status.Should().BeTrue(unlinked.Message);
        (await _rig.StateAsync(id)).Refund.Should().BeNull();
    }

    [Fact]
    public async Task ChiTiet_KhoiDenBuHoanTien_DaHuy_VaDemDenBuChuaGan()
    {
        var (id, stamp) = await _rig.CreateAsync("d0");
        var tx = SeedCompensation(-7_000m);
        var free = SeedCompensation(-3_000m);
        await _rig.Request().Service.LinkCompensation(Link(id, stamp, tx, "d1"));

        var detail = await _rig.Request().Service.GetById(id);
        detail.Data.Compensation!.Id.Should().Be(tx);
        detail.Data.Compensation.Amount.Should().Be(7_000m);
        detail.Data.HasActiveCompensation.Should().BeTrue();
        detail.Data.UnlinkedCompensationCount.Should().Be(0, "đã có đền bù hiệu lực thì không nhắc");

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {tx}");
        _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, 7_000m, page: 100, referentId: tx, referentType: 1);
        var after = await _rig.Request().Service.GetById(id);
        after.Data.Compensation!.IsCancelled.Should().BeTrue();
        after.Data.HasActiveCompensation.Should().BeFalse();
        after.Data.UnlinkedCompensationCount.Should().Be(1, $"giao dịch {free} chưa gắn (R-13-03-10)");
    }

    private int SeedCompensation(decimal total, int page = 1)
        => _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, total, page: page, bindingCode: "COMPENSATION");

    private int SeedRefund(decimal total, byte postMode = 1)
        => _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.Folio.CashService, total, nature: 1, paymentKind: 2, postMode: postMode);

    private static LinkComplaintTransactionCommand Link(int id, DateTime stamp, int tx, string requestId, string? reason = null, EComplaintStatus status = EComplaintStatus.Open, int? expected = null) => new()
    {
        Id = id, ExpectedStatus = status, ExpectedUpdatedDate = stamp, ExpectedTransactionId = expected, TransactionId = tx, Reason = reason, RequestId = requestId,
    };

    private static UnlinkComplaintTransactionCommand Unlink(int id, DateTime stamp, int? tx, string requestId, string reason) => new()
    {
        Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ExpectedTransactionId = tx, Reason = reason, RequestId = requestId,
    };
}
