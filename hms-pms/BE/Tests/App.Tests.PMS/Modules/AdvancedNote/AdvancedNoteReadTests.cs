using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Phần ĐỌC của ghi chú nâng cao (PRD 5.1, 5.2, 5.7, 5.8, 9.13, 9.17): SearchPaged kẹp cỡ trang (mặc định 50, tối đa 100) + sắp Id giảm dần, lọc Loại chọn nhiều KỂ CẢ «Chưa phân loại» (<c>Type IS NULL</c>), Count (hàng chip) dùng CHUNG bộ lọc,
/// CountReferences / CountReferencesBatch (chỉ dòng đang Sử dụng có số đếm &gt; 0, MỘT truy vấn gom, kẹp trần lô).
/// </summary>
public sealed class AdvancedNoteReadTests : IDisposable
{
    private readonly AdvancedNoteServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedMany(int count)
    {
        // Nạp nhanh bằng MỘT câu SQL thô nhiều dòng (không qua dịch vụ để khỏi tốn giao dịch + nhật ký mỗi dòng).
        var values = string.Join(",", Enumerable.Range(1, count).Select(i => $"(1, 'GN{i:D3}', 'Ghi chu {i:D3}', NULL, 1, '2026-01-01 00:00:00', 0)"));
        _rig.Execute($"INSERT INTO \"AdvancedNote\" (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser) VALUES {values}");
    }

    /// <summary>Cỡ trang: không gửi (0) ⇒ 50; gửi 500 ⇒ cắt về 100; gửi 20 ⇒ 20; thứ tự mặc định Id GIẢM dần; cột sắp lạ rơi về mặc định (không lỗi); sắp theo Code tăng dần chạy được.</summary>
    [Fact]
    public async Task SearchPaged_KepCoTrang_MacDinh50_Toi100_SapIdGiamDan()
    {
        SeedMany(120);

        var def = await _rig.Request().Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1, PageSize = 0 });
        def.Data!.Count.Should().Be(50, "không gửi cỡ trang ⇒ mặc định 50 (R-01-05-18)");
        def.Total.Should().Be(120);
        def.Data.Select(x => x.Id).Should().BeInDescendingOrder("mặc định Id giảm dần");

        var big = await _rig.Request().Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1, PageSize = 500 });
        big.Data!.Count.Should().Be(100, "vượt 100 ⇒ cắt về 100");

        var small = await _rig.Request().Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 2, PageSize = 20 });
        small.Data!.Count.Should().Be(20);

        var weird = await _rig.Request().Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1, PageSize = 5, SortBy = "NotAColumn", SortType = "asc" });
        weird.Status.Should().BeTrue("cột sắp lạ ⇒ rơi về mặc định, không báo lỗi");
        weird.Data!.Select(x => x.Id).Should().BeInDescendingOrder();

        var byCode = await _rig.Request().Service.SearchPagedAsync(new AdvancedNoteSearchPagedCommand { PageIndex = 1, PageSize = 3, SortBy = "Code", SortType = "asc" });
        byCode.Data!.Select(x => x.Code).Should().Equal("GN001", "GN002", "GN003");
    }

    /// <summary>Lọc Loại chọn nhiều: danh sách ⇒ <c>Type IN (…)</c>; chỉ «Chưa phân loại» ⇒ <c>Type IS NULL</c>; cả hai ⇒ OR; không chọn gì ⇒ tất cả; lọc Mã / Tên (chứa) AND với Loại; lọc Trạng thái.</summary>
    [Fact]
    public async Task SearchPaged_LocLoai_KeCaChuaPhanLoai_IsNull_VaKetHopMaTenTrangThai()
    {
        _rig.SeedNote("GN01", EAdvancedNoteType.GuestFacing);
        _rig.SeedNote("GN02", EAdvancedNoteType.InternalOnly);
        _rig.SeedNote("GN03", type: null);
        _rig.SeedNote("GN04", type: null, active: false);
        _rig.SeedNote("XX05", EAdvancedNoteType.GuestFacing, active: false);

        async Task<string[]> Codes(AdvancedNoteSearchPagedCommand command)
        {
            command.SortBy = "Code";
            command.SortType = "asc";
            var response = await _rig.Request().Service.SearchPagedAsync(command);
            response.Status.Should().BeTrue();
            return response.Data!.Select(x => x.Code).ToArray();
        }

        (await Codes(new())).Should().Equal("GN01", "GN02", "GN03", "GN04", "XX05");
        (await Codes(new() { Type = [EAdvancedNoteType.GuestFacing] })).Should().Equal("GN01", "XX05");
        (await Codes(new() { Type = [EAdvancedNoteType.GuestFacing, EAdvancedNoteType.InternalOnly] })).Should().Equal("GN01", "GN02", "XX05");
        (await Codes(new() { TypeUnclassified = true })).Should().Equal("GN03", "GN04");
        (await Codes(new() { Type = [EAdvancedNoteType.InternalOnly], TypeUnclassified = true })).Should().Equal("GN02", "GN03", "GN04");
        (await Codes(new() { TypeUnclassified = false })).Should().HaveCount(5, "false = không chọn «Chưa phân loại»");
        // Mã / Tên «chứa»: hoa thường do collation CSDL quyết (SQL Server không phân biệt, SQLite của test có phân biệt) nên test dùng ĐÚNG chữ hoa thường của dữ liệu.
        (await Codes(new() { Code = "GN", Type = [EAdvancedNoteType.GuestFacing] })).Should().Equal(["GN01"], "Mã chứa «GN» AND Loại");
        (await Codes(new() { Name = "chu GN02" })).Should().Equal("GN02");
        (await Codes(new() { TypeUnclassified = true, Status = true })).Should().Equal(["GN03"], "«Chưa phân loại» AND Sử dụng");
        (await Codes(new() { Status = false })).Should().Equal("GN04", "XX05");
    }

    /// <summary>Count (hàng chip): đếm theo cờ Status dùng CÙNG bộ lọc với SearchPaged (kể cả Loại + «Chưa phân loại»), BỎ QUA cột chip (<c>Status</c>) và phân trang; nhóm trống = 0; «Tất cả» = tổng hai nhóm.</summary>
    [Fact]
    public async Task Count_HangChip_BoQuaCotChip_DungChungBoLocVoiSearchPaged()
    {
        _rig.SeedNote("GN01", EAdvancedNoteType.GuestFacing);
        _rig.SeedNote("GN02", EAdvancedNoteType.InternalOnly, active: false);
        _rig.SeedNote("GN03", type: null);
        _rig.SeedNote("GN04", type: null, active: false);
        _rig.SeedNote("GN05", type: null, active: false);

        var all = await _rig.Request().Service.Count(new AdvancedNoteCountCommand { Status = true });   // Status của chính cột chip bị bỏ qua
        all.Data!.Select(c => c.Count).Should().Equal([5, 2, 3], "Tất cả · Sử dụng · Không sử dụng");

        var unclassified = await _rig.Request().Service.Count(new AdvancedNoteCountCommand { TypeUnclassified = true });
        unclassified.Data!.Select(c => c.Count).Should().Equal([3, 1, 2], "chỉ các dòng Loại trống: 1 đang Sử dụng, 2 Ngừng");

        var mixed = await _rig.Request().Service.Count(new AdvancedNoteCountCommand { Type = [EAdvancedNoteType.InternalOnly], TypeUnclassified = true });
        mixed.Data!.Select(c => c.Count).Should().Equal([4, 1, 3], "InternalOnly (GN02) OR Loại trống (GN03..05)");

        var none = await _rig.Request().Service.Count(new AdvancedNoteCountCommand { Name = "khong co" });
        none.Data!.Select(c => c.Count).Should().Equal(0, 0, 0);
    }

    /// <summary>CountReferences: trả đúng MỘT bảng «RoomAdvancedNote» kèm số hàng nối (toàn hệ thống), rỗng khi không còn; CountReferencesBatch: chỉ dòng ĐANG Sử dụng có số đếm &gt; 0 (sắp theo Id), dòng đã Ngừng / không tham chiếu / Id lạ bị bỏ qua; rỗng hoặc vượt 100 ⇒ từ chối.</summary>
    [Fact]
    public async Task DemThamChieu_MotDong_VaTheoLo_ChiDongDangSuDungCoSoDemLonHon0()
    {
        var a = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var b = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        var c = await _rig.CreateNoteAsync("GN03", "Yên tĩnh");
        var stopped = _rig.SeedNote("GN04", active: false);
        _rig.SeedRoomLink(101, a);
        _rig.SeedRoomLink(102, a);
        _rig.SeedRoomLink(101, b);
        _rig.SeedRoomLink(101, stopped);   // dòng Ngừng có tham chiếu — bị bỏ qua ở hàm theo lô

        var one = await _rig.Request().Service.CountReferences(a);
        var row = one.Data!.Should().ContainSingle().Subject;
        (row.TableName, row.Count).Should().Be(("RoomAdvancedNote", 2));
        (await _rig.Request().Service.CountReferences(c)).Data.Should().BeEmpty("không còn tham chiếu ⇒ danh sách rỗng");
        (await _rig.Request().Service.CountReferences(9999)).Data.Should().BeEmpty("Id không có ⇒ không có gì để đếm");

        var batch = await _rig.Request().Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [c, stopped, b, a, 9999, a] });
        batch.Data!.Select(x => (x.Id, x.Code, x.Name, x.Count)).Should().Equal(
            [(a, "GN01", "Phòng hướng biển", 2), (b, "GN02", "Cần dọn kỹ", 1)]);

        (await _rig.Request().Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [c] })).Data.Should().BeEmpty("không dòng nào có tham chiếu ⇒ giao diện ngừng thẳng, không hộp M6");

        var empty = await _rig.Request().Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [] });
        empty.Status.Should().BeFalse();
        var tooMany = await _rig.Request().Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)] });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
    }
}
