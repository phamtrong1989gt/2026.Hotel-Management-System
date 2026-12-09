using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using App.Tests.PMS.Modules.Complaint;
using App.Tests.PMS.Modules.Zone;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.BookingStatus.BookingStatusServiceRig;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục 2026-12-03, Lô 1) cho nguồn đặt phòng: (1) «Lưu» giữ hộp ⇒ lần lưu sau dùng mốc của phản hồi Edit và vẫn qua (khoá lạc quan không tự chặn chính mình);
/// (2) Xoá đơn bị chọn làm nạn nhân deadlock 1205 TRONG giao dịch SERIALIZABLE ⇒ «ghi cùng lúc», không xoá, không nhật ký; (3) trùng Mã khi tranh chấp ⇒ phong bì mang khoá trường <c>Code</c>.
/// </summary>
public sealed class BookingStatusA145Tests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditBookingStatusCommand Command(int id, string code, string name, DateTime? stamp = null)
        => new() { Id = id, Code = code, Name = name, Status = true, ExpectedUpdatedDate = stamp ?? _rig.StampOf(id) };

    [Fact]
    public async Task Sua_LuuGiuHop_DungMocTraVe_LanHaiVanQua_MocCuBiTuChoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var opened = _rig.StampOf(id);
        var first = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Lan mot", opened));
        first.Status.Should().BeTrue(first.Message);
        first.Data!.UpdatedDate.Should().Be(_rig.StampOf(id), "phản hồi Edit mang ĐÚNG mốc vừa lưu (hộp giữ để lưu tiếp)");

        var second = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Lan hai", first.Data.UpdatedDate!.Value));
        second.Status.Should().BeTrue(second.Message);

        var stale = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Lan ba", opened));
        (stale.Status, stale.Field).Should().Be((false, CatalogEditStamp.Field), "mốc lúc mở hộp (trước lần lưu đầu) đã cũ");
        _rig.Rows($"SELECT Name FROM \"BookingStatus\" WHERE Id = {id}").Should().Equal("Lan hai");
    }

    [Fact]
    public async Task XoaDon_Deadlock1205TrongGiaoDich_ConcurrentWrite_KhongXoa_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var logs = _rig.LogsOf(id).Count;
        var levels = new List<IsolationLevel>();
        var request = _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels, () => throw new FakeDeadlockException()));

        var response = await request.Service.Delete(id);

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        levels.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT COUNT(*) FROM \"BookingStatus\" WHERE Id = {id}").Should().Equal("1");
        _rig.LogsOf(id).Should().HaveCount(logs);
    }

    [Fact]
    public async Task Them_TrungMaKhiTranhChap_ChiMucChan_TraFieldCode()
    {
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.CreateAsync(Rig.Dept1, "OTA", "Nguon khac").GetAwaiter().GetResult();

        var response = await request.Service.Create(new CreateBookingStatusCommand { Code = "OTA", Name = "Booking OTA", Status = true });

        (response.Status, response.Message, response.Field).Should().Be((false, "Mã nguồn đặt phòng 'OTA' đã tồn tại", "Code"));
        _rig.Rows("SELECT Name FROM \"BookingStatus\" ORDER BY Id").Should().Equal("Nguon khac");
    }
}
