using App.Modules.PMS.Application.Command;
using PTCore.Application;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (e) PHÂN TRANG + SẮP XẾP của SearchPaged (R-02-04-17; model.yaml <c>listStandard.pageSize</c> 50 / 100): cỡ trang mặc định 50 khi client không gửi (≤ 0), tối đa 100 khi gửi lớn hơn, giữ nguyên khi hợp lệ; thứ tự mặc định Thứ tự tăng dần rồi Mã;
/// <c>SortType</c> KHÔNG phân biệt hoa thường («ASC» = «asc»); cột sắp ngoài danh sách cho phép rơi về thứ tự mặc định. Dùng <c>ResponseService</c> THẬT của lõi (<c>WithSearchPaged</c> ánh xạ DTO) + repository có phạm vi trên SQLite — chỉ khách sạn của vai trò vào tổng số dòng.
/// </summary>
public sealed class RoomTypeSearchPagedTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Nạp 105 loại phòng khách sạn 1 (Thứ tự = số thứ tự) + 3 của khách sạn 2: cỡ trang 0 / âm ⇒ 50, 500 ⇒ 100, 20 ⇒ 20, Tổng = 105 (không tính khách sạn 2); SortType «ASC» / «Desc» không phân biệt hoa thường; cột lạ ⇒ mặc định.</summary>
    [Fact]
    public async Task SearchPaged_KepCoTrang50Va100_SortTypeKhongPhanBietHoaThuong_CotLaRoiVeMacDinh()
    {
        _rig.SeedRoomTypes(hotelId: 1, count: 105);
        _rig.SeedRoomTypes(hotelId: 2, count: 3);

        var def = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new());
        def.Data!.Should().HaveCount(50, "không gửi cỡ trang ⇒ mặc định 50 (khung mặc định 20)");
        def.Total.Should().Be(105, "tổng chỉ tính khách sạn của vai trò");
        def.Data.Select(x => x.Code).Should().Equal(Enumerable.Range(1, 50).Select(i => $"LP{i:D3}"), "thứ tự mặc định: Thứ tự tăng dần rồi Mã");

        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = -3 })).Data!.Should().HaveCount(50, "cỡ trang âm ⇒ mặc định 50");
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = 500 })).Data!.Should().HaveCount(100, "vượt trần ⇒ kẹp về 100 (khung cho tới 1000)");
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { PageSize = 20 })).Data!.Should().HaveCount(20, "cỡ trang hợp lệ giữ nguyên");

        var upper = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Code", SortType = "ASC", PageSize = 5 });
        upper.Data!.Select(x => x.Code).Should().Equal("LP001", "LP002", "LP003", "LP004", "LP005");   // «ASC» vẫn là tăng dần (bản cũ so sánh phân biệt hoa thường ⇒ giảm dần)
        var desc = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Code", SortType = "Desc", PageSize = 3 });
        desc.Data!.Select(x => x.Code).Should().Equal("LP105", "LP104", "LP103");
        var byOrder = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "Order", SortType = "desc", PageSize = 2 });
        byOrder.Data!.Select(x => x.Order).Should().Equal(105, 104);

        var unknown = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new() { SortBy = "HotelId", SortType = "desc", PageSize = 2 });
        unknown.Data!.Select(x => x.Code).Should().Equal(["LP001", "LP002"], "cột sắp ngoài danh sách cho phép rơi về thứ tự mặc định, không báo lỗi");
    }

    /// <summary>
    /// «Số chip = số dòng lưới»: với MỖI bộ lọc (Mã · Tên · Sức chứa · tổ hợp · không khớp) chip «Tất cả» / «Sử dụng» / «Không sử dụng» của <c>Count</c> bằng đúng <c>Total</c> của <c>SearchPaged</c> không lọc / lọc Status = true / lọc Status = false;
    /// <c>Count</c> bỏ qua cột chip (<c>Status</c>) và phân trang nên truyền Status vào lệnh đếm không làm chip co lại; tổng chỉ tính khách sạn của vai trò (loại phòng khách sạn 2 cùng mã không vào).
    /// </summary>
    [Fact]
    public async Task Count_ChipBangTotalCuaSearchPaged_TheoTungBoLoc_BoQuaCotChipVaPhanTrang()
    {
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard", order: 1);
        var plus = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD2", "Standard Plus", order: 2);
        var dlx = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX", "Deluxe", order: 3);
        var dlxView = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX2", "Deluxe View", order: 4);
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "FAM", "Family", order: 5);
        var suite = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "SUI", "Suite", order: 6);
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "STD", "Standard", order: 1);   // khách sạn khác — không tính
        _rig.Execute($"UPDATE \"RoomType\" SET GuestNumber = 4 WHERE Id IN ({dlx}, {dlxView})");
        _rig.Execute($"UPDATE \"RoomType\" SET GuestNumber = 3 WHERE Id = {suite}");
        _rig.Execute($"UPDATE \"RoomType\" SET GuestNumber = 6 WHERE Code = 'FAM' AND HotelId = 1");
        _rig.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id IN ({plus}, {dlxView}, {suite})");   // ngừng sử dụng: STD2, DLX2, SUI

        (string Code, string Name, int? Guests, int All, int On, int Off)[] cases =
        [
            ("", "", null, 6, 3, 3),          // không lọc
            ("DLX", "", null, 2, 1, 1),       // Mã chứa «DLX»
            ("", "Standard", null, 2, 1, 1),  // Tên chứa «Standard»
            ("", "", 4, 2, 1, 1),             // Sức chứa = 4
            ("", "", 2, 2, 1, 1),             // Sức chứa = 2 (STD, STD2)
            ("STD", "Plus", null, 1, 0, 1),   // tổ hợp Mã + Tên
            ("ZZZ", "", null, 0, 0, 0),       // không khớp ⇒ cả ba chip 0
        ];
        foreach (var (code, name, guests, all, on, off) in cases)
        {
            var service = _rig.Request(RoomTypeServiceRig.Dept1).Service;
            var chips = (await service.Count(new RoomTypeCountCommand { Code = code, Name = name, GuestNumber = guests, Status = true, PageSize = 1 })).Data!;   // Status + PageSize bị Count bỏ qua
            var label = $"bộ lọc Mã «{code}» · Tên «{name}» · Sức chứa {guests}";
            chips.Select(c => c.Status).Should().Equal(new EFlagStatus?[] { null, EFlagStatus.On, EFlagStatus.Off }, label);

            var gridAll = (int)((await service.SearchPagedAsync(new RoomTypeSearchPagedCommand { Code = code, Name = name, GuestNumber = guests })).Total ?? -1);
            var gridOn = (int)((await service.SearchPagedAsync(new RoomTypeSearchPagedCommand { Code = code, Name = name, GuestNumber = guests, Status = true })).Total ?? -1);
            var gridOff = (int)((await service.SearchPagedAsync(new RoomTypeSearchPagedCommand { Code = code, Name = name, GuestNumber = guests, Status = false })).Total ?? -1);
            chips.Select(c => c.Count).Should().Equal(new[] { gridAll, gridOn, gridOff }, $"số chip = số dòng lưới — {label}");
            (gridAll, gridOn, gridOff).Should().Be((all, on, off), $"giá trị kỳ vọng thật — {label}");
        }
    }
}
