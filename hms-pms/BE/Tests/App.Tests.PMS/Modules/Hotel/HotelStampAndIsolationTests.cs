using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Review danh mục đợt 2 (2026-12-03, A-142, Hotel decisions #17 · #18): khoá lạc quan của lệnh Sửa khách sạn (PUT toàn phần — thiếu / lệch <c>ExpectedUpdatedDate</c> ⇒ ERR-STATE, KHÔNG ghi;
/// mốc mới LUÔN tăng kể cả khi mốc đang lưu ở tương lai; ghi chen sau bước so mốc ⇒ concurrency token ⇒ ERR-STATE), ChannelSync cũng đẩy mốc, Ngừng sử dụng KHÔNG chạy Serializable (đếm DC-12 ngoài giao dịch)
/// nhưng nạn nhân deadlock 1205 — ở giao dịch ghi lẫn ở phép đếm — ⇒ <c>ConcurrentWrite</c>, không ghi Error.
/// </summary>
public sealed class HotelStampAndIsolationTests : IDisposable
{
    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private string Name() => _rig.Rows("SELECT Name FROM Hotel").Single();

    /// <summary>Hàm làm gì: bỏ mọi thực thể đang theo dõi của DbContext dùng chung — mỗi request thật có DbContext riêng; ở giàn thử, SQL thô / lượt hỏng để lại bản sao cũ trong bộ theo dõi.</summary>
    private void NewRequest() => _rig.Db.ChangeTracker.Clear();

    private bool NoErrorLogged() => _rig.ServiceLog.Entries.All(e => e.Level < LogLevel.Error);

    [Fact]
    public async Task Sua_ThieuHoacLechMoc_ERR_STATE_KhongGhi_MocCuDungMotLan()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;
        var opened = _rig.Stamp(id)!.Value;

        var missing = HotelServiceRig.UnchangedEdit(id, name: "Doi ten");
        var stale = HotelServiceRig.UnchangedEdit(id, name: "Doi ten");
        stale.ExpectedUpdatedDate = opened.AddSeconds(-1);
        var noStamp = await _rig.Service.Edit(missing);
        var staleReply = await _rig.Service.Edit(stale);

        (noStamp.Status, noStamp.Message, noStamp.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));
        (staleReply.Status, staleReply.Message, staleReply.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        Name().Should().Be("Khach san 01", "thiếu / lệch mốc ⇒ KHÔNG ghi");
        _rig.LogActions().Count.Should().Be(logsBefore);

        var first = HotelServiceRig.UnchangedEdit(id, name: "Doi ten");
        first.ExpectedUpdatedDate = opened;
        (await _rig.Service.Edit(first)).Status.Should().BeTrue(_rig.Errors);
        var second = HotelServiceRig.UnchangedEdit(id, name: "Doi ten lan hai");
        second.ExpectedUpdatedDate = opened;   // hộp thứ hai mở cùng lúc, mốc cũ
        var overwrite = await _rig.Service.Edit(second);

        overwrite.Message.Should().Be(CatalogEditStamp.StateChangedMessage, "hộp mở trước không được đè lượt Sửa vừa lưu");
        Name().Should().Be("Doi ten");
        _rig.Stamp(id).Should().BeAfter(opened);
    }

    [Fact]
    public async Task Moc_LuonTang_KhiMocDangLuuOTuongLai_SuaVaChannelSync()
    {
        var id = await _rig.CreateAsync();
        var future = new DateTime(2999, 1, 1);
        _rig.Execute("UPDATE Hotel SET UpdatedDate = '2999-01-01 00:00:00'");
        NewRequest();

        var edit = HotelServiceRig.UnchangedEdit(id, name: "Doi ten");
        edit.ExpectedUpdatedDate = future;
        (await _rig.Service.Edit(edit)).Status.Should().BeTrue(_rig.Errors);
        _rig.Stamp(id).Should().Be(future.AddTicks(1), "đồng hồ lùi / mốc ở tương lai ⇒ mốc cũ + 1 tick, KHÔNG đứng yên (CatalogEditStamp.Next)");

        (await _rig.ChannelSyncAsync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật" })).Status.Should().BeTrue(_rig.Errors);
        _rig.Stamp(id).Should().Be(future.AddTicks(2), "ChannelSync cũng đẩy mốc ⇒ hộp Sửa đang mở với mốc cũ nhận ERR-STATE");
    }

    [Fact]
    public void UpdatedDate_LaConcurrencyToken()
        => _rig.Db.Model.FindEntityType(typeof(HotelEntity))!.FindProperty(nameof(HotelEntity.UpdatedDate))!.IsConcurrencyToken.Should().BeTrue();

    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_ChoSuaVaChannelSync_KhongLoiHeThong()
    {
        var id = await _rig.CreateAsync();
        void WriteInBetween() => _rig.Execute("UPDATE Hotel SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00'");

        _rig.ServiceUser.OnUserIdRead = WriteInBetween;   // lần đầu dịch vụ đọc UserId = sau bước so mốc, trước SaveChanges
        var edit = await _rig.EditAsync(HotelServiceRig.UnchangedEdit(id, name: "Cua toi"));

        (edit.Status, edit.Message, edit.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), _rig.Errors);
        Name().Should().Be("Nguoi khac", "UPDATE … WHERE UpdatedDate = mốc đã nạp chạm 0 dòng ⇒ không đè");
        NewRequest();

        _rig.ServiceUser.OnUserIdRead = () => _rig.Execute("UPDATE Hotel SET UpdatedDate = '2031-01-01 00:00:00'");
        var sync = await _rig.ChannelSyncAsync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật" });

        (sync.Status, sync.Message, sync.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field),
            "khách sạn không bị xoá ⇒ 0 dòng nghĩa là «đã đổi», không phải «không tồn tại»; kèm Field để giao diện nạp lại (A-143)");
        _rig.Rows("SELECT IFNULL(ChannelSyncEnabled, 0) FROM Hotel").Single().Should().Be("0");
        NoErrorLogged().Should().BeTrue(_rig.Errors);
    }

    [Fact]
    public async Task ChannelSync_ThieuHoacLechMoc_ERR_STATE_KemField_KhongGhi_KeCaNoChange()
    {
        var id = await _rig.CreateAsync();
        var opened = _rig.Stamp(id)!.Value;   // hộp Sửa mở lúc này
        var logsBefore = _rig.LogActions().Count;

        var missing = await _rig.Service.ChannelSync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật" });
        (missing.Status, missing.Message, missing.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        // Người khác Sửa khách sạn sau lúc hộp mở ⇒ mốc của hộp đã cũ.
        (await _rig.EditAsync(HotelServiceRig.UnchangedEdit(id, name: "Nguoi khac sua"))).Status.Should().BeTrue(_rig.Errors);
        NewRequest();
        var logsAfterEdit = _rig.LogActions().Count;

        var stale = await _rig.Service.ChannelSync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật", ExpectedUpdatedDate = opened });
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), "mốc lệch ⇒ ERR-STATE kèm Field ⇒ giao diện nạp lại, không ghi");
        var staleNoChange = await _rig.Service.ChannelSync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = false, ChannelSyncReason = "tắt", ExpectedUpdatedDate = opened });
        staleNoChange.Field.Should().Be(CatalogEditStamp.Field, "giá trị bằng hiện có vẫn phải so mốc trước — bản hộp đang hiện đã cũ");

        _rig.Rows("SELECT IFNULL(ChannelSyncEnabled, 0) FROM Hotel").Single().Should().Be("0", "không ghi");
        _rig.LogActions().Count.Should().Be(logsAfterEdit, "không nhật ký");
        logsAfterEdit.Should().BeGreaterThan(logsBefore);

        // Mốc HIỆN TẠI ⇒ ghi; mốc trả về là mốc mới, Sửa với mốc cũ sau đó ⇒ ERR-STATE (không vượt khoá lạc quan).
        var current = _rig.Stamp(id)!.Value;
        var ok = await _rig.Service.ChannelSync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật", ExpectedUpdatedDate = current });
        ok.Status.Should().BeTrue(_rig.Errors);
        NewRequest();
        var oldStampEdit = HotelServiceRig.UnchangedEdit(id, name: "Form cu");
        oldStampEdit.ExpectedUpdatedDate = current;
        (await _rig.Service.Edit(oldStampEdit)).Field.Should().Be(CatalogEditStamp.Field, "form giữ mốc trước ChannelSync ⇒ ERR-STATE, không đè");
        Name().Should().Be("Nguoi khac sua");
    }

    [Fact]
    public async Task Deadlock_GiaoDichGhiVaPhepDemDC12_ConcurrentWrite_KhongGhiError()
    {
        var id = await _rig.CreateAsync();

        _rig.ServiceUser.OnUserIdRead = () => throw SqlExceptionFactory.Create(1205);
        var write = await _rig.EditAsync(HotelServiceRig.UnchangedEdit(id, name: "Doi ten"));
        NewRequest();

        var deactivate = HotelServiceRig.UnchangedEdit(id);
        deactivate.Status = false;
        _rig.References.Fail = new HotelReferenceCountException(id, SqlExceptionFactory.Create(1205));   // bộ đếm thật bọc mọi lỗi trong HotelReferenceCountException
        var count = await _rig.EditAsync(deactivate);

        write.Message.Should().Be(ResponseMessages.ConcurrentWrite);
        count.Message.Should().Be(ResponseMessages.ConcurrentWrite, "bế tắc lúc đếm DC-12 cũng là «thử lại», không phải «không đếm được»");
        (Name(), _rig.Rows("SELECT Status FROM Hotel").Single()).Should().Be(("Khach san 01", "1"));
        NoErrorLogged().Should().BeTrue(_rig.Errors);
    }

    [Fact]
    public async Task NgungSuDung_GiaoDichMacDinh_KhongSerializable_DemDC12NgoaiGiaoDich()
    {
        var id = await _rig.CreateAsync();
        var deactivate = HotelServiceRig.UnchangedEdit(id);
        deactivate.Status = false;
        deactivate.ConfirmDeactivate = true;
        _rig.Isolations.Clear();

        (await _rig.EditAsync(deactivate)).Status.Should().BeTrue(_rig.Errors);

        _rig.Isolations.Should().ContainSingle().Which.Should().NotBe(IsolationLevel.Serializable, "dev chốt 2026-12-03 (decisions #17): KHÔNG khoá khoảng 75 bảng DC-12");
        _rig.References.Calls.Should().Be(1);
    }
}
