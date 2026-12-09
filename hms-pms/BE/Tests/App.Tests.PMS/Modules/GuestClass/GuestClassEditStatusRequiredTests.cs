using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.GuestClass;

/// <summary>
/// Nâng lõi 7.2.x (bộ dò <c>edit-command-bool-default</c>): lệnh SỬA hạng khách KHÔNG có mặc định cho <c>Status</c> — client bỏ trường thì bị từ chối
/// (MVC qua <c>[Required] bool?</c>, dịch vụ chặn lần hai), KHÔNG lặng lẽ bật lại hạng đang Ngừng sử dụng. Mặc định true chỉ ở lệnh thêm (R-01-02-7).
/// </summary>
public sealed class GuestClassEditStatusRequiredTests : IDisposable
{
    private readonly GuestClassServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public void LenhSua_ThieuStatus_KiemDuLieuTuChoi()
    {
        var command = new EditGuestClassCommand { Id = 1, Code = "VIP", Name = "Khach VIP" };
        command.Status.Should().BeNull("lệnh sửa không được có mặc định");

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditGuestClassCommand.Status)));
    }

    [Fact]
    public async Task DichVu_SuaThieuStatus_TuChoi_KhongBatLaiBanGhiDangNgung()
    {
        var id = await _rig.CreateAsync(GuestClassServiceRig.Dept1, "VIP", "Khach VIP");
        var off = await _rig.Request(GuestClassServiceRig.Dept1).Service.Edit(new EditGuestClassCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), IsHighlighted = false, Code = "VIP", Name = "Khach VIP", Status = false });
        off.Status.Should().BeTrue(off.Message);

        var missing = await _rig.Request(GuestClassServiceRig.Dept1).Service.Edit(new EditGuestClassCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), IsHighlighted = false, Code = "VIP", Name = "Doi ten" });

        (missing.Status, missing.Message, missing.Field).Should().Be((false, "Trạng thái không được để trống", nameof(EditGuestClassCommand.Status)));
        _rig.Rows("SELECT Name, Status FROM \"GuestClass\"").Should().Equal("Khach VIP|0");
    }
}
