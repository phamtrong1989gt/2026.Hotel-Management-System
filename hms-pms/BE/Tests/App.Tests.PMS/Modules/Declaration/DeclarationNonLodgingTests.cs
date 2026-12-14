using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Loại phòng «Không lưu trú» (hội trường — A-186, R-07-01-52): phòng-đơn loại này không có hồ sơ khai báo (kể cả dòng thiếu khách), không bị tính là phòng đang ở chưa có hồ sơ,
/// và khách của phòng này không vào danh sách giao công an. Phòng lưu trú cùng khách sạn giữ nguyên.
/// </summary>
public sealed class DeclarationNonLodgingTests : IDisposable
{
    private readonly DeclarationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) };

    /// <summary>Phòng-đơn Checkin của một loại phòng «Không lưu trú» mới.</summary>
    private int SeedHallStay(string roomCode)
    {
        var (_, stay) = _rig.SeedStay(1, roomCode);
        var hallType = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT" + roomCode), ("Name", "Hội trường " + roomCode), ("GuestNumber", 20), ("Order", 9), ("Status", 1),
            ("IsNonLodging", 1), ("CreatedDate", "2026-11-01 00:00:00"), ("CreatedUser", 0));
        _rig.Execute($"UPDATE \"Room\" SET RoomTypeId = {hallType} WHERE Id = (SELECT RoomId FROM \"ReservationRoom\" WHERE Id = {stay})");
        _rig.Execute($"UPDATE \"ReservationRoom\" SET RoomTypeId = {hallType} WHERE Id = {stay}");
        return stay;
    }

    [Fact]
    public async Task LamMoi_PhongKhongLuuTru_KhongCoHoSo_KeCaDongThieuKhach()
    {
        var withGuest = SeedHallStay("HT1");
        _rig.SeedGuest(1, withGuest, _rig.SeedCustomer(1, "Người liên hệ"));
        var empty = SeedHallStay("HT2");
        var (_, lodging) = _rig.SeedStay(1, "101");
        _rig.SeedGuest(1, lodging, _rig.SeedCustomer(1, "Khách lưu trú"));

        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();

        _rig.Declarations().Should().HaveCount(1, "chỉ phòng lưu trú có hồ sơ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"StayDeclaration\" WHERE ReservationRoomId IN ({withGuest}, {empty})").Should().Be(0);
    }

    [Fact]
    public async Task PhongKhongLuuTru_KhongBiTinhLaPhongChuaCoHoSo()
    {
        SeedHallStay("HT1");
        _rig.SeedStay(1, "101");

        var counts = await _rig.Request().Service.GetOverdueCountsAsync();

        counts.Data!.RoomsWithoutRecord.Should().Be(1, "chỉ đếm phòng lưu trú");
    }

    [Fact]
    public async Task DanhSachGiaoCongAn_KhongCoKhachCuaPhongKhongLuuTru()
    {
        var hall = SeedHallStay("HT1");
        _rig.SeedGuest(1, hall, _rig.SeedCustomer(1, "Người liên hệ"));
        var (_, lodging) = _rig.SeedStay(1, "101");
        _rig.SeedGuest(1, lodging, _rig.SeedCustomer(1, "Khách lưu trú"));

        var list = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = false });

        list.Data!.Select(x => x.FullName).Should().Equal("Khách lưu trú");
    }
}
