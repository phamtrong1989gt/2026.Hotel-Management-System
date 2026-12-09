using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// F-03-05 ẩn danh hoá theo lô (thao tác con của K71) — test HÀNH VI: quét «Tạo trước ngày» bỏ khách bị chặn; lô theo CF-10; dòng bị chặn ⇒ Bỏ qua (không ghi);
/// dòng lỗi không hoàn lại dòng khác; Thử lại chỉ chạy dòng Lỗi; gửi lại cùng RequestId không chạy lần hai; EV-26 sau cùng của mỗi lô.
/// </summary>
public sealed class CustomerAnonymizeBatchTests
{
    private static async Task<List<int>> SeedAsync(CustomerServiceRig rig, int count)
    {
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
            ids.Add(await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer($"Lô {i}", $"BATCH{i:0000}")));
        return ids;
    }

    [Fact]
    public async Task Preview_ChiKhachTaoTruocNgay_BoKhachBiChan_DemCanhBao()
    {
        using var rig = new CustomerServiceRig();
        var ids = await SeedAsync(rig, 3);
        rig.Rows($"UPDATE \"Customer\" SET CreatedDate = '2025-06-01 00:00:00' WHERE Id IN ({ids[0]}, {ids[1]})");   // ids[2] tạo hôm nay ⇒ KHÔNG trước «Tạo trước ngày» = hôm nay
        var check = new FakeGateCheck { Decide = (r, _) => [.. r.CustomerIds.Where(x => x == ids[0]).Select(x => FakeGateCheck.Block(x)), .. r.CustomerIds.Where(x => x == ids[1]).Select(FakeGateCheck.Warn)] };
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);

        var page = await h.Erasure.PreviewAnonymizeBatch(new AnonymizeBatchPreviewCommand { CreatedBefore = CustomerRules.TodayVietnam() });

        page.Status.Should().BeTrue(page.Message);
        page.Data!.TotalCount.Should().Be(2);
        page.Data.IsFinished.Should().BeTrue();
        page.Data.Rows.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.CustomerAnonymizeCandidateDTO>(x => x.Id == ids[1] && x.WarningCount == 1);
        check.Calls.Should().Be(1, "GATE-11 dạng tập: một lần cho cả trang");

        var bad = await h.Erasure.PreviewAnonymizeBatch(new AnonymizeBatchPreviewCommand { CreatedBefore = CustomerRules.TodayVietnam().AddDays(1) });
        bad.Status.Should().BeFalse();
        bad.Field.Should().Be(nameof(AnonymizeBatchPreviewCommand.CreatedBefore));
    }

    [Fact]
    public async Task AnonymizeBatch_ChiaLoCf10_BoQuaDongBiChan_DongLoiKhongHoanLaiDongKhac_ThuLai()
    {
        using var rig = new CustomerServiceRig();
        rig.Rows("UPDATE Hotel SET MaxRoomsPerReservation = 2 WHERE Id = 1");
        var ids = await SeedAsync(rig, 4);
        var check = new FakeGateCheck { Decide = (r, _) => [.. r.CustomerIds.Where(x => x == ids[1]).Select(x => FakeGateCheck.Block(x))] };
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);
        h.Events.OnPublish = e => e is CustomerAnonymizedEvent a && a.CustomerId == ids[2] ? throw new InvalidOperationException("lỗi ghi giả") : Task.CompletedTask;

        var result = await h.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = ids, Reason = "Hết thời hạn lưu", RequestId = "lo-1" });

        result.Status.Should().BeTrue(result.Message + string.Join(" | ", h.Logs.Entries.Select(x => x.Message)));
        result.Data!.Items.Select(x => x.BatchId).Distinct().Should().HaveCount(2, "CF-10 = 2 ⇒ hai lô");
        result.Data.Items.Select(x => (x.CustomerId, x.Result)).Should().Equal(
            (ids[0], EBatchItemResult.Processed), (ids[1], EBatchItemResult.Skipped), (ids[2], EBatchItemResult.Error), (ids[3], EBatchItemResult.Processed));
        rig.Rows($"SELECT Id, IsAnonymized FROM \"Customer\" WHERE Id IN ({string.Join(",", ids)}) ORDER BY Id")
            .Should().Equal($"{ids[0]}|1", $"{ids[1]}|0", $"{ids[2]}|0", $"{ids[3]}|1");
        rig.Rows($"SELECT FullName FROM \"Customer\" WHERE Id = {ids[2]}").Should().Equal(["Lô 2"], "dòng lỗi đã rollback và KHÔNG bị lưu nhầm ở lần lưu sau (bỏ thay đổi đang theo dõi)");
        rig.Rows("SELECT RequestId, Status FROM \"BatchOperation\" ORDER BY BatchId").Should().Equal($"lo-1#1|{(int)EBatchStatus.Completed}", $"lo-1#2|{(int)EBatchStatus.CompletedWithErrors}");
        h.Events.Published.OfType<CustomerAnonymizeBatchFinishedEvent>().Should().HaveCount(2);
        h.Events.Published.OfType<CustomerAnonymizedEvent>().Where(x => x.CustomerId != ids[2]).Should().OnlyContain(x => x.BatchId != null);

        var resend = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);
        (await resend.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = ids, Reason = "Hết thời hạn lưu", RequestId = "lo-1" })).Status.Should().BeTrue();
        resend.Events.Published.OfType<CustomerAnonymizedEvent>().Should().BeEmpty("gửi lại cùng RequestId không chạy lại dòng đã có kết quả");

        var retry = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);
        var retried = await retry.Erasure.RetryAnonymizeBatch(new RetryAnonymizeBatchCommand { BatchRequestId = "lo-1", Reason = "Thử lại" });
        retried.Data!.Items.Single(x => x.CustomerId == ids[2]).Result.Should().Be(EBatchItemResult.Processed);
        retry.Events.Published.OfType<CustomerAnonymizedEvent>().Should().ContainSingle(x => x.CustomerId == ids[2], "Thử lại CHỈ chạy dòng Lỗi");
        rig.Rows("SELECT Status FROM \"BatchOperation\" WHERE RequestId = 'lo-1#2'").Should().Equal($"{(int)EBatchStatus.Completed}");
    }

    [Fact]
    public async Task AnonymizeBatch_KhachKhachSanKhac_TuChoiCaLenh()
    {
        using var rig = new CustomerServiceRig();
        var own = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "OWN00001"));
        var other = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("B", "OTH00001"));
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.AnonymizeBatch(new AnonymizeBatchCommand { CustomerIds = [own, other], Reason = "x", RequestId = "lo-x" });

        result.Status.Should().BeFalse();
        rig.Rows("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Equal("0");
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id IN ({own}, {other})").Should().AllBe("0");
    }
}
