using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (b) CÔ LẬP KHÁCH SẠN (A-10, test M15 số 4 của SRS): người dùng khách sạn A KHÔNG đọc / sửa / xoá được loại phòng của khách sạn B. Hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ghi vào <c>IHotelContext.Violation</c>
/// (bộ lọc <c>HotelScopeViolationFilter</c> đổi thành 403 kể cả khi dịch vụ đã bắt ngoại lệ); danh sách chỉ LỌC. Các hàm đếm / lô / xuất chéo khách sạn nằm ở <c>RoomTypeCrossHotelTests</c> và <c>RoomTypeBatchTests</c>.
/// Dịch vụ thật + <c>OperationalContext</c> thật + SQLite; hàng của khách sạn B nguyên vẹn sau mỗi thao tác.
/// </summary>
public sealed class RoomTypeHotelIsolationTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn 1 gọi GetById / Edit / Delete với Id loại phòng của khách sạn 2 ⇒ thất bại + vi phạm 403, hàng của khách sạn 2 không đổi; SearchPaged / Count của khách sạn 1 không thấy loại phòng của khách sạn 2.</summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocLoaiPhongCuaKhachSanB()
    {
        var typeB = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "LP-B", "Loai B", order: 3);
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "LP-A", "Loai A");

        var read = _rig.Request(RoomTypeServiceRig.Dept1);
        var got = await read.Service.GetById(typeB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id loại phòng khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(RoomTypeServiceRig.Dept1);
        var edited = await edit.Service.Edit(new() { Id = typeB, Code = "LP-B", Name = "Bi doi ten", GuestNumber = 9, Order = 4, Status = false });
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa loại phòng khách sạn khác ⇒ 403");

        var remove = _rig.Request(RoomTypeServiceRig.Dept1);
        var removed = await remove.Service.Delete(typeB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá loại phòng khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT Code, Name, HotelId, GuestNumber, \"Order\", Status, IFNULL(UpdatedUser, '') FROM \"RoomType\" WHERE Id = {typeB}")
            .Should().Equal(["LP-B|Loai B|2|2|3|1|"], "hàng của khách sạn B không bị đổi / xoá (Code|Name|HotelId|GuestNumber|Order|Status|UpdatedUser rỗng)");
        _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(2);

        var list = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("LP-A");   // hàm theo điều kiện chỉ LỌC
        var chips = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm loại phòng của khách sạn đang làm việc");
    }
}
