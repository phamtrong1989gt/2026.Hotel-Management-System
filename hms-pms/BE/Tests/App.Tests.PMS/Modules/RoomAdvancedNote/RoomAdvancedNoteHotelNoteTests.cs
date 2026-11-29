using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Room;

namespace App.Tests.PMS.Modules.RoomAdvancedNote;

/// <summary>
/// Phần DÙNG ghi chú nâng cao ở module Phòng sau khi danh mục chuyển THEO KHÁCH SẠN (A-97; R-02-08-1/3/7, R-02-05-38): ghi chú của khách sạn khác không hiện ở ô chọn và KHÔNG gắn được vào phòng (gắn lẻ và cả lô);
/// dòng nối cũ trỏ ghi chú khách sạn khác không lộ Mã / Tên và vẫn gỡ được; đơn vị chưa gán khách sạn ⇒ fail-closed. Giàn thử <see cref="RoomServiceRig"/>.
/// </summary>
public sealed class RoomAdvancedNoteHotelNoteTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Hai ô chọn (gắn một nhãn · gán hàng loạt) chỉ liệt kê ghi chú đang Sử dụng của khách sạn của vai trò, kể cả khi hai khách sạn dùng cùng Mã.</summary>
    [Fact]
    public async Task OChon_ChiGhiChuCuaKhachSanDangMo()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var own = _rig.SeedNote("SEA", "Huong bien", hotelId: 1);
        _rig.SeedNote("SEA", "Huong bien", hotelId: 2);
        _rig.SeedNote("ONLY2", "Chi khach san 2", hotelId: 2);

        var pick = await _rig.Request(RoomServiceRig.Dept1).Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = room });
        pick.Data!.Select(x => x.Id).Should().Equal(own);
        var bulk = await _rig.Request(RoomServiceRig.Dept1).Service.SearchAdvancedNotes(new RoomLookupCommand());
        bulk.Data!.Select(x => x.Id).Should().Equal(own);
        (await _rig.Request(RoomServiceRig.Dept1).Service.SearchAdvancedNotes(new RoomLookupCommand { Key = "only2" })).Data.Should().BeEmpty();
    }

    /// <summary>Gắn MỘT ghi chú của khách sạn khác vào phòng của mình (gọi thẳng dịch vụ) ⇒ 403, không ghi dòng nối, không nhật ký.</summary>
    [Fact]
    public async Task GanLe_GhiChuKhachSanKhac_403_KhongGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var foreign = _rig.SeedNote("SEA", "Huong bien", hotelId: 2);

        var request = _rig.Request(RoomServiceRig.Dept1);
        var result = await request.Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = foreign });

        result.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("khoá ngoại tới ghi chú của khách sạn khác (A-84)");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>Gán hàng loạt bằng ghi chú của khách sạn khác ⇒ từ chối CẢ lô (403), không phòng nào được gắn, kể cả ghi chú đó đang Ngừng sử dụng (không lộ trạng thái của nó).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GanHangLoat_GhiChuKhachSanKhac_ChanCaLo_403_KhongGhi(bool active)
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var foreign = _rig.SeedNote("SEA", "Huong bien", active: active, hotelId: 2);

        var request = _rig.Request(RoomServiceRig.Dept1);
        var result = await request.Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1, r2], AdvancedNoteId = foreign });

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không có kết quả từng dòng — cả thao tác bị từ chối");
        result.Message.Should().NotBe("Chỉ gắn được ghi chú đang sử dụng");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>Dòng nối cũ (dữ liệu chưa chuyển theo A-97) trỏ ghi chú khách sạn khác: lưới của phòng không lỗi và không lộ nhãn đó; gỡ được, nhật ký không chứa Mã nhãn khách sạn khác, bản ghi ghi chú nguyên vẹn.</summary>
    [Fact]
    public async Task DongNoiLechKhachSan_KhongLoNhan_VanGoDuoc()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var own = _rig.SeedNote("OWN", "Cua toi", hotelId: 1);
        var foreign = _rig.SeedNote("SECRET2", "Cua khach san 2", hotelId: 2);
        _rig.Execute($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({room}, {own}), ({room}, {foreign})");

        var list = _rig.Request(RoomServiceRig.Dept1);
        var rows = await list.Note.GetByRoom(new RoomAdvancedNoteListCommand { RoomId = room });
        rows.Status.Should().BeTrue(rows.Message + list.Errors);
        rows.Data!.Select(x => x.Code).Should().Equal("OWN");
        list.Hotel.Violation.Should().BeNull();

        var removal = _rig.Request(RoomServiceRig.Dept1);
        var removed = await removal.Note.Delete(room, foreign);
        removed.Status.Should().BeTrue(removed.Message + removal.Errors);
        removed.Data!.Code.Should().BeNullOrEmpty();
        removal.Hotel.Violation.Should().BeNull();
        _rig.Rows("SELECT AdvancedNoteId FROM \"RoomAdvancedNote\"").Should().Equal($"{own}");
        _rig.Rows("SELECT Action FROM \"Log\"").Should().ContainSingle().Which.Should().StartWith("Gỡ ghi chú").And.NotContain("SECRET2");
        _rig.Count($"SELECT COUNT(*) FROM \"AdvancedNote\" WHERE Id = {foreign}").Should().Be(1);
    }

    /// <summary>Đơn vị chưa gán khách sạn: ô chọn gán hàng loạt và lệnh gán đều bị chặn, không ghi.</summary>
    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var note = _rig.SeedNote("SEA", "Huong bien", hotelId: 1);

        var pick = _rig.Request(99);
        (await pick.Service.SearchAdvancedNotes(new RoomLookupCommand())).Status.Should().BeFalse();
        pick.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        var assign = _rig.Request(99);
        (await assign.Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [room], AdvancedNoteId = note })).Status.Should().BeFalse();
        assign.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
    }
}
