using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using App.Tests.PMS.Modules.Complaint;
using App.Tests.PMS.Modules.Zone;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.MeasureUnit.MeasureUnitServiceRig;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục 2026-12-03, Lô 1) cho đơn vị tính: (1) đổi tên CHƯA xác nhận đếm lại tham chiếu trong giao dịch SERIALIZABLE (PRD 9.12, lessons #26) — sản phẩm gắn đơn vị chen vào
/// ngay trước giao dịch vẫn bị đếm ⇒ từ chối, không ghi; không đổi tên ⇒ giữ mức mặc định; (2) bế tắc 1205 ở Sửa (đổi tên) và Xoá ⇒ «ghi cùng lúc», không ghi, không nhật ký;
/// (3) trùng Tên khi tranh chấp ⇒ phong bì mang khoá trường <c>Name</c>.
/// </summary>
public sealed class MeasureUnitA145Tests : IDisposable
{
    private const string RenameUnconfirmed = "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên";

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditUnitCommand Command(int id, string code, string name, bool confirm = false)
        => new() { Id = id, Code = code, Name = name, Status = true, ConfirmUnitRename = confirm, ExpectedUpdatedDate = _rig.StampOf(id) };

    [Fact]
    public async Task DoiTenChuaXacNhan_DemTrongGiaoDichSerializable_SanPhamChenVao_TuChoi_KhongGhi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var logs = _rig.LogsOf(id).Count;
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.SeedProduct(1, "SP01", id);   // sản phẩm gắn đơn vị chen vào SAU khi giao diện đếm 0 (không hỏi M5)

        var response = await request.Service.Edit(Command(id, "LON", "Lon to"));

        (response.Status, response.Message).Should().Be((false, RenameUnconfirmed));
        probe.Requested.Should().Equal([IsolationLevel.Serializable], "đổi tên có đếm ⇒ đếm + ghi trong MỘT giao dịch SERIALIZABLE (A-145)");
        _rig.Rows($"SELECT Name FROM \"Unit\" WHERE Id = {id}").Should().Equal("Lon");
        _rig.LogsOf(id).Should().HaveCount(logs);
    }

    [Fact]
    public async Task KhongDoiTen_HoacDaXacNhan_GiuMucMacDinh()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var levels = new List<IsolationLevel>();
        (await _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels)).Service.Edit(Command(id, "LON-2", "Lon"))).Status.Should().BeTrue();
        (await _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels)).Service.Edit(Command(id, "LON-2", "Lon moi", confirm: true))).Status.Should().BeTrue();

        levels.Should().Equal([IsolationLevel.RepeatableRead, IsolationLevel.RepeatableRead], "không đếm tham chiếu ⇒ không cần khoá khoảng");
    }

    [Fact]
    public async Task DoiTen_Deadlock1205_ConcurrentWrite_KhongGhi_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var logs = _rig.LogsOf(id).Count;
        var levels = new List<IsolationLevel>();
        var request = _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels, () => throw new FakeDeadlockException()));

        var response = await request.Service.Edit(Command(id, "LON", "Lon to"));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        levels.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT Name FROM \"Unit\" WHERE Id = {id}").Should().Equal("Lon");
        _rig.LogsOf(id).Should().HaveCount(logs);
    }

    [Fact]
    public async Task XoaDon_Deadlock1205TrongGiaoDich_ConcurrentWrite_KhongXoa()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var logs = _rig.LogsOf(id).Count;
        var levels = new List<IsolationLevel>();
        var request = _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels, () => throw new FakeDeadlockException()));

        var response = await request.Service.Delete(id);

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        levels.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT COUNT(*) FROM \"Unit\" WHERE Id = {id}").Should().Equal("1");
        _rig.LogsOf(id).Should().HaveCount(logs);
    }

    [Fact]
    public async Task Them_TrungTenKhiTranhChap_ChiMucChan_TraFieldName()
    {
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.CreateAsync(Rig.Dept1, "LON-B", "Lon").GetAwaiter().GetResult();

        var response = await request.Service.Create(new CreateUnitCommand { Code = "LON", Name = "Lon" });

        (response.Status, response.Message, response.Field).Should().Be((false, "Tên đơn vị tính 'Lon' đã tồn tại", "Name"));
    }
}
