using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Đợt sửa A-140 cho hình thức thanh toán (bảng <c>Payment</c>): (C5) nội dung nhật ký Sửa — MỘT dòng «trường: cũ → mới» cho MỖI trường đổi, không đổi gì ⇒ không dòng nào (A-67; bỏ vòng ghi nhật ký ⇒ đỏ);
/// (C2) mốc <c>ExpectedUpdatedDate</c> lệch ⇒ ERR-STATE, không ghi; ghi chen giữa lúc nạp và lúc lưu bị concurrency token chặn; (C3) đếm <c>Reservation</c> của Xoá đơn / Xoá hàng loạt TRONG giao dịch ghi Serializable (lessons #26).
/// </summary>
public sealed class PaymentMethodWriteTests : IDisposable
{
    private const int Dept1 = PaymentMethodServiceRig.Dept1;
    private readonly PaymentMethodServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private List<string> Logs() => _rig.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    private EditPaymentCommand Edit(int id, string code, string name, bool status = true, DateTime? stamp = null)
        => new() { Id = id, Code = code, Name = name, Status = status, ExpectedUpdatedDate = stamp ?? _rig.Stamp(id) };

    /// <summary>Đổi Mã bị chặn CODE_IMMUTABLE (R-01-07-6) và không ghi; đổi Tên ⇒ MỘT dòng nhật ký «cũ → mới»; đổi Trạng thái ⇒ một dòng chữ «Sử dụng → Ngừng sử dụng»; gửi lại y nguyên ⇒ 0 dòng, không ghi.</summary>
    [Fact]
    public async Task Sua_DoiMaBiKhoa_DoiTenMotDongNhatKy_KhongDoi_KhongDong()
    {
        var id = await _rig.CreateAsync(Dept1, "TIEN_MAT", "Phong");
        var before = Logs().Count;

        var codeChange = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT2", "Phong moi"));
        (codeChange.Status, codeChange.Field, codeChange.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        Logs().Count.Should().Be(before, "bị chặn ⇒ không ghi nhật ký");

        var two = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Phong moi"));
        two.Status.Should().BeTrue(two.Message);
        Logs().Skip(before).Should().Equal("Tên: 'Phong' → 'Phong moi'");

        before = Logs().Count;
        var same = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Phong moi"));
        same.Status.Should().BeTrue();
        Logs().Count.Should().Be(before, "không trường nào đổi ⇒ không dòng nhật ký");

        var stop = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Phong moi", status: false));
        stop.Status.Should().BeTrue();
        Logs().Skip(before).Should().Equal("Trạng thái: Sử dụng → Ngừng sử dụng");
    }

    /// <summary>Mốc cũ (người khác đã Sửa / bật-tắt hàng loạt) ⇒ ERR-STATE, không ghi, không nhật ký; mốc của bản vừa lưu («Lưu» giữ hộp) dùng tiếp được; thiếu mốc ⇒ từ chối.</summary>
    [Fact]
    public async Task Sua_MocCu_ERR_STATE_MocMoi_DuocNhan_ThieuMoc_TuChoi()
    {
        var id = await _rig.CreateAsync(Dept1, "TIEN_MAT", "Phong");
        var opened = _rig.Stamp(id);
        var first = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Ban cua B", stamp: opened));
        first.Status.Should().BeTrue(first.Message);
        var logs = Logs().Count;

        var stale = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Ban cua A", stamp: opened));
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name FROM \"Payment\" WHERE Id = {id}").Should().Equal("Ban cua B");
        Logs().Count.Should().Be(logs);

        var again = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Ban cua B 2", stamp: first.Data!.UpdatedDate));
        again.Status.Should().BeTrue(again.Message);

        var beforeBatch = _rig.Stamp(id);
        (await _rig.Request(Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Status.Should().BeTrue();
        var afterBatch = await _rig.Request(Dept1).Service.Edit(Edit(id, "TIEN_MAT", "Ban cua B 2", status: true, stamp: beforeBatch));
        (afterBatch.Status, afterBatch.Field).Should().Be((false, CatalogEditStamp.Field), "tắt hàng loạt đổi mốc ⇒ hộp mở từ trước không lặng lẽ bật lại");

        var missing = await _rig.Request(Dept1).Service.Edit(new EditPaymentCommand { Id = id, Code = "TIEN_MAT", Name = "X", Status = true });
        (missing.Status, missing.Message, missing.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));
    }

    /// <summary>Ghi CHEN giữa lúc dịch vụ nạp và lúc lưu (context đã theo dõi bản mốc cũ) ⇒ UPDATE chạm 0 dòng ⇒ ERR-STATE, hàng giữ bản của người khác (concurrency token <c>UpdatedDate</c>).</summary>
    [Fact]
    public async Task Sua_GhiChenGiuaNapVaLuu_ERR_STATE()
    {
        var id = await _rig.CreateAsync(Dept1, "TIEN_MAT", "Phong");
        var opened = _rig.Stamp(id);
        var request = _rig.Request(Dept1);
        await request.Repository.GetByIdAsync(id, asNoTracking: false);
        Execute($"UPDATE \"Payment\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var result = await request.Service.Edit(Edit(id, "TIEN_MAT", "Cua toi", stamp: opened));

        (result.Status, result.Message, result.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Rows($"SELECT Name FROM \"Payment\" WHERE Id = {id}").Should().Equal("Nguoi khac");
    }

    /// <summary>Xoá đơn và Xoá hàng loạt: đếm <c>Reservation</c> TRONG giao dịch ghi Serializable (A-140 C3); lượt bị chặn không xoá, dòng tự do của lô vẫn xoá.</summary>
    [Fact]
    public async Task Xoa_DemThamChieu_TrongGiaoDichSerializable()
    {
        var referenced = await _rig.CreateAsync(Dept1, "TIEN_MAT", "Phong");
        var free = await _rig.CreateAsync(Dept1, "CHUYEN_KHOAN", "Thai do");
        var free2 = await _rig.CreateAsync(Dept1, "THE", "Ve sinh");
        _rig.SeedReservation(1, referenced);

        var blocked = await _rig.Request(Dept1).Service.Delete(referenced);
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.References.Reads.Last().Should().Be(((IsolationLevel?)IsolationLevel.Serializable, true), "xoá đơn: đếm lại TRONG giao dịch Serializable");

        _rig.References.Reads.Clear();
        var batch = await _rig.Request(Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [referenced, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == referenced && f.Code == "IN_USE");
        _rig.References.Reads.Should().Equal([((IsolationLevel?)IsolationLevel.Serializable, true)], "xoá hàng loạt: MỘT lần đếm gom, TRONG giao dịch Serializable của lô (ValidateInTransaction)");

        (await _rig.Request(Dept1).Service.Delete(free2)).Status.Should().BeTrue();
        _rig.Rows("SELECT Code FROM \"Payment\" ORDER BY Id").Should().Equal("TIEN_MAT");
    }

    private void Execute(string sql)
    {
        using var command = _rig.Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
