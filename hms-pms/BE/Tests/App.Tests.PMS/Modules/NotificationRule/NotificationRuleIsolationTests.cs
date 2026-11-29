using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.NotificationRule.NotificationRuleRig;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Cô lập khách sạn (R-14-02-1, A-10), danh sách, chip, lọc, danh mục và danh sách chọn mẫu (R-14-02-6, -29).</summary>
public sealed class NotificationRuleIsolationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn A không đọc / đếm / thấy quy tắc của B; đọc theo Id ⇒ 403; danh sách và chip chỉ lọc.</summary>
    [Fact]
    public async Task DocQuyTacKhachSanKhac_403_DanhSachChiLoc()
    {
        var (own, _) = _rig.SeedPair(1);
        var (foreign, _) = _rig.SeedPair(2, active: true);

        var read = _rig.Request();
        (await read.Service.GetById(foreign)).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var list = await _rig.Request().Service.SearchPagedAsync(new NotificationRuleSearchPagedCommand());
        list.Data!.Select(x => x.Id).Should().Equal(own);
        var chips = await _rig.Request().Service.Count(new NotificationRuleCountCommand());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1);
    }

    /// <summary>Lô: dòng khách sạn khác ⇒ NOT_FOUND từng dòng, không bị đổi / xoá.</summary>
    [Fact]
    public async Task HangLoat_DongKhachSanKhac_NotFound_KhongGhi()
    {
        var (own, _) = _rig.SeedPair(1);
        var (foreign, _) = _rig.SeedPair(2);

        var on = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [own, foreign], ConfirmWarnings = true });
        on.Data!.SuccessIds.Should().Equal(own);
        on.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));

        var off = await _rig.Request(Rig.Dept2).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [own] });
        off.Data!.Failed.Select(f => f.Code).Should().Equal("NOT_FOUND");
        var delete = await _rig.Request(Rig.Dept2).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [own], ConfirmIrreversible = true });
        delete.Data!.Failed.Select(f => f.Code).Should().Equal("NOT_FOUND");

        _rig.Row(own).Should().Contain("|1|");
        _rig.Row(foreign).Should().EndWith("|0|");
    }

    /// <summary>Lệnh không nhận HotelId: quy tắc thêm luôn mang khách sạn của vai trò, HotelId không đổi khi sửa.</summary>
    [Fact]
    public async Task HotelId_LuonLaCuaVaiTro_KhongDoi()
    {
        var template = _rig.SeedTemplate(2);
        var created = await _rig.Request(Rig.Dept2).Service.Create(Rig.NewRule(template));
        created.Status.Should().BeTrue(created.Message);
        _rig.Row(created.Data!.Id).Should().StartWith("2|");

        var edit = await _rig.EditOfAsync(created.Data.Id, Rig.Dept2);
        edit.IsActive = false;
        (await _rig.Request(Rig.Dept2).Service.Edit(edit)).Status.Should().BeTrue();
        _rig.Row(created.Data.Id).Should().StartWith("2|");
        typeof(CreateNotificationRuleCommand).GetProperty("HotelId").Should().BeNull();
        typeof(EditNotificationRuleCommand).GetProperty("HotelId").Should().BeNull();
    }

    /// <summary>Danh sách: sắp mặc định loại rồi kênh rồi Id (theo chuỗi mã lưu); lọc Loại / Kênh nhiều giá trị / Trạng thái / ô chữ Mẫu (Mã hoặc Tên); dòng đăng ký hiện chỉ đọc (R-14-02-16, -29).</summary>
    [Fact]
    public async Task DanhSach_SapLoc_DongDangKy()
    {
        var checkIn = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckInReminder, code: "TPL_NHAC", name: "Nhắc nhận phòng");
        var booking = _rig.SeedTemplate(1, ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Sms, code: "TPL_DAT_SMS");
        var bookingEmail = _rig.SeedTemplate(1, code: "TPL_DAT_MAIL");
        var r3 = _rig.SeedRule(1, "CHECKIN_REMINDER", ENotificationChannel.Email, checkIn, active: true, leadOffset: 1, sendAt: "09:00:00");
        var r2 = _rig.SeedRule(1, "EV-01", ENotificationChannel.Sms, booking);
        var r1 = _rig.SeedRule(1, "EV-01", ENotificationChannel.Email, bookingEmail, active: true);
        var reg = _rig.SeedRule(1, "MOC_MODULE_KHAC", null, null);

        var all = (await _rig.Request().Service.SearchPagedAsync(new NotificationRuleSearchPagedCommand())).Data!;
        // sắp theo chuỗi mã: CHECKIN_REMINDER < EV-01 (Email trước SMS) < MOC…
        all.Select(x => x.Id).Should().Equal(r3, r1, r2, reg);
        var registered = all.Single(x => x.Id == reg);
        registered.IsRegistered.Should().BeTrue();
        registered.TriggerCode.Should().BeNull();
        registered.TriggerCodeText.Should().Be("MOC_MODULE_KHAC");
        all.Single(x => x.Id == r3).SendAtTime.Should().Be("09:00");
        all.Single(x => x.Id == r3).TemplateName.Should().Be("Nhắc nhận phòng");

        List<int> Ids(NotificationRuleSearchPagedCommand c) => _rig.Request().Service.SearchPagedAsync(c).GetAwaiter().GetResult().Data!.Select(x => x.Id).ToList();
        Ids(new() { TriggerCode = [ENotificationTriggerCode.BookingConfirmed] }).Should().Equal(r1, r2);
        Ids(new() { Channel = [ENotificationChannel.Sms] }).Should().Equal(r2);
        Ids(new() { Channel = [ENotificationChannel.Sms, ENotificationChannel.Email] }).Should().Equal(r3, r1, r2);
        Ids(new() { IsActive = true }).Should().Equal(r3, r1);
        Ids(new() { TemplateText = "Nhắc" }).Should().Equal(r3);
        Ids(new() { TemplateText = "DAT_" }).Should().Equal(r1, r2);
        Ids(new() { SortBy = "Id", SortType = "desc" }).Should().Equal(reg, r1, r2, r3);

        var chips = (await _rig.Request().Service.Count(new NotificationRuleCountCommand { IsActive = false, TemplateText = "DAT_" })).Data!;
        chips.Single(c => c.Status is null).Count.Should().Be(2, "chip bỏ qua cột trạng thái nhưng giữ bộ lọc khác");
    }

    /// <summary>Danh mục: 14 loại, kênh cho phép, luật số nhắc / giờ gửi và điền sẵn (R-14-02-4, -7, -8).</summary>
    [Fact]
    public async Task DanhMuc_MuoiBonLoai()
    {
        var catalog = (await _rig.Request().Service.Catalog()).Data!;

        catalog.Should().HaveCount(14);
        var checkIn = catalog.Single(x => x.TriggerCode == ENotificationTriggerCode.CheckInReminder);
        (checkIn.LeadUnit, checkIn.LeadMin, checkIn.LeadMax, checkIn.LeadDefault, checkIn.SendAtRequired, checkIn.SendAtDefault)
            .Should().Be((ENotificationLeadUnit.Day, 0, 30, 1, true, "09:00"));
        var hold = catalog.Single(x => x.TriggerCode == ENotificationTriggerCode.HoldUntilAlert);
        (hold.LeadUnit, hold.LeadMin, hold.LeadMax, hold.LeadDefault, hold.SendAtRequired).Should().Be((ENotificationLeadUnit.Minute, 15, 1440, 60, false));
        catalog.Single(x => x.TriggerCode == ENotificationTriggerCode.InvoiceIssued).Channels.Should().Equal(ENotificationChannel.Email);
        catalog.Count(x => x.LeadUnit == ENotificationLeadUnit.None).Should().Be(10);
        catalog.Count(x => x.SendAtRequired).Should().Be(2);
    }

    /// <summary>Danh sách chọn mẫu: chỉ mẫu hoạt động đúng loại + kênh của khách sạn đang mở; mẫu đang gắn hiện cả khi đã ngừng; sai kênh ⇒ lỗi; không mẫu ⇒ rỗng (R-14-02-6, -72).</summary>
    [Fact]
    public async Task DanhSachChonMau()
    {
        var ok = _rig.SeedTemplate(1, code: "B_OK");
        var current = _rig.SeedTemplate(1, active: false, code: "A_CUR");
        _rig.SeedTemplate(1, active: false, code: "C_OFF");
        _rig.SeedTemplate(1, ENotificationTriggerCode.WelcomeCheckIn, code: "D_OTHER_TRIGGER");
        _rig.SeedTemplate(1, channel: ENotificationChannel.Sms, code: "E_OTHER_CHANNEL");
        _rig.SeedTemplate(2, code: "F_OTHER_HOTEL");

        var plain = await _rig.Request().Service.TemplateOptions(new() { TriggerCode = ENotificationTriggerCode.BookingConfirmed, Channel = ENotificationChannel.Email });
        plain.Data!.Select(x => x.Id).Should().Equal(ok);

        var editing = await _rig.Request().Service.TemplateOptions(new() { TriggerCode = ENotificationTriggerCode.BookingConfirmed, Channel = ENotificationChannel.Email, CurrentTemplateId = current });
        editing.Data!.Select(x => (x.Code, x.IsActive)).Should().Equal(("A_CUR", false), ("B_OK", true));

        var none = await _rig.Request().Service.TemplateOptions(new() { TriggerCode = ENotificationTriggerCode.InvoiceIssued, Channel = ENotificationChannel.Email });
        none.Data.Should().BeEmpty();
        (await _rig.Request().Service.TemplateOptions(new() { TriggerCode = ENotificationTriggerCode.InvoiceIssued, Channel = ENotificationChannel.Sms })).Field.Should().Be("Channel");
        (await _rig.Request().Service.TemplateOptions(new() { Channel = ENotificationChannel.Sms })).Field.Should().Be("TriggerCode");
    }
}
