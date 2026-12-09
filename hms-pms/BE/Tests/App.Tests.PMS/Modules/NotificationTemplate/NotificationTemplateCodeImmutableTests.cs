using Rig = App.Tests.PMS.Modules.NotificationTemplate.NotificationTemplateServiceRig;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// Mã mẫu thông báo KHÔNG đổi được sau khi tạo (R-14-01-2, dev 2026-12-09): đổi sang mã KHÁC ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô <c>Code</c> (tách khỏi IMMUTABLE_FIELD của Loại / Kênh), không ghi;
/// gửi lại đúng mã (kể cả khác hoa thường — mã luôn lưu chữ HOA) và đổi Tên thì được.
/// </summary>
public sealed class NotificationTemplateCodeImmutableTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GuiLaiMaHoacDoiTenThiDuoc()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "XAC_NHAN");
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var edit = await _rig.EditOfAsync(Rig.Dept1, id);
        edit.Code = "XAC_NHAN_2";
        var changed = await _rig.Request(Rig.Dept1).Service.Edit(edit);
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Equal("XAC_NHAN");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var resend = await _rig.EditOfAsync(Rig.Dept1, id);
        resend.Name = "Mẫu xác nhận mới";
        var saved = await _rig.Request(Rig.Dept1).Service.Edit(resend);
        saved.Status.Should().BeTrue(saved.Message);
    }
}
