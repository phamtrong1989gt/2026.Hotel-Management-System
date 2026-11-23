using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// (b) CÔ LẬP KHÁCH SẠN (A-10, test M15 số 4 của SRS): người dùng khách sạn A KHÔNG đọc / sửa / xoá được khu vực của khách sạn B. Hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ghi vào <c>IHotelContext.Violation</c>
/// (bộ lọc <c>HotelScopeViolationFilter</c> đổi thành 403 kể cả khi dịch vụ đã bắt ngoại lệ); danh sách chỉ LỌC. Dịch vụ thật + <c>OperationalContext</c> thật + SQLite; hàng của khách sạn B nguyên vẹn sau mỗi thao tác.
/// </summary>
public sealed class ZoneHotelIsolationTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn 1 gọi GetById / Edit / Delete với Id khu vực của khách sạn 2 ⇒ thất bại + vi phạm 403, hàng của khách sạn 2 không đổi; SearchPaged / Count của khách sạn 1 không thấy khu vực của khách sạn 2.</summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocKhuVucCuaKhachSanB()
    {
        var zoneB = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV-B", "Khu B");
        await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV-A", "Khu A");

        var read = _rig.Request(ZoneServiceRig.Dept1);
        var got = await read.Service.GetById(zoneB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id khu vực khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(ZoneServiceRig.Dept1);
        var edited = await edit.Service.Edit(new() { Id = zoneB, Code = "KV-B", Name = "Bi doi ten", Type = EZoneType.Kitchen, Status = false });
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa khu vực khách sạn khác ⇒ 403");

        var remove = _rig.Request(ZoneServiceRig.Dept1);
        var removed = await remove.Service.Delete(zoneB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá khu vực khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT Code, Name, HotelId, Type, Status, IFNULL(UpdatedUser, '') FROM \"Zone\" WHERE Id = {zoneB}")
            .Should().Equal(["KV-B|Khu B|2|0|1|"], "hàng của khách sạn B không bị đổi / xoá (Code|Name|HotelId|Type|Status|UpdatedUser rỗng)");
        _rig.Count("SELECT COUNT(*) FROM \"Zone\"").Should().Be(2);

        var list = await _rig.Request(ZoneServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("KV-A");   // hàm theo điều kiện chỉ LỌC
        var chips = await _rig.Request(ZoneServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm khu vực của khách sạn đang làm việc");
    }
}
