using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// F-03-05 ẩn danh hoá MỘT khách (K71) — test HÀNH VI (A-121 mục 6; lessons #29): che đúng 7 cột, giữ loại giấy tờ / hạng / quốc tịch, xoá đồng ý, KHÔNG đảo ngược được,
/// nhật ký không giá trị cá nhân, RequestId (ERR-DUP / ERR-STATE), IDOR, GATE-11 (chặn / lỗi / vướng mới dưới giao dịch), nguyên tử khi bên nhận EV-24 lỗi.
/// </summary>
public sealed class CustomerAnonymizeTests
{
    private const string Name = "Nguyễn Văn Bí Mật";
    private const string Card = "079123456789";
    private const string Phone = "0912345678";
    private const string Email = "bimat@example.com";
    private const string Address = "12 Đường Riêng Tư";
    private const string Note = "Dị ứng hải sản";

    internal static async Task<int> SeedFullAsync(CustomerServiceRig rig, int dept = CustomerServiceRig.Dept1, string name = Name, string card = Card, string phone = Phone)
    {
        var command = CustomerServiceRig.NewCustomer(name, card, phone);
        command.Email = Email;
        command.Address = Address;
        command.Note = Note;
        command.Birthday = new DateTime(1990, 5, 6);
        command.GuestClassId = dept == CustomerServiceRig.Dept1 ? CustomerServiceRig.Vip : CustomerServiceRig.VipOfHotel2;
        command.CareStaffId = CustomerServiceRig.ActorId;
        return await rig.CreateAsync(dept, command);
    }

    private static AnonymizeCustomerCommand Command(int id, string requestId = "req-1", string? reason = "Khách yêu cầu xoá dữ liệu") => new() { CustomerId = id, Reason = reason, RequestId = requestId };

    [Fact]
    public async Task Anonymize_ChePhuBayCot_GiuLoaiGiayTo_XoaDongY_NhatKyKhongGiaTri_PhatEv24()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.Anonymize(Command(id));

        result.Status.Should().BeTrue(result.Message + h.Request.Errors);
        rig.Rows($"SELECT FullName, IdentificationCard, Birthday, Phone, Email, Address, Note, IsAnonymized, IdentificationType, GuestClassId, CareStaffId, NationalityId, IdDocRevision, MergedIntoId FROM \"Customer\" WHERE Id = {id}")
            .Should().Equal($"{CustomerRules.AnonymizedLabel}|||||||1|{(int)EIdentificationType.CitizenId}|{CustomerServiceRig.Vip}|{CustomerServiceRig.ActorId}|{CustomerServiceRig.Vietnam}|0|");
        rig.Rows($"SELECT COUNT(*) FROM \"CustomerChannelConsent\" WHERE CustomerId = {id}").Should().Equal("0");
        var log = string.Join("\n", rig.ActivityLog());
        log.Should().Contain("AnonymizeCustomer").And.Contain(CustomerErasureRules.AnonymizedFlagLine);
        foreach (var secret in new[] { Name, Card, Phone, Email, Address, Note, "1990" })
            log.Should().NotContain(secret, "nhật ký KHÔNG chứa giá trị cột cá nhân (R-03-05-18/19)");
        h.Events.Published.OfType<CustomerAnonymizedEvent>().Should().ContainSingle(x => x.CustomerId == id && x.HotelId == 1 && x.BatchId == null);
        string.Join("\n", h.Logs.Entries.Select(x => x.Message)).Should().NotContain(Name);
    }

    [Fact]
    public async Task Anonymize_KhongDaoNguoc_SuaVaAnDanhLanHaiDeuBiTuChoi()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Erasure.Anonymize(Command(id))).Status.Should().BeTrue();

        var edit = await rig.Request(CustomerServiceRig.Dept1).Service.Edit(new EditCustomerCommand
        {
            Id = id, FullName = Name, Sex = ESex.Male, NationalityId = CustomerServiceRig.Vietnam, IdentificationCard = Card, IdentificationType = EIdentificationType.CitizenId, Phone = Phone,
        });
        edit.Status.Should().BeFalse();
        edit.Message.Should().Be(CustomerRules.ReadOnlyMessage);

        var again = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Erasure.Anonymize(Command(id, "req-2"));
        again.Status.Should().BeFalse();
        again.Data!.ResultCode.Should().Be(CustomerErasureRules.CodeCustomerLocked);
        rig.Rows($"SELECT FullName, Phone, IdentificationCard FROM \"Customer\" WHERE Id = {id}").Should().Equal([$"{CustomerRules.AnonymizedLabel}||"], "không đường nào ghi lại dữ liệu cá nhân");
    }

    [Fact]
    public async Task Anonymize_GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        (await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Erasure.Anonymize(Command(id, "same"))).Status.Should().BeTrue();
        var logCount = rig.ActivityLog().Count;

        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        var replay = await h.Erasure.Anonymize(Command(id, "same"));

        replay.Status.Should().BeTrue();
        replay.Data!.IsDuplicate.Should().BeTrue();
        replay.Data.ResultCode.Should().Be(CommandRequestGuard.CodeDuplicate);
        rig.ActivityLog().Should().HaveCount(logCount, "gửi lại không ghi lần hai");
        h.Events.Published.Should().BeEmpty("gửi lại không phát EV-24 lần hai");
        rig.Rows("SELECT ResultJson FROM \"CommandRequest\"").Single().Should().NotContain(Name);
    }

    [Fact]
    public async Task Anonymize_KhachKhachSanKhac_403_KhongDoi()
    {
        using var rig = new CustomerServiceRig();
        var other = await SeedFullAsync(rig, CustomerServiceRig.Dept2);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.Anonymize(Command(other));

        result.Status.Should().BeFalse();
        h.Request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        rig.Rows($"SELECT FullName, IsAnonymized FROM \"Customer\" WHERE Id = {other}").Should().Equal($"{Name}|0");

        var mismatch = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept2);
        var own = await SeedFullAsync(rig, CustomerServiceRig.Dept2, card: "B1234567", phone: "0977111222");
        var wrongHotel = Command(own, "req-x");
        wrongHotel.HotelId = 1;
        (await mismatch.Erasure.Anonymize(wrongHotel)).Status.Should().BeFalse();
        mismatch.Request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lệnh mang HotelId khác khách sạn của vai trò ⇒ 403 (R-03-05-26)");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Anonymize_ThieuLyDo_KhongGhi(string? reason)
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);

        var result = await h.Erasure.Anonymize(Command(id, reason: reason));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(CustomerErasureRules.MsgAnonymizeReasonRequired);
        result.Field.Should().Be(nameof(AnonymizeCustomerCommand.Reason));
        var tooLong = await h.Erasure.Anonymize(Command(id, "req-long", new string('x', 501)));
        tooLong.Status.Should().BeFalse();
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal("0");
    }

    [Fact]
    public async Task Anonymize_Gate11VuongChan_KhongGhi_KiemLoi_CungChan()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        var blocking = new FakeGateCheck { Decide = (r, _) => r.CustomerIds.Select(c => FakeGateCheck.Block(c)).ToList() };
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, blocking);

        var result = await h.Erasure.Anonymize(Command(id));

        result.Status.Should().BeFalse();
        result.Message.Should().Be(CustomerErasureRules.MsgAnonymizeBlocked);
        result.Data!.ResultCode.Should().Be(CustomerErasureRules.CodeGateBlocked);
        result.Data.Issues.Should().ContainSingle(x => x.Code == "DANG_O" && x.Level == ECustomerGateLevel.Block);
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal("0");

        var failing = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, new FakeGateCheck { Throw = true });
        var failed = await failing.Erasure.Anonymize(Command(id, "req-2"));
        failed.Data!.Issues.Should().ContainSingle(x => x.Code == CustomerErasureRules.CodeCheckFailed && x.Level == ECustomerGateLevel.Block, "bên đăng ký lỗi ⇒ chặn (fail-closed)");
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal("0");
    }

    [Fact]
    public async Task Anonymize_VuongMoiDuoiGiaoDich_ErrState_LuuTheoRequestId()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        var check = new FakeGateCheck { Decide = (r, call) => call >= 2 ? [FakeGateCheck.Block(r.CustomerIds[0])] : [FakeGateCheck.Warn(r.CustomerIds[0])] };
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, check);

        var result = await h.Erasure.Anonymize(Command(id));

        result.Status.Should().BeFalse();
        result.Data!.ResultCode.Should().Be(CommandRequestGuard.CodeErrState);
        rig.Rows($"SELECT IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal("0");
        rig.Rows("SELECT ResultCode FROM \"CommandRequest\"").Should().Equal(CommandRequestGuard.CodeErrState);
    }

    [Fact]
    public async Task Anonymize_BenNhanEv24Loi_HoanTacToanBo()
    {
        using var rig = new CustomerServiceRig();
        var id = await SeedFullAsync(rig);
        var logCount = rig.ActivityLog().Count;
        var h = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1);
        h.Events.OnPublish = _ => throw new InvalidOperationException("bên nhận lỗi");

        var result = await h.Erasure.Anonymize(Command(id));

        result.Status.Should().BeFalse();
        rig.Rows($"SELECT FullName, Phone, IsAnonymized FROM \"Customer\" WHERE Id = {id}").Should().Equal([$"{Name}|{Phone}|0"], "R-03-05-11: lỗi bất kỳ bước nào ⇒ không cột nào đổi");
        rig.Rows($"SELECT COUNT(*) FROM \"CustomerChannelConsent\" WHERE CustomerId = {id}").Should().Equal("2");
        rig.ActivityLog().Should().HaveCount(logCount);
        rig.Rows("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Equal("0");
    }
}
