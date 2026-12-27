using System.Data;
using App.Modules.PMS.Application.Command;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.NotificationTemplate.NotificationTemplateServiceRig;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>Hàng loạt (R-14-01-35 … -38): tắt lô thiếu cờ xác nhận không ghi gì; xoá lô loại từng dòng bị chặn, dòng khác vẫn xoá; mỗi mẫu đổi / xoá có dòng nhật ký riêng.</summary>
public sealed class NotificationTemplateBatchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Còn quy tắc hoạt động mà thiếu <c>ConfirmInUse</c> ⇒ không ghi dòng nào (kể cả dòng không có quy tắc); xác nhận ⇒ tắt mọi dòng, dòng đã ngừng không ghi lại.</summary>
    [Fact]
    public async Task TatLo_ThieuXacNhan_KhongGhiDongNao_XacNhanThiTatHet()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "TPL_USED");
        var free = await _rig.CreateAsync(Rig.Dept1, "TPL_FREE");
        var stopped = await _rig.CreateAsync(Rig.Dept1, "TPL_STOPPED", isActive: false);
        _rig.SeedRule(1, used);
        _rig.SeedRule(1, used);
        _rig.SeedRule(1, free, active: false);

        var counts = await _rig.Request(Rig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [used, free, stopped] });
        counts.Data!.Select(x => (x.Code, x.Count)).Should().Equal(("TPL_USED", 2));

        var refused = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [used, free, stopped] });

        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ConfirmInUse");
        refused.Message.Should().Contain("2 quy tắc");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(2, "không dòng nào được ghi");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Trạng thái:%'").Should().Be(0, "không mẫu nào có dòng nhật ký đổi (chỉ có dòng tổng kết của lõi)");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);
        _rig.RuleCounts.Last().Should().Be((true, (IsolationLevel?)IsolationLevel.Serializable), "phép kiểm cờ nằm TRONG giao dịch ghi SERIALIZABLE (R-14-01-37)");

        var done = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [used, free, stopped], ConfirmInUse = true });

        done.Status.Should().BeTrue(done.Message);
        _rig.RuleCounts.Should().HaveCount(2, "một lượt đếm cho hộp M7 + một lượt kiểm của lô bị từ chối; đã xác nhận thì không đếm lại");
        done.Data!.SuccessCount.Should().Be(3);
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(0);
        _rig.Rows($"SELECT ObjectId FROM \"Log\" WHERE Action = 'Trạng thái: Hoạt động → Ngừng hoạt động' ORDER BY Id").Should().BeEquivalentTo([$"{used}", $"{free}"]);
        _rig.Rows($"SELECT IFNULL(UpdatedUser, '') FROM \"NotificationTemplate\" WHERE Id = {stopped}").Should().Equal("");
    }

    /// <summary>Không còn quy tắc hoạt động ⇒ tắt ngay không cần cờ; Bật lô bỏ qua dòng đã bật, không cảnh báo (R-14-01-36).</summary>
    [Fact]
    public async Task TatLo_KhongCoQuyTacHoatDong_GhiNgay_BatLoBoQuaDongDaBat()
    {
        var first = await _rig.CreateAsync(Rig.Dept1, "TPL_1");
        var second = await _rig.CreateAsync(Rig.Dept1, "TPL_2", isActive: false);
        _rig.SeedRule(1, first, active: false);

        var off = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [first] });
        off.Status.Should().BeTrue(off.Message);

        var on = await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [first, second] });
        on.Data!.SuccessCount.Should().Be(2);
        var again = await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [first, second] });
        again.Data!.SuccessCount.Should().Be(2, "dòng đã hoạt động tính là thành công");

        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Trạng thái: Ngừng hoạt động → Hoạt động'").Should().Be(2, "chỉ lượt đổi thật mới ghi dòng của mẫu");
    }

    /// <summary>Xoá lô: đang hoạt động ⇒ TEMPLATE_ACTIVE; còn quy tắc / nhật ký ⇒ IN_USE đúng tổng; dòng sạch vẫn xoá; thiếu xác nhận phá huỷ ⇒ không xoá.</summary>
    [Fact]
    public async Task XoaLo_LoaiTungDongBiChan_DongKhacVanXoa()
    {
        var active = await _rig.CreateAsync(Rig.Dept1, "TPL_ACTIVE");
        var referenced = await _rig.CreateAsync(Rig.Dept1, "TPL_REF", isActive: false);
        var logged = await _rig.CreateAsync(Rig.Dept1, "TPL_LOG", isActive: false);
        var clean = await _rig.CreateAsync(Rig.Dept1, "TPL_CLEAN", isActive: false);
        _rig.SeedRule(1, referenced, active: false);
        _rig.SeedLog(1, referenced);
        _rig.SeedLog(1, logged);

        var unconfirmed = await _rig.Request(Rig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [clean] });
        unconfirmed.Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(4);

        var result = await _rig.Request(Rig.Dept1).Service.BatchDeleteAsync(
            new BatchActionRequest { SelectedIds = [active, referenced, logged, clean, 9999], ConfirmIrreversible = true });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SuccessIds.Should().Equal(clean);
        result.Data.Failed.OrderBy(f => f.Id).Select(f => (f.Id, f.Code)).Should().Equal(
            (active, "TEMPLATE_ACTIVE"), (referenced, "IN_USE"), (logged, "IN_USE"), (9999, "NOT_FOUND"));
        result.Data.Failed.Single(f => f.Id == referenced).Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(3);
        _rig.Rows("SELECT ObjectId FROM \"Log\" WHERE Action LIKE 'Xóa mẫu thông báo:%'").Should().Equal($"{clean}");
    }

    /// <summary>Quá 100 Id ⇒ mọi thao tác lô từ chối cả lô, không ghi — kể cả Tắt lô không cờ (không rơi sang câu cảnh báo) và đếm theo lô (R-14-01-35).</summary>
    [Fact]
    public async Task QuaTramId_TuChoiCaLo_KhongGhi()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "TPL_USED");
        var stopped = await _rig.CreateAsync(Rig.Dept1, "TPL_STOPPED", isActive: false);
        _rig.SeedRule(1, used);
        var ids = new[] { used, stopped }.Concat(Enumerable.Range(10_000, 99)).ToList();
        ids.Should().HaveCount(101);

        var unconfirmed = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = ids });
        var confirmed = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = ids, ConfirmInUse = true });
        var activate = await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = ids });
        var delete = await _rig.Request(Rig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = ids, ConfirmIrreversible = true });
        var count = await _rig.Request(Rig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = ids });

        (bool Status, string? Message)[] replies =
            [(unconfirmed.Status, unconfirmed.Message), (confirmed.Status, confirmed.Message), (activate.Status, activate.Message), (delete.Status, delete.Message), (count.Status, count.Message)];
        replies.Should().OnlyContain(x => !x.Status && x.Message!.Contains("100"));
        unconfirmed.Field.Should().NotBe("ConfirmInUse");
        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"NotificationTemplate\" ORDER BY Id").Should().Equal($"{used}|1|", $"{stopped}|0|");
    }

    /// <summary>Xoá lô là ATOMIC (luật khung cho xoá có đếm tham chiếu): một dòng bị đổi chen lúc ghi ⇒ KHÔNG dòng nào bị xoá, không dòng nhật ký xoá.</summary>
    [Fact]
    public async Task XoaLo_LoiLucGhiMotDong_RollbackCaLo()
    {
        var first = await _rig.CreateAsync(Rig.Dept1, "TPL_OK", isActive: false);
        var broken = await _rig.CreateAsync(Rig.Dept1, "TPL_BOOM", isActive: false);
        // RAISE(IGNORE) ⇒ câu DELETE chạm 0 hàng, EF coi là xung đột đồng thời — đúng tình huống «hàng vừa bị đổi / xoá chen».
        _rig.Execute("CREATE TRIGGER boom BEFORE DELETE ON \"NotificationTemplate\" WHEN OLD.Code = 'TPL_BOOM' BEGIN SELECT RAISE(IGNORE); END");

        var result = await _rig.Request(Rig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [first, broken], ConfirmIrreversible = true });

        result.Data!.Outcome.Should().Be(BatchOutcome.AtomicRollback);
        result.Data.SuccessCount.Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa mẫu thông báo:%'").Should().Be(0);
    }

    /// <summary>Tắt lô KHÔNG cờ (atomic, SERIALIZABLE) bị chọn làm nạn nhân deadlock (1205) ⇒ dòng mang câu «tải lại» với mã CONCURRENT_WRITE như phía quy tắc, không câu lỗi chung, không ghi (A-140).</summary>
    [Fact]
    public async Task TatLo_KhongCo_Deadlock_BaoTaiLai_KhongGhi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");

        var result = await _rig.Request(Rig.Dept1, new App.Tests.PMS.Modules.NotificationRule.NotificationRuleFakeDbException(1205))
            .Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [id] });

        // Lỗi ném ở phép kiểm TRONG giao dịch (chưa gắn dòng) ⇒ lõi ghi lỗi gốc (Id 0) mang câu đã dịch, dòng của lô nhận ATOMIC_ROLLBACK.
        result.Data!.Failed.Should().ContainSingle(f => f.Code == "CONCURRENT_WRITE")
            .Which.Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
        result.Data.Failed.Should().Contain(f => f.Id == id && f.Code == "ATOMIC_ROLLBACK");
        result.Data.SuccessIds.Should().BeEmpty();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(1);
    }

    /// <summary>Xoá ĐƠN (SERIALIZABLE) bị chọn làm nạn nhân deadlock (1205) lúc đếm tham chiếu ⇒ câu «tải lại», không lỗi hệ thống, mẫu còn nguyên (A-140).</summary>
    [Fact]
    public async Task XoaDon_Deadlock_BaoTaiLai_KhongXoa()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A", isActive: false);

        var result = await _rig.Request(Rig.Dept1, new App.Tests.PMS.Modules.NotificationRule.NotificationRuleFakeDbException(1205)).Service.Delete(id);

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(1);
    }

    /// <summary>Xoá LÔ (atomic, đếm trong giao dịch) bị deadlock (1205) ⇒ câu «tải lại» mã CONCURRENT_WRITE (MapFailure), không xoá dòng nào (A-140).</summary>
    [Fact]
    public async Task XoaLo_Deadlock_BaoTaiLai_KhongXoa()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A", isActive: false);

        var result = await _rig.Request(Rig.Dept1, new App.Tests.PMS.Modules.NotificationRule.NotificationRuleFakeDbException(1205))
            .Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });

        result.Data!.Failed.Should().ContainSingle(f => f.Code == "CONCURRENT_WRITE")
            .Which.Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
        result.Data.SuccessIds.Should().BeEmpty();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(1);
    }

    /// <summary>Tắt lô: lượt KHÔNG cờ chạy atomic (để kiểm trong giao dịch) nên lỗi ghi một dòng rollback cả lô; lượt CÓ cờ xử lý từng dòng độc lập (R-14-01-35).</summary>
    [Fact]
    public async Task TatLo_LoiLucGhiMotDong_KhongCoThiRollbackCaLo_CoCoThiTungDong()
    {
        var first = await _rig.CreateAsync(Rig.Dept1, "TPL_OK");
        var broken = await _rig.CreateAsync(Rig.Dept1, "TPL_BOOM");
        _rig.Execute("CREATE TRIGGER boom BEFORE UPDATE ON \"NotificationTemplate\" WHEN OLD.Code = 'TPL_BOOM' BEGIN SELECT RAISE(IGNORE); END");

        var atomic = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [first, broken] });
        atomic.Data!.Outcome.Should().Be(BatchOutcome.AtomicRollback);
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Trạng thái:%'").Should().Be(0);

        var perRow = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [first, broken], ConfirmInUse = true });
        perRow.Data!.Outcome.Should().Be(BatchOutcome.PartialSuccess);
        perRow.Data.SuccessIds.Should().Equal(first);
        _rig.Rows("SELECT Id, IsActive FROM \"NotificationTemplate\" ORDER BY Id").Should().Equal($"{first}|0", $"{broken}|1");
        _rig.Rows("SELECT ObjectId FROM \"Log\" WHERE Action LIKE 'Trạng thái:%'").Should().Equal($"{first}");
        // Dòng bị sửa chen (RowVersion chạm 0 hàng ⇒ DbUpdateConcurrencyException) mang câu «tải lại», không «Lỗi xử lý bản ghi» chung (A-145).
        perRow.Data.Failed.Should().ContainSingle(f => f.Id == broken)
            .Which.Code.Should().Be("CONCURRENT_WRITE");
        perRow.Data.Failed.Single(f => f.Id == broken).Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
    }

    /// <summary>Bật lô (từng dòng độc lập): hàng bị người khác sửa chen giữa lúc nạp và lúc ghi (UPDATE chạm 0 hàng ⇒ DbUpdateConcurrencyException) ⇒ dòng đó CONCURRENT_WRITE «tải lại», dòng khác vẫn bật, chỉ dòng đã bật có nhật ký (A-145).</summary>
    [Fact]
    public async Task BatLo_HangBiSuaChen_BaoTaiLai_DongKhacVanBat()
    {
        var first = await _rig.CreateAsync(Rig.Dept1, "TPL_OK", isActive: false);
        var broken = await _rig.CreateAsync(Rig.Dept1, "TPL_BOOM", isActive: false);
        _rig.Execute("CREATE TRIGGER boom BEFORE UPDATE ON \"NotificationTemplate\" WHEN OLD.Code = 'TPL_BOOM' BEGIN SELECT RAISE(IGNORE); END");

        var result = await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [first, broken] });

        result.Data!.SuccessIds.Should().Equal(first);
        var failure = result.Data.Failed.Should().ContainSingle(f => f.Id == broken).Subject;
        failure.Code.Should().Be("CONCURRENT_WRITE");
        failure.Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
        _rig.Rows("SELECT Id, IsActive FROM \"NotificationTemplate\" ORDER BY Id").Should().Equal($"{first}|1", $"{broken}|0");
        _rig.Rows("SELECT ObjectId FROM \"Log\" WHERE Action LIKE 'Trạng thái:%'").Should().Equal($"{first}");
    }

    /// <summary>
    /// Lượt Tắt KHÔNG cờ bị từ chối mà trong lô có dòng đã ngừng (lõi coi là «thành công một phần» và nhớ theo <c>IdempotencyKey</c>): gửi lại CÙNG khoá phải được kiểm LẠI — vẫn trả <c>Field = ConfirmInUse</c>,
    /// và hết quy tắc dùng thì chạy thật, không trả kết quả cũ.
    /// </summary>
    [Fact]
    public async Task TatLo_KhongCo_BiTuChoi_GuiLaiCungKhoa_VanKiemLai()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "TPL_USED");
        var stopped = await _rig.CreateAsync(Rig.Dept1, "TPL_STOPPED", isActive: false);
        _rig.SeedRule(1, used);
        NotificationTemplateBatchDeactivateRequest SameKey() => new() { SelectedIds = [used, stopped], IdempotencyKey = "khoa-1" };

        var first = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(SameKey());
        var again = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(SameKey());

        first.Field.Should().Be("ConfirmInUse");
        again.Status.Should().BeFalse("không trả lại kết quả đã nhớ");
        again.Field.Should().Be("ConfirmInUse");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(1);

        _rig.Execute("UPDATE \"NotificationRule\" SET IsActive = 0");
        var freed = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(SameKey());

        freed.Status.Should().BeTrue(freed.Message);
        freed.Data!.Failed.Should().BeEmpty();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE IsActive = 1").Should().Be(0);
    }

    /// <summary>Chạy thử (<c>DryRun</c>) không ghi gì ở cả ba thao tác; vẫn nêu dòng bị chặn và vẫn đòi cờ khi Tắt mẫu đang được dùng.</summary>
    [Fact]
    public async Task DryRun_KhongGhi_VanNeuDongBiChan()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "TPL_USED");
        var stopped = await _rig.CreateAsync(Rig.Dept1, "TPL_STOPPED", isActive: false);
        _rig.SeedRule(1, used);

        var delete = await _rig.Request(Rig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, stopped], ConfirmIrreversible = true, DryRun = true });
        delete.Data!.Outcome.Should().Be(BatchOutcome.DryRun);
        delete.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((used, "TEMPLATE_ACTIVE"));

        var off = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [used], DryRun = true });
        off.Field.Should().Be("ConfirmInUse");
        var offConfirmed = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [used], ConfirmInUse = true, DryRun = true });
        offConfirmed.Data!.Outcome.Should().Be(BatchOutcome.DryRun);
        var on = await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped], DryRun = true });
        on.Data!.Outcome.Should().Be(BatchOutcome.DryRun);

        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"NotificationTemplate\" ORDER BY Id").Should().Equal($"{used}|1|", $"{stopped}|0|");
    }
}
