namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (b) TRÙNG MÃ / TÊN THEO KHÁCH SẠN (R-02-16-3/4; A-60): duy nhất theo cặp <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> — cùng mã / tên ở HAI khách sạn được; cùng khách sạn bị chặn dưới ĐÚNG ô (khoá trường <c>Code</c> / <c>Name</c>), không phân biệt hoa thường,
/// tính cả kho Ngừng sử dụng; của kho đã XOÁ THẬT thì dùng lại được; Sửa loại trừ chính bản ghi. Câu báo là câu của <c>DuplicateValidator</c> lõi («Mã kho 'X' đã tồn tại») — decisions.md #16. <c>DuplicateValidator</c> chạy trên repository có phạm vi nên so trong khách sạn của vai trò.
/// </summary>
public sealed class WarehouseDuplicateByHotelTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Cùng Mã + Tên ở khách sạn 2 được; ở khách sạn 1 trùng Mã / Tên (khác hoa thường, kể cả kho Ngừng sử dụng) bị chặn đúng ô với câu của lõi; xoá thật rồi dùng lại được; Sửa không tự trùng với chính mình nhưng trùng bản ghi khác thì bị chặn.</summary>
    [Fact]
    public async Task TrungMaTen_TheoKhachSan_CungMaOHaiKhachSanDuoc_CungKhachSanBiChan_TinhCaKhoNgungSuDung()
    {
        var first = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO01", "Kho A");
        await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept2, "KHO01", "Kho A");   // khách sạn KHÁC dùng lại cùng Mã / Tên ⇒ được
        _rig.Rows("SELECT HotelId FROM \"Warehouse\" WHERE Code = 'KHO01' ORDER BY HotelId").Should().Equal("1", "2");

        var sameCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("kho01", "Kho khac"));
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Be("Mã kho 'kho01' đã tồn tại");

        var sameName = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("KHO99", "  KHO a  "));   // khác hoa thường + khoảng trắng đầu / cuối đã cắt
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        sameName.Message.Should().Be("Tên kho 'KHO a' đã tồn tại");

        var stop = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(first, "KHO01", "Kho A", isActive: false));
        stop.Status.Should().BeTrue("chưa có dịch vụ / giao dịch tham chiếu ⇒ ngừng sử dụng được");
        var stillHeld = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("KHO01", "Kho moi"));
        stillHeld.Status.Should().BeFalse("kho chỉ Ngừng sử dụng vẫn giữ chỗ Mã / Tên (R-02-16-3)");
        stillHeld.Field.Should().Be("Code");

        var other = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO02", "Kho B");
        var takeCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(other, "kho01", "Kho B"));
        takeCode.Status.Should().BeFalse("Sửa sang Mã của kho khác ⇒ trùng");
        takeCode.Field.Should().Be("Code");
        var takeName = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(other, "KHO02", "kho a"));
        takeName.Status.Should().BeFalse("Sửa sang Tên của kho khác ⇒ trùng");
        takeName.Field.Should().Be("Name");
        var keepSelf = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(other, "KHO02", "Kho B moi"));
        keepSelf.Status.Should().BeTrue("kiểm trùng LOẠI TRỪ chính bản ghi đang sửa");

        var removed = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(first);
        removed.Status.Should().BeTrue();
        var reuse = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("KHO01", "Kho A"));
        reuse.Status.Should().BeTrue("Mã / Tên của kho đã xoá THẬT dùng lại được (R-02-16-4)");
        _rig.Rows("SELECT HotelId, Code FROM \"Warehouse\" ORDER BY HotelId, Code").Should().Equal("1|KHO01", "1|KHO02", "2|KHO01");
    }

    /// <summary>Định dạng ở máy chủ (R-02-16-2): Mã / Tên trống hoặc vượt độ dài (50 / 200, đếm SAU khi cắt khoảng trắng) bị từ chối dưới đúng ô cả khi gọi thẳng dịch vụ; biên 50 / 200 hợp lệ; Sửa kiểm NOT_FOUND TRƯỚC định dạng.</summary>
    [Fact]
    public async Task DinhDang_MaTenTrongVaQuaDai_TuChoiDuoiDungO_BienHopLe_SuaKiemNotFoundTruoc()
    {
        var blankCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(new() { Code = "   ", Name = "Kho A" });
        (blankCode.Field, blankCode.Message).Should().Be(("Code", "Mã không được để trống"));
        var blankName = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(new() { Code = "KHO01", Name = "" });
        (blankName.Field, blankName.Message).Should().Be(("Name", "Tên không được để trống"));
        var longCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(new() { Code = new string('K', 51), Name = "Kho A" });
        (longCode.Field, longCode.Message).Should().Be(("Code", "Mã tối đa 50 ký tự"));
        var longName = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(new() { Code = "KHO01", Name = new string('T', 201) });
        (longName.Field, longName.Message).Should().Be(("Name", "Tên tối đa 200 ký tự"));
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(0, "mọi lượt bị từ chối ⇒ không ghi");

        var edge = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(new() { Code = " " + new string('K', 50) + " ", Name = " " + new string('T', 200) + " " });
        edge.Status.Should().BeTrue("độ dài tính SAU khi cắt khoảng trắng ⇒ 50 / 200 vừa đủ");
        edge.Data!.Code.Should().HaveLength(50);
        edge.Data.Name.Should().HaveLength(200);

        var missing = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(new() { Id = 9999, Code = "", Name = "", IsActive = null });
        missing.Message.Should().Be(PTCore.Domain.Core.ResponseMessages.NotFound, "NOT_FOUND đứng TRƯỚC kiểm định dạng (PRD §5.5 bước 1)");
        var noActive = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(new() { Id = edge.Data.Id, Code = edge.Data.Code, Name = edge.Data.Name, IsActive = null });
        (noActive.Field, noActive.Message).Should().Be(("IsActive", "Trạng thái không được để trống"), "đường gọi thẳng dịch vụ (không qua [Required] của MVC) cũng bị chặn");
    }
}
