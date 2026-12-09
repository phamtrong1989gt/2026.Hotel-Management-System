using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>Mã loại dịch vụ KHÔNG đổi được sau khi tạo (R-02-09-24, dev 2026-12-09): đổi Mã ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi nhật ký; giữ Mã thì sửa Tên được.</summary>
public sealed class ServiceTypeCodeImmutableTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        using var request = _rig.As(ServiceTypeRig.Dept1);
        var id = await request.CreateAsync(ServiceTypeRequest.Revenue("PHONG", "Phong"));
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        using (var change = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await change.UnchangedEditAsync(id);
            edit.Code = "PHONG2";
            var response = await change.EditStamped(edit);
            (response.Status, response.Field, response.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        }
        _rig.Rows("SELECT Code FROM \"ServiceType\"").Should().Equal("PHONG");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        using (var rename = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await rename.UnchangedEditAsync(id);
            edit.Name = "Phong moi";
            (await rename.EditStamped(edit)).Status.Should().BeTrue();
        }
    }
}
