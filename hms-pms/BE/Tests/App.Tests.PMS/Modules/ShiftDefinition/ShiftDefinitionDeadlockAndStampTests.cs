using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Complaint;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Review toàn bộ danh mục 2026-12-03 (A-145, Lô 5): (1) lệnh ghi bị chọn làm nạn nhân deadlock 1205 ⇒ <see cref="ResponseMessages.ConcurrentWrite"/> «thử lại», KHÔNG ghi dòng / nhật ký / <c>CommandRequest</c>,
/// gửi lại CÙNG <c>RequestId</c> vẫn chạy (không coi là lỗi hệ thống); (2) mốc <c>UpdatedDate</c> qua helper chung <c>CatalogEditStamp</c>: so đúng tick, mốc mới KHÔNG lùi khi mốc đang lưu ở tương lai.
/// Deadlock giả: <see cref="FakeDeadlockException"/> (mã 1205, <c>SqlConcurrencyErrors.IsDeadlock</c> của lõi nhận ra) ném ngay trước giao dịch ghi qua móc <c>beforeTransaction</c> của giàn.
/// </summary>
public sealed class ShiftDefinitionDeadlockAndStampTests : IDisposable
{
    private static readonly DateTime Seeded = new(2026, 1, 1);

    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static EditShiftDefinitionCommand Edit(int id, string requestId, string name = "Ca Moi", DateTime? expected = null)
        => new() { Id = id, Name = name, StartTime = "06:00", EndTime = "14:00", Order = 1, ExpectedUpdatedDate = expected ?? Seeded, ConfirmUsed = false, RequestId = requestId };

    private static void Deadlock() => throw new FakeDeadlockException();

    [Fact]
    public async Task Sua_Deadlock_ConcurrentWrite_KhongGhi_KhongLuuRequestId_GuiLaiCungMaChayDuoc()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");

        var response = await _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: Deadlock).Service.Edit(Edit(id, "REQ-D"));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite), "nạn nhân deadlock ⇒ «thử lại», không phải lỗi hệ thống");
        _rig.Row(id).Should().StartWith("Ca Sang|", "không ghi gì");
        _rig.UpdatedText(id).Should().Be("2026-01-01 00:00:00");
        _rig.LogLines(id).Should().BeEmpty();
        _rig.RequestCount().Should().Be(0, "deadlock KHÔNG lưu theo RequestId");

        var again = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-D"));
        again.Status.Should().BeTrue(again.Message + " — gửi lại CÙNG RequestId sau deadlock phải chạy");
        _rig.Row(id).Should().StartWith("Ca Moi|");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NgungDung_DungLai_Deadlock_ConcurrentWrite_KhongDoiTrangThai_KhongLuuRequestId(bool activate)
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", active: !activate);
        var command = new SetShiftDefinitionActiveCommand { Id = id, ExpectedUpdatedDate = Seeded, RequestId = "REQ-A" };
        var service = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: Deadlock).Service;

        var response = activate ? await service.ReactivateShiftDefinition(command) : await service.DeactivateShiftDefinition(command);

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Row(id).Should().Be($"Ca Sang|06:00:00|14:00:00|{(activate ? 0 : 1)}|1|1", "trạng thái giữ nguyên");
        _rig.LogLines(id).Should().BeEmpty();
        _rig.RequestCount().Should().Be(0);
    }

    [Fact]
    public async Task Them_Deadlock_ConcurrentWrite_KhongTaoCa_KhongLuuRequestId()
    {
        var response = await _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: Deadlock).Service
            .CreateShiftDefinition(new CreateShiftDefinitionCommand { Name = "Ca Sang", StartTime = "06:00", EndTime = "14:00", Order = 1, RequestId = "REQ-C" });

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.DefinitionCount().Should().Be(0);
        _rig.RequestCount().Should().Be(0);
    }

    [Fact]
    public async Task MocDangLuuOTuongLai_SuaVaNgungDung_MocMoiKhongLui_LonHonMotTick()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", updatedDate: "2099-01-01 00:00:00");
        var future = new DateTime(2099, 1, 1);

        var edited = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-F1", expected: future));
        edited.Status.Should().BeTrue(edited.Message);
        _rig.UpdatedText(id).Should().Be("2099-01-01 00:00:00.0000001", "giờ hiện tại nhỏ hơn mốc đang lưu ⇒ mốc cũ + 1 tick (CatalogEditStamp.Next), KHÔNG lùi");

        var off = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(
            new SetShiftDefinitionActiveCommand { Id = id, ExpectedUpdatedDate = future.AddTicks(1), RequestId = "REQ-F2" });
        off.Status.Should().BeTrue(off.Message + " — mốc khớp đúng tick (CatalogEditStamp.Matches)");
        _rig.UpdatedText(id).Should().Be("2099-01-01 00:00:00.0000002");
    }
}
