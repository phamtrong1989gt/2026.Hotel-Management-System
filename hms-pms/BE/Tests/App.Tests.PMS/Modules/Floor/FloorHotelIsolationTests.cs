using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (b) CÔ LẬP KHÁCH SẠN (A-10, test M15 số 4 của SRS): người dùng khách sạn A KHÔNG đọc / sửa / xoá được tầng của khách sạn B. Hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ghi vào <c>IHotelContext.Violation</c>
/// (bộ lọc <c>HotelScopeViolationFilter</c> đổi thành 403 kể cả khi dịch vụ đã bắt ngoại lệ); danh sách chỉ LỌC. Các hàm đếm / lô / khoá ngoại chéo khách sạn nằm ở <c>FloorCrossHotelTests</c> và <c>FloorBatchTests</c>.
/// Dịch vụ thật + <c>OperationalContext</c> thật + SQLite; hàng của khách sạn B nguyên vẹn sau mỗi thao tác.
/// </summary>
public sealed class FloorHotelIsolationTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn 1 gọi GetById / Edit / Delete với Id tầng của khách sạn 2 ⇒ thất bại + vi phạm 403, hàng của khách sạn 2 không đổi; SearchPaged / Count của khách sạn 1 không thấy tầng của khách sạn 2.</summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocTangCuaKhachSanB()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(2, "KV-B", "Khu B");
        var floorB = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneB, "T-B", "Tang B", order: 3);
        await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "T-A");

        var read = _rig.Request(FloorServiceRig.Dept1);
        var got = await read.Service.GetById(floorB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id tầng khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(FloorServiceRig.Dept1);
        var edited = await edit.Service.Edit(FloorServiceRig.Edit(floorB, "T-B", "Bi doi ten", 4, status: false));
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa tầng khách sạn khác ⇒ 403");

        var remove = _rig.Request(FloorServiceRig.Dept1);
        var removed = await remove.Service.Delete(floorB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá tầng khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT Code, Name, HotelId, ZoneId, \"Order\", Status, IFNULL(UpdatedUser, '') FROM \"Floor\" WHERE Id = {floorB}")
            .Should().Equal([$"T-B|Tang B|2|{zoneB}|3|1|"], "hàng của khách sạn B không bị đổi / xoá (Code|Name|HotelId|ZoneId|Order|Status|UpdatedUser rỗng)");
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(2);

        var list = await _rig.Request(FloorServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("T-A");   // hàm theo điều kiện chỉ LỌC
        var chips = await _rig.Request(FloorServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm tầng của khách sạn đang làm việc");
    }
}
