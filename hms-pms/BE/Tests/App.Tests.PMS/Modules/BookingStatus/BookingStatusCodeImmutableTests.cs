using App.Modules.PMS.Application.Command;
using Rig = App.Tests.PMS.Modules.BookingStatus.BookingStatusServiceRig;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>Mã trạng thái đặt phòng KHÔNG đổi được sau khi tạo (R-01-04-6, dev 2026-12-09): đổi Mã ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi nhật ký; giữ Mã thì sửa Tên được.</summary>
public sealed class BookingStatusCodeImmutableTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var logs = _rig.LogsOf(id).Count;
        logs.Should().BeGreaterThan(0, "Thêm đã ghi nhật ký của bản ghi này — phép so «không ghi nhật ký» bên dưới không rỗng");
        var allLogs = _rig.Rows("SELECT COUNT(*) FROM \"Log\"").Single();

        var changed = await _rig.Request(Rig.Dept1).Service.Edit(new EditBookingStatusCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA2", Name = "Booking OTA", Status = true });
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows("SELECT Code FROM \"BookingStatus\"").Should().Equal("OTA");
        _rig.LogsOf(id).Should().HaveCount(logs, "bị chặn ⇒ không ghi nhật ký");
        _rig.Rows("SELECT COUNT(*) FROM \"Log\"").Single().Should().Be(allLogs, "bị chặn ⇒ cả bảng nhật ký không thêm dòng nào (kể cả dòng gắn ObjectId khác)");

        var rename = await _rig.Request(Rig.Dept1).Service.Edit(new EditBookingStatusCommand { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA", Name = "Booking OTA 2", Status = true });
        rename.Status.Should().BeTrue(rename.Message);
    }
}
