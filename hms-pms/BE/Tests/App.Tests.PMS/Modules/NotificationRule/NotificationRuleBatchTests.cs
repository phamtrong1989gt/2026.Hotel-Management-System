using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.NotificationRule.NotificationRuleRig;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Hàng loạt (R-14-02-72, -74): Bật có cờ xác nhận như Tắt lô của #42 (không cờ = Atomic + kiểm trong giao dịch, thiếu cờ ⇒ không dòng nào bật); Tắt; Xoá atomic; dòng đăng ký bị loại.</summary>
public sealed class NotificationRuleBatchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Còn cảnh báo mà thiếu cờ ⇒ KHÔNG bật dòng nào (kể cả dòng không dính cảnh báo), không nhật ký quy tắc, kiểm mẫu trong giao dịch SERIALIZABLE; có cờ ⇒ bật hết, mỗi dòng một nhật ký (R-14-02-74).</summary>
    [Fact]
    public async Task Bat_ThieuCo_CoCanhBao_KhongBatDongNao_CoCoThiBatHet()
    {
        var (warned, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, leadOffset: 20);
        var (plain, _) = _rig.SeedPair(1, ENotificationTriggerCode.BookingConfirmed);

        var request = _rig.Request();
        var refused = await request.Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [warned, plain] });

        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ConfirmWarnings");
        refused.Message.Should().Contain("Chu kỳ quét của khách sạn là 15 phút");
        _rig.ActiveCount().Should().Be(0, "không dòng nào được bật");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'IsActive:%'").Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"NotificationRule\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);
        _rig.Spy.ReadsOf("NotificationTemplate").Should().OnlyContain(x => x == System.Data.IsolationLevel.Serializable, "kiểm mẫu nằm TRONG giao dịch ghi SERIALIZABLE (R-14-02-72)");

        var done = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [warned, plain], ConfirmWarnings = true });

        done.Status.Should().BeTrue(done.Message);
        done.Data!.SuccessIds.Should().BeEquivalentTo([warned, plain]);
        _rig.ActiveCount().Should().Be(2);
        _rig.LogLines(warned).Should().Equal("Trạng thái: Ngừng hoạt động → Hoạt động");
        _rig.LogLines(plain).Should().Equal("Trạng thái: Ngừng hoạt động → Hoạt động");
    }

    /// <summary>Lô không cờ mà KHÔNG có cảnh báo: bật thẳng; dòng mẫu đã ngừng bị loại TỪNG DÒNG, dòng khác vẫn bật; dòng đăng ký bị loại; dòng đã bật tính thành công, không ghi lại.</summary>
    [Fact]
    public async Task Bat_KhongCanhBao_LoaiMauNgungVaDongDangKy_DongKhacVanBat()
    {
        var (good, _) = _rig.SeedPair(1, ENotificationTriggerCode.BookingConfirmed);
        var (stale, _) = _rig.SeedPair(1, ENotificationTriggerCode.InvoiceIssued, templateActive: false);
        var (already, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn, active: true);
        var registered = _rig.SeedRule(1, "MOC_MODULE_KHAC", null, null);

        var result = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [good, stale, already, registered] });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SuccessIds.Should().BeEquivalentTo([good, already]);
        result.Data.Failed.OrderBy(f => f.Id).Select(f => (f.Id, f.Code)).Should().Equal((stale, "TEMPLATE_INACTIVE"), (registered, "REGISTERED_READONLY"));
        _rig.Row(good).Should().EndWith($"|1|{Rig.ActorId}");
        _rig.Row(stale).Should().EndWith("|0|");
        _rig.LogLines(already).Should().BeEmpty("đã hoạt động từ trước");
    }

    /// <summary>Có cờ: từng dòng độc lập — mẫu đã ngừng loại dòng đó, dòng khác vẫn bật và có nhật ký; kiểm mẫu đọc TRONG giao dịch của dòng.</summary>
    [Fact]
    public async Task Bat_CoCo_TungDong_KiemMauTrongGiaoDich()
    {
        var (good, _) = _rig.SeedPair(1, ENotificationTriggerCode.BookingConfirmed);
        var (stale, _) = _rig.SeedPair(1, ENotificationTriggerCode.InvoiceIssued, templateActive: false);

        var result = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [good, stale], ConfirmWarnings = true });

        result.Data!.SuccessIds.Should().Equal(good);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((stale, "TEMPLATE_INACTIVE"));
        _rig.Row(stale).Should().EndWith("|0|");
        _rig.Spy.ReadsOf("NotificationTemplate").Should().OnlyContain(x => x != null, "mọi lần đọc mẫu nằm trong giao dịch ghi");
    }

    /// <summary>Lượt không cờ là ATOMIC: một dòng lỗi lúc GHI ⇒ rollback cả lô; lượt có cờ xử lý từng dòng (đúng khuôn tắt lô của #42).</summary>
    [Fact]
    public async Task Bat_LoiLucGhiMotDong_KhongCoThiRollbackCaLo_CoCoThiTungDong()
    {
        var (first, _) = _rig.SeedPair(1, ENotificationTriggerCode.BookingConfirmed);
        var (broken, _) = _rig.SeedPair(1, ENotificationTriggerCode.InvoiceIssued);
        _rig.Base.Execute($"CREATE TRIGGER boom BEFORE UPDATE ON \"NotificationRule\" WHEN OLD.Id = {broken} BEGIN SELECT RAISE(IGNORE); END");

        var atomic = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [first, broken] });
        atomic.Data!.Outcome.Should().Be(BatchOutcome.AtomicRollback);
        _rig.ActiveCount().Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'IsActive:%'").Should().Be(0);

        var perRow = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [first, broken], ConfirmWarnings = true });
        perRow.Data!.Outcome.Should().Be(BatchOutcome.PartialSuccess);
        perRow.Data.SuccessIds.Should().Equal(first);
        _rig.LogLines(first).Should().Equal("Trạng thái: Ngừng hoạt động → Hoạt động");
        _rig.LogLines(broken).Should().BeEmpty();
    }

    /// <summary>Lượt không cờ bị từ chối mà lô có dòng đã bật: gửi lại CÙNG khoá phải được kiểm LẠI (không trả kết quả cũ) và hết cảnh báo thì chạy thật.</summary>
    [Fact]
    public async Task Bat_KhongCo_BiTuChoi_GuiLaiCungKhoa_VanKiemLai()
    {
        var (warned, _) = _rig.SeedPair(1, ENotificationTriggerCode.HoldUntilAlert, ENotificationChannel.Internal, leadOffset: 20);
        var (already, _) = _rig.SeedPair(1, ENotificationTriggerCode.BookingConfirmed, active: true);
        NotificationRuleBatchActivateRequest SameKey() => new() { SelectedIds = [warned, already], IdempotencyKey = "khoa-1" };

        var first = await _rig.Request().Service.BatchActivateAsync(SameKey());
        var again = await _rig.Request().Service.BatchActivateAsync(SameKey());

        first.Field.Should().Be("ConfirmWarnings");
        again.Status.Should().BeFalse("không trả lại kết quả đã nhớ");
        again.Field.Should().Be("ConfirmWarnings");
        _rig.ActiveCount().Should().Be(1);

        _rig.SeedSetting(1, 5);
        var freed = await _rig.Request().Service.BatchActivateAsync(SameKey());
        freed.Status.Should().BeTrue(freed.Message);
        _rig.ActiveCount().Should().Be(2);
    }

    /// <summary>Tắt lô: không cảnh báo, dòng đã tắt tính thành công không ghi lại, dòng đăng ký bị loại; mỗi dòng đổi có nhật ký riêng.</summary>
    [Fact]
    public async Task Tat_KhongCanhBao_LoaiDongDangKy()
    {
        var (on, _) = _rig.SeedPair(1, active: true);
        var (off, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);
        var registered = _rig.SeedRule(1, "MOC_MODULE_KHAC", null, null, active: true);

        var result = await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on, off, registered] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([on, off]);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((registered, "REGISTERED_READONLY"));
        _rig.Row(on).Should().EndWith($"|0|{Rig.ActorId}");
        _rig.Row(registered).Should().EndWith("|1|");
        _rig.LogLines(on).Should().Equal("Trạng thái: Hoạt động → Ngừng hoạt động");
        _rig.LogLines(off).Should().BeEmpty();
    }

    /// <summary>Xoá lô: đang hoạt động ⇒ RULE_ACTIVE, dòng đăng ký ⇒ REGISTERED_READONLY, không còn ⇒ NOT_FOUND, dòng sạch vẫn xoá có nhật ký; thiếu xác nhận phá huỷ ⇒ không xoá.</summary>
    [Fact]
    public async Task Xoa_LoaiTungDongBiChan_DongKhacVanXoa()
    {
        var (active, _) = _rig.SeedPair(1, active: true);
        var (clean, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);
        var registered = _rig.SeedRule(1, "MOC_MODULE_KHAC", null, null);

        var unconfirmed = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [clean] });
        unconfirmed.Status.Should().BeFalse();
        _rig.RuleCount().Should().Be(3);

        var result = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [active, clean, registered, 9999], ConfirmIrreversible = true });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SuccessIds.Should().Equal(clean);
        result.Data.Failed.OrderBy(f => f.Id).Select(f => (f.Id, f.Code)).Should().Equal((active, "RULE_ACTIVE"), (registered, "REGISTERED_READONLY"), (9999, "NOT_FOUND"));
        _rig.RuleCount().Should().Be(2);
        _rig.LogLines(clean).Should().Equal("Xóa quy tắc thông báo: Chào mừng khi Check-in — Email");
    }

    /// <summary>Xoá lô ATOMIC: một dòng bị đổi chen lúc ghi ⇒ không dòng nào bị xoá, không nhật ký xoá.</summary>
    [Fact]
    public async Task Xoa_LoiLucGhiMotDong_RollbackCaLo()
    {
        var (first, _) = _rig.SeedPair(1);
        var (broken, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);
        _rig.Base.Execute($"CREATE TRIGGER boom BEFORE DELETE ON \"NotificationRule\" WHEN OLD.Id = {broken} BEGIN SELECT RAISE(IGNORE); END");

        var result = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [first, broken], ConfirmIrreversible = true });

        result.Data!.Outcome.Should().Be(BatchOutcome.AtomicRollback);
        _rig.RuleCount().Should().Be(2);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa quy tắc%'").Should().Be(0);
    }

    /// <summary>Xoá lô đọc lại cờ TRONG giao dịch: quy tắc được bật chen vào SAU khi lô nạp dòng (trước giao dịch) thì KHÔNG bị xoá (RULE_ACTIVE).</summary>
    [Fact]
    public async Task Xoa_QuyTacVuaDuocBat_KhongBiXoa()
    {
        var (id, _) = _rig.SeedPair(1);

        var request = _rig.Request();
        request.Transaction.BeforeTransaction = () => _rig.Base.Execute($"UPDATE \"NotificationRule\" SET IsActive = 1 WHERE Id = {id}");
        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });

        result.Data!.Failed.Select(f => f.Code).Should().Equal("RULE_ACTIVE");
        _rig.RuleCount().Should().Be(1);
    }

    /// <summary>Bật lô không cờ: mẫu bị TẮT chen vào sau khi lô nạp dòng (trước giao dịch) thì phép kiểm TRONG giao dịch vẫn thấy ⇒ TEMPLATE_INACTIVE, quy tắc không bật (R-14-02-72; chiều đối ứng của #42 đếm quy tắc hoạt động khi tắt mẫu).</summary>
    [Fact]
    public async Task Bat_MauVuaBiTat_TrongGiaoDich_BiLoai()
    {
        var (id, template) = _rig.SeedPair(1);

        var request = _rig.Request();
        request.Transaction.BeforeTransaction = () => _rig.Base.Execute($"UPDATE \"NotificationTemplate\" SET IsActive = 0 WHERE Id = {template}");
        var result = await request.Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [id] });

        result.Data!.Failed.Select(f => f.Code).Should().Equal("TEMPLATE_INACTIVE");
        _rig.ActiveCount().Should().Be(0);
    }

    /// <summary>Bật lô CÓ cờ: mẫu bị tắt chen vào trước giao dịch của dòng ⇒ dòng đó TEMPLATE_INACTIVE.</summary>
    [Fact]
    public async Task Bat_CoCo_MauVuaBiTat_TrongGiaoDichCuaDong_BiLoai()
    {
        var (id, template) = _rig.SeedPair(1);

        var request = _rig.Request();
        request.Transaction.BeforeTransaction = () => _rig.Base.Execute($"UPDATE \"NotificationTemplate\" SET IsActive = 0 WHERE Id = {template}");
        var result = await request.Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [id], ConfirmWarnings = true });

        result.Data!.Failed.Select(f => f.Code).Should().Equal("TEMPLATE_INACTIVE");
        _rig.ActiveCount().Should().Be(0);
    }

    /// <summary>Quá 100 Id ⇒ mọi thao tác lô từ chối cả lô, không ghi — kể cả Bật không cờ (không rơi sang câu cảnh báo) (R-14-02-74).</summary>
    [Fact]
    public async Task QuaTramId_TuChoiCaLo_KhongGhi()
    {
        var (id, _) = _rig.SeedPair(1);
        var ids = new[] { id }.Concat(Enumerable.Range(10_000, 100)).ToList();
        ids.Should().HaveCount(101);

        var activate = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = ids });
        var confirmed = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = ids, ConfirmWarnings = true });
        var off = await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = ids });
        var delete = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = ids, ConfirmIrreversible = true });

        (bool Status, string? Message)[] replies = [(activate.Status, activate.Message), (confirmed.Status, confirmed.Message), (off.Status, off.Message), (delete.Status, delete.Message)];
        replies.Should().OnlyContain(x => !x.Status && x.Message!.Contains("100"));
        activate.Field.Should().NotBe("ConfirmWarnings");
        _rig.Row(id).Should().EndWith("|0|");
    }

    /// <summary>DryRun không ghi gì; Bật không cờ vẫn trả cảnh báo (kiểm trong giao dịch chỉ đọc).</summary>
    [Fact]
    public async Task DryRun_KhongGhi()
    {
        var (warned, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, leadOffset: 20);
        var (clean, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);

        var preview = await _rig.Request().Service.BatchActivateAsync(new NotificationRuleBatchActivateRequest { SelectedIds = [clean], DryRun = true });
        preview.Data!.Outcome.Should().Be(BatchOutcome.DryRun);
        var delete = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [warned, clean], ConfirmIrreversible = true, DryRun = true });
        delete.Data!.Outcome.Should().Be(BatchOutcome.DryRun);

        _rig.ActiveCount().Should().Be(0);
        _rig.RuleCount().Should().Be(2);
    }

    /// <summary>Deadlock (1205) lúc ghi lô ⇒ câu «vui lòng tải lại» với mã CONCURRENT_WRITE ở dòng gốc, không phải câu lỗi chung.</summary>
    [Fact]
    public async Task Deadlock_LucGhiLo_BaoTaiLai()
    {
        var (id, _) = _rig.SeedPair(1, active: true);

        var result = await _rig.Request(failure: new NotificationRuleFakeDbException(1205)).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] });

        result.Data!.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().Equal((id, "CONCURRENT_WRITE", "Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại"));
        _rig.Row(id).Should().EndWith("|1|");
    }

    /// <summary>
    /// Tắt lô (từng dòng): hàng bị người khác đổi / xoá chen giữa lúc nạp lại và lúc ghi (UPDATE chạm 0 hàng ⇒ DbUpdateConcurrencyException) ⇒ dòng đó ERR-STATE «tải lại» (MapFailure dịch qua
    /// HotelCatalogWriteErrors.MapBatchFailure), KHÔNG «Lỗi xử lý bản ghi» chung; dòng khác vẫn tắt, chỉ dòng đã tắt có nhật ký (A-145).
    /// </summary>
    [Fact]
    public async Task Tat_HangBiDoiChenLucGhi_ErrState_DongKhacVanTat()
    {
        var (first, _) = _rig.SeedPair(1, active: true);
        var (broken, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn, active: true);
        _rig.Base.Execute($"CREATE TRIGGER boom BEFORE UPDATE ON \"NotificationRule\" WHEN OLD.Id = {broken} BEGIN SELECT RAISE(IGNORE); END");

        var result = await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first, broken] });

        result.Data!.SuccessIds.Should().Equal(first);
        result.Data.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().Equal((broken, "ERR-STATE", App.Modules.PMS.Application.CatalogEditStamp.StateChangedMessage));
        _rig.Row(first).Should().EndWith("|0|" + Rig.ActorId);
        _rig.Row(broken).Should().EndWith("|1|");
        _rig.LogLines(broken).Should().BeEmpty();
    }
}
