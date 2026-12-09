using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (g) THÊM / SỬA / XOÁ cơ bản (R-02-16-1/17/18; A-67): <c>HotelId</c> do repository gán từ vai trò (KHÔNG từ lệnh), điền người tạo / sửa, nhật ký MỘT dòng mỗi trường (Thêm 3 dòng, Sửa chỉ trường đổi, Xoá 1 dòng) cùng giao dịch,
/// <c>HotelId</c> không đổi sau Sửa, đơn vị chưa gán khách sạn ⇒ chặn (fail-closed), Xoá thật không để lại hàng. Module KHÔNG ghi sổ kho / kiểm kê / chuyển kho / dòng giao dịch (R-02-16-15).
/// </summary>
public sealed class WarehouseCrudTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thêm: HotelId = khách sạn của vai trò, IsActive mặc định bật, người tạo = người đăng nhập, Mã / Tên cắt khoảng trắng, ba dòng nhật ký «trường: (trống) → giá trị»; DTO không có HotelId.</summary>
    [Fact]
    public async Task Them_GanHotelIdTuVaiTro_DienNguoiTao_BaDongNhatKy()
    {
        var created = await _rig.Request(WarehouseServiceRig.Dept2).Service.Create(WarehouseServiceRig.NewWarehouse("  KHO-BAR ", " Kho quầy bar "));

        created.Status.Should().BeTrue();
        (created.Data!.Code, created.Data.Name, created.Data.IsActive).Should().Be(("KHO-BAR", "Kho quầy bar", true));
        created.Data.CreatedUser.Should().Be(WarehouseServiceRig.ActorId);
        typeof(App.Modules.PMS.Application.DTO.WarehouseDTO).GetProperty("HotelId").Should().BeNull("HotelId KHÔNG vào DTO (decisions.md #17)");
        _rig.Rows("SELECT HotelId, Code, Name, IsActive, CreatedUser FROM \"Warehouse\"").Should().Equal($"2|KHO-BAR|Kho quầy bar|1|{WarehouseServiceRig.ActorId}");
        _rig.Rows("SELECT Action FROM \"Log\" ORDER BY Id").Should().Equal("Mã: (trống) → 'KHO-BAR'", "Tên: (trống) → 'Kho quầy bar'", "Trạng thái: (trống) → Sử dụng");
        _rig.Rows("SELECT DISTINCT ObjectId FROM \"Log\"").Should().Equal([created.Data.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)], "nhật ký ghi theo Id của CHÍNH bản ghi (R69)");
    }

    /// <summary>Sửa: ghi người sửa / ngày sửa, HotelId KHÔNG đổi, chỉ trường đổi có dòng nhật ký «cũ → mới»; không trường nào đổi ⇒ không ghi gì.</summary>
    [Fact]
    public async Task Sua_DienNguoiSua_HotelIdKhongDoi_NhatKyChiTruongDoi()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        _rig.Execute("DELETE FROM \"Log\"");

        // Mã KHÔNG đổi được sau khi tạo (R-02-16-9): chỉ Tên + Trạng thái đổi, Mã giữ nguyên.
        var edited = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(_rig.EditOf(id, "KHO-BAR", "Kho quầy bar 2", isActive: false));

        edited.Status.Should().BeTrue();
        edited.Data!.UpdatedUser.Should().Be(WarehouseServiceRig.ActorId);
        _rig.Rows($"SELECT HotelId, Code, Name, IsActive, UpdatedUser FROM \"Warehouse\" WHERE Id = {id}").Should().Equal($"1|KHO-BAR|Kho quầy bar 2|0|{WarehouseServiceRig.ActorId}");
        _rig.Rows("SELECT Action FROM \"Log\" ORDER BY Id").Should().Equal("Tên: 'Kho quầy bar' → 'Kho quầy bar 2'", "Trạng thái: Sử dụng → Ngừng sử dụng");

        _rig.Execute("DELETE FROM \"Log\"");
        var unchanged = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(_rig.EditOf(id, "KHO-BAR", "Kho quầy bar 2", isActive: false));
        unchanged.Status.Should().BeTrue("không trường nào đổi ⇒ trả bản ghi hiện có");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "không đổi ⇒ không nhật ký");
    }

    /// <summary>Xoá thật: bản ghi biến mất, MỘT dòng nhật ký, Id không còn ⇒ «Dữ liệu không tồn tại» ở Sửa / Xoá / GetById (không phải lỗi 403); đơn vị CHƯA ánh xạ khách sạn ⇒ chặn mọi thao tác (fail-closed), không ghi.</summary>
    [Fact]
    public async Task Xoa_That_IdKhongConLaNotFound_DonViChuaGanKhachSan_FailClosed()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");

        var removed = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(id);
        removed.Status.Should().BeTrue();
        removed.Data!.Code.Should().Be("KHO-BAR");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(0, "xoá THẬT, không xoá mềm");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa kho:%'").Should().Be(1);

        var again = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(id);
        again.Message.Should().Be(ResponseMessages.NotFound);
        var edit = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(_rig.EditOf(id, "KHO-BAR", "Kho quầy bar"));
        edit.Message.Should().Be(ResponseMessages.NotFound);
        var get = await _rig.Request(WarehouseServiceRig.Dept1).Service.GetById(id);
        get.Message.Should().Be(ResponseMessages.NotFound);

        var unassigned = _rig.Request(99);   // đơn vị chưa ánh xạ khách sạn ⇒ ngữ cảnh rỗng
        var blocked = await unassigned.Service.Create(WarehouseServiceRig.NewWarehouse("KHO-X"));
        blocked.Status.Should().BeFalse();
        unassigned.Hotel.Violation.Should().NotBeNull("ngữ cảnh khách sạn rỗng ⇒ fail-closed (HotelContextRequiredException → 400)");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(0);
    }
}
