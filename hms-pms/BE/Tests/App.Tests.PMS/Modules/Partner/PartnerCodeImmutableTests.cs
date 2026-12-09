using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Zone;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>Mã đối tác KHÔNG đổi được sau khi tạo (R-03-02-37, dev 2026-12-09): đổi Mã ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi nhật ký; giữ Mã thì sửa Tên được.</summary>
public sealed class PartnerCodeImmutableTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private DateTime? StampOf(int id) => EditStampReader.Of<App.Modules.PMS.Domain.Partner>(_rig.Request(PartnerServiceRig.Dept1).Db, id);

    private EditPartnerCommand Edit(int id, string code, string name)
        => new() { Id = id, PartnerGroupId = 10, Code = code, Name = name, Status = true, ConfirmWarnings = true, ExpectedUpdatedDate = StampOf(id) };

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var request = _rig.Request(PartnerServiceRig.Dept1);
        var created = await request.Service.Create(PartnerServiceRig.NewPartner(10, "P01"));
        created.Status.Should().BeTrue(created.Message + request.Errors);
        var id = created.Data!.Id;
        var logs = _rig.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}'").Count;

        var changed = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P02", "Doi tac P01"));
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"Partner\" WHERE Id = {id}").Should().Equal("P01");
        _rig.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}'").Should().HaveCount(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Doi tac moi"));
        rename.Status.Should().BeTrue(rename.Message);
    }
}
