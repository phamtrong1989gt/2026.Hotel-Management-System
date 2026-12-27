using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// F-03-07 gộp khách (K72 / CMD-07) — test HÀNH VI (A-121 mục 6): hồ sơ bị gộp che + MergedIntoId; hồ sơ giữ KHÔNG nhận cột cá nhân; đồng ý chặt nhất; xoá đồng ý hồ sơ bị gộp;
/// đúng MỘT EV-30; nguyên tử (bên nhận lỗi ⇒ không đổi gì); trạng thái mong đợi lệch ⇒ ERR-STATE; cặp sai / khách sạn khác; RequestId.
/// </summary>
public sealed class CustomerMergeTests
{
    private static DateTime? UpdatedOf(CustomerServiceRig rig, int id)
    {
        var raw = rig.Rows($"SELECT UpdatedDate FROM \"Customer\" WHERE Id = {id}").Single();
        return string.IsNullOrEmpty(raw) ? null : DateTime.Parse(raw, CultureInfo.InvariantCulture);
    }

    private static MergeCustomerCommand Command(CustomerServiceRig rig, int keep, int merged, string requestId = "merge-1") => new()
    {
        KeepCustomerId = keep,
        MergedCustomerId = merged,
        Reason = "Trùng hồ sơ",
        RequestId = requestId,
        ExpectedKeepUpdatedDate = UpdatedOf(rig, keep),
        ExpectedMergedUpdatedDate = UpdatedOf(rig, merged),
    };

    private static void Consent(CustomerServiceRig rig, int customerId, ENotificationChannel channel, bool allowed)
        => rig.Rows($"UPDATE \"CustomerChannelConsent\" SET IsAllowed = {(allowed ? 1 : 0)}, ConsentSource = {(allowed ? "'HOP_THOAI'" : "NULL")} WHERE CustomerId = {customerId} AND Channel = {(int)channel}");

    [Fact]
    public async Task Merge_CheHoSoBiGop_GiuHoSoGiu_DongYChatNhat_MotEv30()
    {
        using var rig = new CustomerServiceRig();
        var keep = await CustomerAnonymizeTests.SeedFullAsync(rig, name: "Người Giữ", card: "111111111", phone: "0900000001");
        var merged = await CustomerAnonymizeTests.SeedFullAsync(rig, name: "Người Bị Gộp", card: "222222222", phone: "0900000002");
        Consent(rig, keep, ENotificationChannel.Email, true);
        Consent(rig, merged, ENotificationChannel.Email, true);
        Consent(rig, keep, ENotificationChannel.Sms, true);   // hồ sơ bị gộp SMS false ⇒ hồ sơ giữ SMS về false + nguồn trống
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.Merge(Command(rig, keep, merged));

        result.Status.Should().BeTrue(result.Message + string.Join(" | ", h.Logs.Entries.Select(x => x.Message + x.Exception?.Message)));
        rig.Rows($"SELECT FullName, IdentificationCard, Phone, Email, Address, Note, Birthday, IsAnonymized, MergedIntoId, IdentificationType FROM \"Customer\" WHERE Id = {merged}")
            .Should().Equal($"{CustomerRules.AnonymizedLabel}|||||||1|{keep}|{(int)EIdentificationType.CitizenId}");
        rig.Rows($"SELECT FullName, IdentificationCard, Phone, IsAnonymized, MergedIntoId FROM \"Customer\" WHERE Id = {keep}")
            .Should().Equal(["Người Giữ|111111111|0900000001|0|"], "hồ sơ giữ không nhận cột cá nhân nào (R-03-07-17)");
        rig.Rows($"SELECT COUNT(*) FROM \"CustomerChannelConsent\" WHERE CustomerId = {merged}").Should().Equal("0");
        rig.Rows($"SELECT Channel, IsAllowed, IFNULL(ConsentSource, '-') FROM \"CustomerChannelConsent\" WHERE CustomerId = {keep} ORDER BY Channel")
            .Should().Equal($"{(int)ENotificationChannel.Email}|1|HOP_THOAI", $"{(int)ENotificationChannel.Sms}|0|-");
        h.Events.Published.OfType<CustomerMergedEvent>().Should().ContainSingle(x => x.KeepCustomerId == keep && x.MergedCustomerId == merged && x.HotelId == 1);
        h.Events.Published.OfType<CustomerAnonymizedEvent>().Should().BeEmpty("gộp KHÔNG phát EV-24 (R-03-07-16)");
        rig.Rows($"SELECT IdDocRevision FROM \"Customer\" WHERE Id IN ({keep}, {merged})").Should().AllBe("0");
        var log = string.Join("\n", rig.ActivityLog());
        log.Should().Contain($"Gộp vào khách: (trống) → {keep}");
        foreach (var secret in new[] { "Người Bị Gộp", "222222222", "0900000002" })
            log.Should().NotContain(secret, "nhật ký gộp không chứa giá trị cá nhân (R-03-07-23)");
    }

    [Fact]
    public async Task Merge_BenNhanEv30Loi_KhongDoiGi()
    {
        using var rig = new CustomerServiceRig();
        var keep = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "333333333"));
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B", "444444444"));
        var logCount = rig.ActivityLog().Count;
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        h.Events.OnPublish = _ => throw new InvalidOperationException("bên nhận lỗi");

        var result = await h.Erasure.Merge(Command(rig, keep, merged));

        result.Status.Should().BeFalse();
        rig.Rows($"SELECT FullName, MergedIntoId, IsAnonymized FROM \"Customer\" WHERE Id = {merged}").Should().Equal(["B||0"], "R-03-07-13: nguyên tử");
        rig.Rows($"SELECT COUNT(*) FROM \"CustomerChannelConsent\" WHERE CustomerId = {merged}").Should().Equal("2");
        rig.ActivityLog().Should().HaveCount(logCount);
    }

    [Fact]
    public async Task Merge_HoSoDaDoiSauKhiMoHop_ErrState_KhongDoi()
    {
        using var rig = new CustomerServiceRig();
        var keep = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "555555555"));
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B", "666666666"));
        var command = Command(rig, keep, merged);
        command.ExpectedMergedUpdatedDate = new DateTime(2020, 1, 1);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.Merge(command);

        result.Status.Should().BeFalse();
        result.Data!.ResultCode.Should().Be(CommandRequestGuard.CodeErrState);
        rig.Rows($"SELECT MergedIntoId, IsAnonymized FROM \"Customer\" WHERE Id = {merged}").Should().Equal("|0");
    }

    [Fact]
    public async Task Merge_CapSai_KhachSanKhac_ThieuLyDo_DeuBiTuChoi()
    {
        using var rig = new CustomerServiceRig();
        var a = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "777777777"));
        var b = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B", "888888888"));
        var other = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("C", "999999999"));
        rig.MarkAnonymized(b);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        (await h.Erasure.Merge(Command(rig, a, a, "m1"))).Data!.ResultCode.Should().Be(CustomerErasureRules.CodeInvalidPair);
        (await h.Erasure.Merge(Command(rig, a, b, "m2"))).Data!.ResultCode.Should().Be(CustomerErasureRules.CodeInvalidPair, "hồ sơ đã ẩn danh không gộp được (R-03-07-4)");
        var noReason = Command(rig, a, b, "m3");
        noReason.Reason = " ";
        (await h.Erasure.Merge(noReason)).Message.Should().Be(CustomerErasureRules.MsgMergeReasonRequired);

        var cross = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        (await cross.Erasure.Merge(new MergeCustomerCommand { KeepCustomerId = a, MergedCustomerId = other, Reason = "x", RequestId = "m4" })).Status.Should().BeFalse();
        cross.Request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        rig.Rows($"SELECT MergedIntoId FROM \"Customer\" WHERE Id = {other}").Should().Equal(string.Empty);
    }

    [Fact]
    public async Task Merge_GuiLaiCungRequestId_KhongGopLanHai()
    {
        using var rig = new CustomerServiceRig();
        var keep = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A", "123123123"));
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B", "321321321"));
        var command = Command(rig, keep, merged, "dup");
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Erasure.Merge(command)).Status.Should().BeTrue();

        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        var replay = await h.Erasure.Merge(command);

        replay.Status.Should().BeTrue();
        replay.Data!.IsDuplicate.Should().BeTrue();
        h.Events.Published.Should().BeEmpty("không thêm EV-30 (R-03-07-27)");
    }
}
