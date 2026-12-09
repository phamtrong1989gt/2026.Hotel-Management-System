using System.Data;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.NotificationRule.NotificationRuleRig;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Thêm / sửa / xoá (R-14-02-1 … -12, -16, -27, -28, -72): bị từ chối thì KHÔNG ghi gì; phép kiểm nằm trong giao dịch SERIALIZABLE; nhật ký một dòng mỗi trường đổi.</summary>
public sealed class NotificationRuleWriteTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thêm hợp lệ: HotelId của vai trò, IsActive bỏ trống = true, CreatedUser, một dòng nhật ký, DTO kèm Mã mẫu; kiểm mẫu và trùng đọc trong giao dịch SERIALIZABLE.</summary>
    [Fact]
    public async Task Them_HopLe_GhiMotHang_MotDongNhatKy()
    {
        var template = _rig.SeedTemplate(1, code: "TPL_A");
        var command = Rig.NewRule(template);
        command.IsActive = null;

        var request = _rig.Request();
        var result = await request.Service.Create(command);

        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        result.Data!.TriggerCode.Should().Be(ENotificationTriggerCode.BookingConfirmed);
        result.Data.TriggerCodeText.Should().Be("EV-01");
        result.Data.TemplateCode.Should().Be("TPL_A");
        result.Data.TemplateIsActive.Should().BeTrue();
        result.Data.IsRegistered.Should().BeFalse();
        _rig.Row(result.Data.Id).Should().Be($"1|EV-01|0|{template}|||1|");
        _rig.Base.Rows("SELECT CreatedUser FROM \"NotificationRule\"").Should().Equal($"{Rig.ActorId}");
        _rig.LogLines(result.Data.Id).Should().Equal("Thêm quy tắc thông báo: Đặt phòng thành công — Email (mẫu 'TPL_A')");
        request.Transaction.Requested.Should().Equal(IsolationLevel.Serializable);
        _rig.Spy.ReadsOf("NotificationTemplate").Should().NotBeEmpty();
        _rig.Spy.Commands.Where(c => c.Sql.Contains("\"NotificationTemplate\"") && c.Isolation == IsolationLevel.Serializable).Should().NotBeEmpty("kiểm mẫu nằm trong giao dịch ghi (R-14-02-72)");
        _rig.Spy.ReadsOf("NotificationRule").First().Should().Be(IsolationLevel.Serializable, "kiểm trùng nằm trong giao dịch");
    }

    /// <summary>Thêm loại mốc: giờ gửi lưu đúng HH:mm, số nhắc lưu đúng.</summary>
    [Fact]
    public async Task Them_LoaiMoc_LuuSoNhacVaGioGui()
    {
        var template = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckInReminder);
        var command = Rig.NewRule(template);
        command.TriggerCode = ENotificationTriggerCode.CheckInReminder;
        command.LeadOffset = 2;
        command.SendAtTime = "08:30";

        var result = await _rig.Request().Service.Create(command);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SendAtTime.Should().Be("08:30");
        result.Data.LeadOffset.Should().Be(2);
    }

    /// <summary>Trùng bộ ba (kể cả quy tắc không hoạt động) ⇒ đúng câu dưới ô Kênh, không ghi; khách sạn khác cùng bộ ba được (R-14-02-2).</summary>
    [Fact]
    public async Task Them_TrungBoBa_BiTuChoi_KhachSanKhacDuoc()
    {
        var first = _rig.SeedTemplate(1);
        _rig.SeedRule(1, "EV-01", ENotificationChannel.Email, first, active: false);
        var second = _rig.SeedTemplate(2);

        var duplicate = await _rig.Request().Service.Create(Rig.NewRule(first));

        duplicate.Status.Should().BeFalse();
        duplicate.Message.Should().Be("Đã có quy tắc cho loại thông báo và kênh này");
        duplicate.Field.Should().Be("Channel");
        _rig.RuleCount().Should().Be(1);

        var other = await _rig.Request(Rig.Dept2).Service.Create(Rig.NewRule(second));
        other.Status.Should().BeTrue(other.Message);
        _rig.RuleCount().Should().Be(2);
    }

    /// <summary>Kênh không thuộc loại, số nhắc / giờ gửi sai: lỗi dưới đúng ô, không ghi (R-14-02-4, -7, -8).</summary>
    [Theory]
    [InlineData(ENotificationTriggerCode.InvoiceIssued, ENotificationChannel.Sms, null, null, "Channel", "Loại thông báo này không dùng kênh đã chọn")]
    [InlineData(ENotificationTriggerCode.CheckInReminder, ENotificationChannel.Email, null, "09:00", "LeadOffset", "Số ngày nhắc phải từ 0 đến 30")]
    [InlineData(ENotificationTriggerCode.CheckInReminder, ENotificationChannel.Email, 1, null, "SendAtTime", "Giờ gửi phải có dạng HH:mm")]
    [InlineData(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, 1, null, "LeadOffset", "Loại thông báo này không dùng số nhắc")]
    [InlineData(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, null, "09:00", "SendAtTime", "Loại thông báo này không dùng giờ gửi")]
    public async Task Them_SaiDuLieu_KhongGhi(ENotificationTriggerCode trigger, ENotificationChannel channel, int? lead, string? sendAt, string field, string message)
    {
        var template = _rig.SeedTemplate(1, trigger, channel);
        var command = Rig.NewRule(template);
        command.TriggerCode = trigger;
        command.Channel = channel;
        command.LeadOffset = lead;
        command.SendAtTime = sendAt;
        command.ConfirmWarnings = true;

        var result = await _rig.Request().Service.Create(command);

        result.Status.Should().BeFalse();
        result.Field.Should().Be(field);
        result.Message.Should().Be(message);
        _rig.RuleCount().Should().Be(0);
    }

    /// <summary>Mẫu sai loại, sai kênh, đã ngừng (kể cả quy tắc tắt) hoặc không tồn tại ⇒ TEMPLATE_MISMATCH, không ghi (R-14-02-5).</summary>
    [Theory]
    [InlineData(ENotificationTriggerCode.WelcomeCheckIn, ENotificationChannel.Email, true)]
    [InlineData(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Sms, true)]
    [InlineData(ENotificationTriggerCode.BookingConfirmed, ENotificationChannel.Email, false)]
    public async Task Them_MauKhongKhop_KhongGhi(ENotificationTriggerCode templateTrigger, ENotificationChannel templateChannel, bool templateActive)
    {
        var template = _rig.SeedTemplate(1, templateTrigger, templateChannel, templateActive);
        var inactiveRule = Rig.NewRule(template);
        inactiveRule.IsActive = false;

        foreach (var command in new[] { Rig.NewRule(template), inactiveRule, Rig.NewRule(9999) })
        {
            var result = await _rig.Request().Service.Create(command);

            result.Status.Should().BeFalse();
            result.Field.Should().Be("TemplateId");
            result.Message.Should().Be("Mẫu không khớp loại thông báo hoặc kênh của quy tắc");
        }
        _rig.RuleCount().Should().Be(0);
    }

    /// <summary>Mẫu của khách sạn khác (gọi thẳng API) ⇒ 403 theo H1, không ghi.</summary>
    [Fact]
    public async Task Them_MauKhachSanKhac_403()
    {
        var foreign = _rig.SeedTemplate(2);

        var request = _rig.Request();
        var result = await request.Service.Create(Rig.NewRule(foreign));

        result.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.RuleCount().Should().Be(0);
    }

    /// <summary>Cảnh báo chu kỳ quét theo tham số của khách sạn: thiếu cờ không ghi, có cờ ghi; thiếu hàng tham số dùng mặc định 15; tham số nhỏ hơn thì không hỏi (R-14-02-9).</summary>
    [Fact]
    public async Task CanhBaoChuKyQuet_DoiCoXacNhan()
    {
        var template = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms);
        var command = Rig.NewRule(template);
        command.TriggerCode = ENotificationTriggerCode.CheckOutReminder;
        command.Channel = ENotificationChannel.Sms;
        command.LeadOffset = 20;
        command.IsActive = false;

        var refused = await _rig.Request().Service.Create(command);

        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ConfirmWarnings");
        refused.Message.Should().Be("Chu kỳ quét của khách sạn là 15 phút, số phút nhắc nên không nhỏ hơn 30 phút, nhắc có thể trễ hoặc bị bỏ lỡ");
        _rig.RuleCount().Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
        _rig.Spy.ReadsOf("NotificationHotelSetting").Should().Equal(IsolationLevel.Serializable);

        _rig.SeedSetting(1, 10);
        var allowed = await _rig.Request().Service.Create(command);
        allowed.Status.Should().BeTrue(allowed.Message);

        var edit = await _rig.EditOfAsync(allowed.Data!.Id);
        edit.LeadOffset = 19;
        var again = await _rig.Request().Service.Edit(edit);
        again.Field.Should().Be("ConfirmWarnings");
        again.Message.Should().Contain("là 10 phút").And.Contain("20 phút");
        _rig.Row(allowed.Data.Id).Should().Contain("|20|");

        edit.ConfirmWarnings = true;
        (await _rig.Request().Service.Edit(edit)).Status.Should().BeTrue();
        _rig.Row(allowed.Data.Id).Should().Contain("|19|");
    }

    /// <summary>Sửa chỉ TẮT quy tắc (hoặc đổi mẫu của quy tắc tắt) mà giữ số nhắc ngắn ⇒ KHÔNG đòi xác nhận (như Tắt hàng loạt); bật lại hoặc đổi số nhắc thì vẫn hỏi (R-14-02-9).</summary>
    [Fact]
    public async Task Sua_TatQuyTac_GiuSoNhac_KhongHoiCanhBaoChuKyQuet()
    {
        var (id, template) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, active: true, leadOffset: 20);

        var off = await _rig.EditOfAsync(id);
        off.IsActive = false;
        var turnedOff = await _rig.Request().Service.Edit(off);
        turnedOff.Status.Should().BeTrue(turnedOff.Message);
        _rig.Row(id).Should().Contain("|20|").And.EndWith($"|0|{Rig.ActorId}");

        var other = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, code: "TPL_OTHER");
        var swap = await _rig.EditOfAsync(id);
        swap.TemplateId = other;
        (await _rig.Request().Service.Edit(swap)).Status.Should().BeTrue("đổi mẫu của quy tắc tắt, số nhắc giữ nguyên");

        var on = await _rig.EditOfAsync(id);
        on.IsActive = true;
        (await _rig.Request().Service.Edit(on)).Field.Should().Be("ConfirmWarnings");
        on.IsActive = false;
        on.LeadOffset = 19;
        (await _rig.Request().Service.Edit(on)).Field.Should().Be("ConfirmWarnings", "đặt số nhắc mới còn ngắn hơn hai lần chu kỳ quét");
        template.Should().BeGreaterThan(0);
    }

    /// <summary>Khách sạn không có điện thoại và email: lưu quy tắc nhắc / tiếp thị HOẠT ĐỘNG đòi xác nhận; quy tắc tắt và khách sạn khác có liên hệ không hỏi (R-14-02-18).</summary>
    [Fact]
    public async Task CanhBaoThieuLienHe()
    {
        _rig.ClearContact(1);
        var template = _rig.SeedTemplate(1, ENotificationTriggerCode.WelcomeCheckIn);
        var command = Rig.NewRule(template);
        command.TriggerCode = ENotificationTriggerCode.WelcomeCheckIn;

        var refused = await _rig.Request().Service.Create(command);
        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ConfirmWarnings");
        refused.Message.Should().Be("Khách sạn chưa có điện thoại và email: hướng dẫn từ chối nhận thông báo sẽ trống");
        _rig.RuleCount().Should().Be(0);

        command.IsActive = false;
        var off = await _rig.Request().Service.Create(command);
        off.Status.Should().BeTrue(off.Message);

        var activate = await _rig.EditOfAsync(off.Data!.Id);
        activate.IsActive = true;
        (await _rig.Request().Service.Edit(activate)).Field.Should().Be("ConfirmWarnings");
        _rig.ActiveCount().Should().Be(0);
        activate.ConfirmWarnings = true;
        (await _rig.Request().Service.Edit(activate)).Status.Should().BeTrue();
        _rig.ActiveCount().Should().Be(1);

        var other = _rig.SeedTemplate(2, ENotificationTriggerCode.WelcomeCheckIn);
        var foreignCommand = Rig.NewRule(other);
        foreignCommand.TriggerCode = ENotificationTriggerCode.WelcomeCheckIn;
        (await _rig.Request(Rig.Dept2).Service.Create(foreignCommand)).Status.Should().BeTrue();
    }

    /// <summary>Sửa: đổi mẫu, số nhắc, giờ, trạng thái ⇒ MỘT dòng nhật ký mỗi trường «cũ → mới», điền cột sửa (R-14-02-27, -28).</summary>
    [Fact]
    public async Task Sua_GhiMotDongMoiTruongDoi()
    {
        var (id, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckInReminder, active: true, leadOffset: 1);
        var next = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckInReminder, code: "TPL_NEXT");
        var edit = await _rig.EditOfAsync(id);
        edit.TemplateId = next;
        edit.LeadOffset = 3;
        edit.SendAtTime = "10:15";
        edit.IsActive = false;

        var request = _rig.Request();
        var result = await request.Service.Edit(edit);

        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        _rig.Row(id).Should().StartWith($"1|CHECKIN_REMINDER|0|{next}|3|10:15").And.EndWith($"|0|{Rig.ActorId}");
        _rig.LogLines(id).Should().Equal(
            "TemplateId: 'TPL_1' → 'TPL_NEXT'",
            "LeadOffset: 1 → 3",
            "SendAtTime: 09:00 → 10:15",
            "IsActive: Hoạt động → Ngừng hoạt động");
        request.Transaction.Requested.Should().Equal(IsolationLevel.Serializable);
        _rig.Spy.ReadsOf("NotificationRule").Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Không trường nào đổi ⇒ thành công nhưng không ghi, không nhật ký, không hỏi cảnh báo.</summary>
    [Fact]
    public async Task Sua_KhongDoi_KhongGhi()
    {
        _rig.ClearContact(1);
        var (id, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn, active: true);

        var result = await _rig.Request().Service.Edit(await _rig.EditOfAsync(id));

        result.Status.Should().BeTrue(result.Message);
        _rig.Row(id).Should().EndWith("|1|");
        _rig.LogLines(id).Should().BeEmpty();
    }

    /// <summary>Bật quy tắc đang giữ mẫu đã ngừng ⇒ TEMPLATE_INACTIVE; quy tắc tắt vẫn sửa được khi giữ mẫu; đổi sang mẫu ngừng khác ⇒ TEMPLATE_MISMATCH (R-14-02-72).</summary>
    [Fact]
    public async Task Sua_MauDaNgung()
    {
        var (id, template) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, templateActive: false, leadOffset: 60);

        var activate = await _rig.EditOfAsync(id);
        activate.IsActive = true;
        var refused = await _rig.Request().Service.Edit(activate);
        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("TemplateId");
        refused.Message.Should().Be("Mẫu của quy tắc đã ngừng hoạt động");
        _rig.ActiveCount().Should().Be(0);

        var keep = await _rig.EditOfAsync(id);
        keep.LeadOffset = 90;
        (await _rig.Request().Service.Edit(keep)).Status.Should().BeTrue();
        _rig.Row(id).Should().Contain($"|{template}|90|");

        var other = _rig.SeedTemplate(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, active: false);
        var swap = await _rig.EditOfAsync(id);
        swap.TemplateId = other;
        (await _rig.Request().Service.Edit(swap)).Message.Should().Be("Mẫu không khớp loại thông báo hoặc kênh của quy tắc");
        _rig.Row(id).Should().Contain($"|{template}|90|");
    }

    /// <summary>Quy tắc đang hoạt động mà mẫu vừa bị tắt (có xác nhận ở #42): sửa trường khác vẫn đòi mẫu hoạt động; tắt quy tắc thì lưu được.</summary>
    [Fact]
    public async Task Sua_QuyTacHoatDong_MauVuaNgung_ChiTatDuoc()
    {
        var (id, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, active: true, templateActive: false, leadOffset: 60);

        var edit = await _rig.EditOfAsync(id);
        edit.LeadOffset = 90;
        (await _rig.Request().Service.Edit(edit)).Message.Should().Be("Mẫu của quy tắc đã ngừng hoạt động");

        edit.IsActive = false;
        (await _rig.Request().Service.Edit(edit)).Status.Should().BeTrue();
        _rig.Row(id).Should().Contain("|90|");
    }

    /// <summary>Đổi Loại / Kênh khi sửa ⇒ từ chối; thiếu IsActive ⇒ từ chối, không lặng lẽ tắt; Id không còn ⇒ "Dữ liệu không tồn tại"; khách sạn khác ⇒ 403.</summary>
    [Fact]
    public async Task Sua_BatBien_ThieuTrangThai_KhongConKhachSanKhac()
    {
        var (id, _) = _rig.SeedPair(1, active: true);
        var (foreign, _) = _rig.SeedPair(2);

        var type = await _rig.EditOfAsync(id);
        type.TriggerCode = ENotificationTriggerCode.WelcomeCheckIn;
        var changedType = await _rig.Request().Service.Edit(type);
        changedType.Field.Should().Be("TriggerCode");

        var channel = await _rig.EditOfAsync(id);
        channel.Channel = ENotificationChannel.Sms;
        (await _rig.Request().Service.Edit(channel)).Field.Should().Be("Channel");

        var noFlag = await _rig.EditOfAsync(id);
        noFlag.IsActive = null;
        (await _rig.Request().Service.Edit(noFlag)).Field.Should().Be("IsActive");
        _rig.Row(id).Should().EndWith("|1|");

        var missing = await _rig.EditOfAsync(id);
        missing.Id = 9999;
        (await _rig.Request().Service.Edit(missing)).Message.Should().Be(ResponseMessages.NotFound);

        var cross = await _rig.EditOfAsync(foreign, Rig.Dept2);
        cross.IsActive = true;
        var request = _rig.Request();
        (await request.Service.Edit(cross)).Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.Row(foreign).Should().StartWith("2|").And.EndWith("|0|");
    }

    /// <summary>
    /// Khoá lạc quan (A-140 C2): người khác sửa (hoặc Tắt hàng loạt) sau lúc đọc ⇒ ERR-STATE «tải lại» dưới ô ExpectedUpdatedDate, KHÔNG ghi đè; thiếu mốc ⇒ từ chối; đọc lại thì lưu được.
    /// Mốc luôn tăng kể cả khi đồng hồ đứng yên.
    /// </summary>
    [Fact]
    public async Task Sua_MocLech_ErrState_KhongGhiDe_DocLaiThiLuu()
    {
        var (id, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckInReminder, active: true, leadOffset: 1);
        var stale = await _rig.EditOfAsync(id);
        var other = await _rig.EditOfAsync(id);
        other.LeadOffset = 2;
        (await _rig.Request().Service.Edit(other)).Status.Should().BeTrue();

        stale.LeadOffset = 3;
        var refused = await _rig.Request().Service.Edit(stale);
        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ExpectedUpdatedDate");
        refused.Message.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.StateChangedMessage);
        _rig.Row(id).Should().Contain("|2|", "bản của người khác giữ nguyên");

        var missing = await _rig.EditOfAsync(id);
        missing.ExpectedUpdatedDate = null;
        missing.LeadOffset = 3;
        (await _rig.Request().Service.Edit(missing)).Field.Should().Be("ExpectedUpdatedDate");

        var fresh = await _rig.EditOfAsync(id);
        (await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Status.Should().BeTrue();
        fresh.LeadOffset = 3;
        (await _rig.Request().Service.Edit(fresh)).Field.Should().Be("ExpectedUpdatedDate", "Tắt hàng loạt cũng đổi mốc");

        var again = await _rig.EditOfAsync(id);
        again.LeadOffset = 3;
        (await _rig.Request().Service.Edit(again)).Status.Should().BeTrue();
        _rig.Row(id).Should().Contain("|3|");
    }

    /// <summary>Dòng đăng ký của module khác: không sửa, không xoá (R-14-02-16).</summary>
    [Fact]
    public async Task DongDangKy_KhongSuaKhongXoa()
    {
        var id = _rig.SeedRule(1, "MOC_MODULE_KHAC", null, null);

        var edit = await _rig.Request().Service.Edit(new() { Id = id, IsActive = true, TemplateId = 1 });
        var delete = await _rig.Request().Service.Delete(id);

        edit.Status.Should().BeFalse();
        edit.Message.Should().Be("Dòng đăng ký của module khác chỉ xem, không sửa hoặc xoá được");
        delete.Message.Should().Be(edit.Message);
        _rig.RuleCount().Should().Be(1);
    }

    /// <summary>Xoá: đang hoạt động ⇒ chặn đúng câu; đã tắt ⇒ xoá thật + một dòng nhật ký, đọc trong giao dịch SERIALIZABLE (R-14-02-12).</summary>
    [Fact]
    public async Task Xoa_ChanDangHoatDong_XoaKhiTat()
    {
        var (active, _) = _rig.SeedPair(1, active: true);
        var (stopped, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);

        var refused = await _rig.Request().Service.Delete(active);
        refused.Status.Should().BeFalse();
        refused.Message.Should().Be("Quy tắc đang hoạt động. Ngừng hoạt động trước khi xoá.");
        _rig.RuleCount().Should().Be(2);

        var request = _rig.Request();
        var done = await request.Service.Delete(stopped);
        done.Status.Should().BeTrue(done.Message);
        request.Transaction.Requested.Should().Equal(IsolationLevel.Serializable);
        _rig.RuleCount().Should().Be(1);
        _rig.LogLines(stopped).Should().Equal("Xóa quy tắc thông báo: Chào mừng khi Check-in — Email");

        (await _rig.Request().Service.Delete(stopped)).Message.Should().Be(ResponseMessages.NotFound);
    }

    /// <summary>Xoá quy tắc khách sạn khác ⇒ 403, hàng còn.</summary>
    [Fact]
    public async Task Xoa_KhachSanKhac_403()
    {
        var (foreign, _) = _rig.SeedPair(2);

        var request = _rig.Request();
        (await request.Service.Delete(foreign)).Status.Should().BeFalse();

        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.RuleCount().Should().Be(1);
    }

    /// <summary>UpdatedDate là concurrency token (A-145): UPDATE / DELETE mang mốc đã nạp trong WHERE ⇒ ghi chen bị phát hiện cả ở lô không nạp lại.</summary>
    [Fact]
    public void UpdatedDate_LaConcurrencyToken()
    {
        using var db = new App.Tests.PMS.HotelScope.ProbeOperationalContext(
            new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<App.Api.PMS.Persistence.OperationalContext>().UseSqlite(_rig.Base.Connection).Options);
        db.Model.FindEntityType(typeof(App.Modules.PMS.Domain.NotificationRule))!.FindProperty(nameof(App.Modules.PMS.Domain.NotificationRule.UpdatedDate))!
            .IsConcurrencyToken.Should().BeTrue();
    }

    /// <summary>Sửa / Xoá: hàng bị đổi chen lúc ghi (câu lệnh chạm 0 hàng ⇒ DbUpdateConcurrencyException) ⇒ đọc lại: còn ⇒ ERR-STATE dưới ô ExpectedUpdatedDate (hộp hiện dải «Nạp lại»), không ghi, không nhật ký (A-145).</summary>
    [Fact]
    public async Task SuaXoa_GhiChamKhongHang_ConHang_ErrState()
    {
        var (id, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckInReminder, active: false, leadOffset: 1);
        var edit = await _rig.EditOfAsync(id);
        edit.LeadOffset = 2;
        _rig.Base.Execute("CREATE TRIGGER boom_u BEFORE UPDATE ON \"NotificationRule\" BEGIN SELECT RAISE(IGNORE); END");
        _rig.Base.Execute("CREATE TRIGGER boom_d BEFORE DELETE ON \"NotificationRule\" BEGIN SELECT RAISE(IGNORE); END");

        var edited = await _rig.Request().Service.Edit(edit);
        var deleted = await _rig.Request().Service.Delete(id);

        edited.Status.Should().BeFalse();
        edited.Field.Should().Be("ExpectedUpdatedDate");
        edited.Message.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.StateChangedMessage);
        deleted.Status.Should().BeFalse();
        deleted.Message.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.StateChangedMessage);
        _rig.Row(id).Should().Contain("|1|");
        _rig.RuleCount().Should().Be(1);
        _rig.LogLines(id).Should().BeEmpty();
    }

    /// <summary>Bị chọn làm nạn nhân deadlock (1205) ⇒ câu «vui lòng tải lại», không phải lỗi hệ thống — thêm, sửa, xoá.</summary>
    [Fact]
    public async Task Deadlock_BaoTaiLai()
    {
        var (id, template) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);
        var failure = new NotificationRuleFakeDbException(1205);

        var results = new List<APIResponse<App.Modules.PMS.Application.DTO.NotificationRuleDTO>>
        {
            await _rig.Request(failure: failure).Service.Create(Rig.NewRule(template)),
            await _rig.Request(failure: failure).Service.Edit(await _rig.EditOfAsync(id)),
            await _rig.Request(failure: failure).Service.Delete(id),
        };

        results.Should().OnlyContain(r => !r.Status && r.Message == "Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
    }
}
