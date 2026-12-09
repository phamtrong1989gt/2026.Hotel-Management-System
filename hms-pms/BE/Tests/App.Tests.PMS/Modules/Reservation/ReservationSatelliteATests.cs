using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// dev 2026-12-03 — review hộp vệ tinh NHÓM A (`ui-review-ve-tinh-A.md` mục 5): CHỈ THÊM trường đọc cho khối ngữ cảnh / khối tiền của hộp.
/// G2 Tồn VW-02 + tên loại ở GetEmptyRooms · G3 loại phòng của phòng đổi được (GetMoveRooms) · G5 tiền phòng / giờ chuẩn trả ở GetCheckOutPrecheck · G7 họ tên khách ở kết quả lô nhập.
/// Đột biến (bản sao ngoài git): bỏ gán <c>Available</c> ⇒ <c>PhongTrong_CoTonVaTenLoai</c> đỏ; bỏ <c>RoomTypeId = x.RoomTypeId</c> ở GetMoveRooms ⇒ <c>PhongDoiDuoc_CoLoaiTungPhong</c> đỏ;
/// bỏ khối «facts is not null» ⇒ <c>CheckOutPrecheck_CoTienPhongVaGioChuan</c> đỏ; bỏ <c>CustomerName = …</c> ⇒ <see cref="ReservationSatelliteABatchTests"/> đỏ.
/// </summary>
public sealed class ReservationSatelliteATests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private (int Type, int RoomA, int RoomB) SeedType(string code, string name)
    {
        var type = _rig.Base.SeedRoomType(1, code, name);
        var a = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, type, code + "1");
        var b = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, type, code + "2");
        return (type, a, b);
    }

    [Fact]
    public async Task PhongTrong_CoTonVaTenLoai()
    {
        var (type, _, _) = SeedType("LPS", "Suite Biển");
        var (_, room) = _rig.SeedBooking("BK-2026-00001", typeId: type);

        var result = await _rig.Request().Service.GetEmptyRooms(room);

        result.Status.Should().BeTrue(result.Message);
        result.Data.RoomTypeName.Should().Be("Suite Biển");
        result.Data.Rooms.Should().HaveCount(2).And.OnlyContain(x => x.RoomTypeId == type && x.RoomTypeName == "Suite Biển");
        result.Data.Available.Should().Be(1, "Tồn VW-02 = 2 phòng của loại − 1 phòng-đơn Booked của chính đơn này (cùng hàm GetAvailability)");
    }

    [Fact]
    public async Task PhongDoiDuoc_CoLoaiTungPhong()
    {
        var (suite, suiteA, _) = SeedType("LPV", "Villa");
        var (_, room) = _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room101, checkIn: ReservationRig.Today.AddDays(-1).AddHours(14), days: 3);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(ReservationRig.Today.AddDays(-1).AddHours(14))}' WHERE Id = {room}");

        var result = await _rig.Request().Service.GetMoveRooms(room);

        result.Status.Should().BeTrue(result.Message);
        var villa = result.Data.Rooms.Single(x => x.RoomId == suiteA);
        (villa.RoomTypeId, villa.RoomTypeName).Should().Be((suite, "Villa"));
        result.Data.Rooms.Single(x => x.RoomId == _rig.Room102).RoomTypeId.Should().Be(_rig.Type, "phòng cùng loại hiện tại ⇒ hộp KHÔNG hỏi Cách tính giá");
        result.Data.Available.Should().BeNull("Tồn chỉ ở hộp Xếp phòng");
    }

    [Fact]
    public async Task CheckOutPrecheck_CoTienPhongVaGioChuan()
    {
        var (type, roomA, _) = SeedType("LPC", "Deluxe Hồ");
        _rig.Base.Execute("UPDATE \"Hotel\" SET SettingCheckOutTime = '12:00' WHERE Id = 1");
        var start = ReservationRig.Today.AddDays(-2).AddHours(14);
        var (reservation, room) = _rig.SeedBooking("BK-2026-00003", roomId: roomA, typeId: type, checkIn: start, days: 4);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");

        var result = await _rig.Request().Service.GetCheckOutPrecheck(room);

        result.Status.Should().BeTrue(result.Message);
        result.Data.BlockCode.Should().BeNull();
        result.Data.RoomTypeName.Should().Be("Deluxe Hồ");
        result.Data.CheckOutTimeStandard.Should().Be("12:00");
        result.Data.RoomFeeEnough.Should().BeFalse("chưa ghi tiền phòng đêm nào");
        result.Data.ChargedNightCount.Should().Be(0);
        result.Data.MissingNights.Should().NotBeEmpty().And.OnlyContain(x => x.Date >= start.Date && x.Date < ReservationRig.Today.AddDays(2));
        result.Data.IsEarlyDeparture.Should().BeTrue("ngày trả T+2 > ngày hệ thống + 1 ⇒ hộp hiện hậu quả rời sớm NGAY khi mở (dev 2026-12-03 chốt 1)");
    }

    public void Dispose() => _rig.Dispose();
}
