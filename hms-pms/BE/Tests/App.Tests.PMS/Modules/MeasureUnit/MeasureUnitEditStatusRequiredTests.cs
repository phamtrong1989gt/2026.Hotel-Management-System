using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Nâng lõi 7.2.x (bộ dò <c>edit-command-bool-default</c>): lệnh SỬA đơn vị tính KHÔNG có mặc định cho <c>Status</c> — client bỏ trường thì bị từ chối
/// (MVC qua <c>[Required] bool?</c>, dịch vụ chặn lần hai), KHÔNG lặng lẽ bật lại đơn vị đang Ngừng sử dụng. Mặc định true chỉ ở lệnh thêm (R-01-03-7).
/// </summary>
public sealed class MeasureUnitEditStatusRequiredTests : IDisposable
{
    private readonly MeasureUnitServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public void LenhSua_ThieuStatus_KiemDuLieuTuChoi()
    {
        var command = new EditUnitCommand { Id = 1, Code = "LON", Name = "Lon" };
        command.Status.Should().BeNull("lệnh sửa không được có mặc định");

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditUnitCommand.Status)));
    }

    [Fact]
    public async Task DichVu_SuaThieuStatus_TuChoi_KhongBatLaiBanGhiDangNgung()
    {
        var id = await _rig.CreateAsync(MeasureUnitServiceRig.Dept1, "LON", "Lon");
        var off = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Edit(new EditUnitCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "LON", Name = "Lon", Status = false });
        off.Status.Should().BeTrue(off.Message);

        var missing = await _rig.Request(MeasureUnitServiceRig.Dept1).Service.Edit(new EditUnitCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "LON", Name = "Lon to" });

        (missing.Status, missing.Message, missing.Field).Should().Be((false, "Trạng thái không được để trống", nameof(EditUnitCommand.Status)));
        _rig.Rows("SELECT Name, Status FROM \"Unit\"").Should().Equal("Lon|0");
    }
}
