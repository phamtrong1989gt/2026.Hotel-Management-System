namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Ô «Không lưu trú» của Loại phòng (R-02-04-22, -23): thêm mới đặt tự do; sửa bỏ trường thì giữ nguyên; đổi giá trị bị chặn khi còn phòng-đơn Booked / Checkin, được khi phòng-đơn đã trả hoặc huỷ.
/// </summary>
public sealed class RoomTypeNonLodgingTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ThemMoi_BatO_LuuVaTraVe_SuaBoTruong_GiuNguyen()
    {
        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        var created = await request.Service.Create(new() { Code = "HT", Name = "Hội trường", GuestNumber = 20, Order = 1, IsNonLodging = true });
        created.Status.Should().BeTrue(request.Errors + created.Message);
        created.Data!.IsNonLodging.Should().BeTrue();

        var kept = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = created.Data.Id, Code = "HT", Name = "Hội trường lớn", GuestNumber = 20, Order = 1, Status = true });
        kept.Status.Should().BeTrue(kept.Message);
        kept.Data!.IsNonLodging.Should().BeTrue("bỏ trường = giữ nguyên, không lặng lẽ tắt");
        _rig.Rows($"SELECT IsNonLodging FROM \"RoomType\" WHERE Id = {created.Data.Id}").Should().Equal("1");
    }

    [Theory]
    [InlineData(1)]   // Booked
    [InlineData(3)]   // Checkin
    public async Task DoiO_ConPhongDonDaDatHoacDangO_BiChan_KhongGhi(int status)
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HT", "Hội trường", order: 1);
        _rig.SeedReservationRoom(1, type);
        _rig.Execute($"UPDATE \"ReservationRoom\" SET Status = {status} WHERE RoomTypeId = {type}");

        var blocked = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = type, Code = "HT", Name = "Hội trường", GuestNumber = 2, Order = 1, Status = true, IsNonLodging = true });

        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("IsNonLodging");
        blocked.Message.Should().Be("Không đổi được ô Không lưu trú: loại phòng đang có 1 phòng-đơn đã đặt hoặc đang ở");
        _rig.Rows($"SELECT IsNonLodging FROM \"RoomType\" WHERE Id = {type}").Should().Equal("0");
    }

    [Fact]
    public async Task DoiO_PhongDonDaTraHoacHuy_Duoc_VaGhiNhatKy()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HT", "Hội trường", order: 1);
        _rig.SeedReservationRoom(1, type);
        _rig.SeedReservationRoom(1, type);
        _rig.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE Id = (SELECT MIN(Id) FROM \"ReservationRoom\" WHERE RoomTypeId = {type})");
        _rig.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE Id = (SELECT MAX(Id) FROM \"ReservationRoom\" WHERE RoomTypeId = {type})");

        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        var saved = await request.EditStamped(new() { Id = type, Code = "HT", Name = "Hội trường", GuestNumber = 2, Order = 1, Status = true, IsNonLodging = true });

        saved.Status.Should().BeTrue(request.Errors + saved.Message);
        _rig.Rows($"SELECT IsNonLodging FROM \"RoomType\" WHERE Id = {type}").Should().Equal("1");
        _rig.Rows("SELECT Action FROM \"Log\"").Should().Contain("Không lưu trú: Không → Có");
    }
}
