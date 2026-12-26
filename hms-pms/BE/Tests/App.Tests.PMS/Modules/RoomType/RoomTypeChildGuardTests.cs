using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (d) CHẶN THEO THAM CHIẾU (R-02-04-11/12/13/20, DC-12): Ngừng sử dụng khi còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số phòng (Sửa và hàng loạt); chỉ còn tham chiếu khác (phòng-đơn, lịch sử đổi phòng…) ⇒ qua, máy chủ không ép xác nhận (M4 / M6 là của giao diện);
/// Xoá (đơn và hàng loạt) khi còn tham chiếu ở BẤT KỲ cột nào trong 8 cột của 7 bảng ⇒ IN_USE kèm đúng tổng — <c>RoomMoveHistory</c> đếm theo HÀNG (dòng có From HOẶC To = Id tính MỘT, dòng From = To không bị đếm đôi, hàng NULL ở một cột vẫn tính qua cột kia).
/// Đếm qua repository CÓ PHẠM VI nên bản ghi của khách sạn khác trỏ cùng <c>RoomTypeId</c> không bị tính. Phòng / phòng-đơn / lịch sử / giá / số phòng trống nạp bằng SQL thô (các module đó chưa có).
/// </summary>
public sealed class RoomTypeChildGuardTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Loại phòng «bận» (3 phòng — 2 đang Sử dụng, 1 đã ngừng — cùng 6 bảng còn lại, tổng 12; lịch sử đổi phòng có cả hàng (From, NULL) đếm đúng MỘT, hàng khách sạn 2 không lẫn) bị chặn Ngừng sử dụng (CHILD_ACTIVE, đơn và hàng loạt) và Xoá (IN_USE, đơn và hàng loạt); CountReferences / CountReferencesBatch nêu đúng bảng + số;
    /// loại phòng «yên» (chỉ còn phòng-đơn + lịch sử) ngừng sử dụng được không cần xác nhận nhưng Xoá vẫn bị chặn; loại phòng «trống» xoá / ngừng được; tham chiếu của khách sạn khác không tính.
    /// </summary>
    [Fact]
    public async Task NgungSuDung_ConPhongDangSuDung_CHILD_ACTIVE_VaXoa_ConThamChieu8Cot_IN_USE()
    {
        var busy = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A", order: 1);
        var quiet = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP02", "Hang B", order: 2);
        var empty = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP03", "Hang C", order: 3);
        var single = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP04", "Hang D", order: 4);

        // «bận»: Room ×3 (2 đang Sử dụng) + ReservationRoom ×1 + RoomMoveHistory ×4 hàng + giá ngày / giờ / phụ phí ×1 + số phòng trống đã chốt ×1 = 12
        _rig.SeedRoom(1, busy, "101", active: true);
        _rig.SeedRoom(1, busy, "102", active: true);
        _rig.SeedRoom(1, busy, "103", active: false);
        _rig.SeedReservationRoom(1, busy);
        _rig.SeedRoomMove(1, fromRoomTypeId: busy, toRoomTypeId: quiet);   // From = busy ⇒ tính cho busy (và cho quiet)
        _rig.SeedRoomMove(1, fromRoomTypeId: busy, toRoomTypeId: busy);    // From = To = busy ⇒ MỘT hàng, không đếm đôi
        _rig.SeedRoomMove(1, fromRoomTypeId: null, toRoomTypeId: busy);    // From NULL, To = busy ⇒ vẫn tính qua cột To
        _rig.SeedRoomMove(1, fromRoomTypeId: busy, toRoomTypeId: null);    // From = busy, To NULL ⇒ tính qua cột From, ĐÚNG MỘT hàng
        _rig.SeedTicketPriceForDay(1, busy);
        _rig.SeedTicketPriceForHour(1, busy);
        _rig.SeedTicketPriceEALCheckIn(1, busy);
        _rig.SeedNightAuditAvailability(nightAuditLogId: 1, roomTypeId: busy);
        // tham chiếu của khách sạn KHÁC trỏ cùng RoomTypeId — không tính (bảng có HotelId được lọc theo khách sạn)
        _rig.SeedRoom(2, busy, "X99", active: true);
        _rig.SeedReservationRoom(2, busy);
        _rig.SeedTicketPriceForDay(2, busy);
        _rig.SeedRoomMove(2, fromRoomTypeId: busy, toRoomTypeId: quiet);   // lịch sử đổi phòng của khách sạn 2 trỏ busy / quiet — không tính cho khách sạn 1
        _rig.SeedTicketPriceForHour(2, busy);
        _rig.SeedTicketPriceEALCheckIn(2, busy);
        // «yên»: ReservationRoom ×1 + RoomMoveHistory ×1 (busy→quiet, tính qua cột To) = 2, không có phòng
        _rig.SeedReservationRoom(1, quiet, status: 4);   // đơn ĐÃ Check-out (không còn Booked / Checkin) ⇒ chỉ là tham chiếu lịch sử, không chặn Ngừng sử dụng (STAY_ACTIVE, R-02-04-11)
        // «đơn»: đúng 1 phòng đang Sử dụng
        _rig.SeedRoom(1, single, "201", active: true);

        // CHILD_ACTIVE khi Sửa: nêu số phòng, dưới ô Trạng thái, không ghi
        var blocked = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = single, Code = "HP04", Name = "Hang D", GuestNumber = 2, Order = 4, Status = false });
        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("Status");
        blocked.Message.Should().Be("Loại phòng còn 1 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {single}").Should().Equal("1");

        // Đếm 8 cột: đúng bảng + số, ActiveCount chỉ ở Room
        var refs = await _rig.Request(RoomTypeServiceRig.Dept1).Service.CountReferences(busy);
        refs.Data!.Select(x => (x.TableName, x.Count, x.ActiveCount)).Should().Equal(
            ("Room", 3, 2), ("ReservationRoom", 1, 0), ("RoomMoveHistory", 4, 0), ("TicketPriceForDay", 1, 0),
            ("TicketPriceForHour", 1, 0), ("TicketPriceEALCheckIn", 1, 0), ("NightAuditAvailability", 1, 0));

        // IN_USE khi Xoá đơn: tổng 12 (không tính tham chiếu của khách sạn 2 ở Room / ReservationRoom / RoomMoveHistory / giá ngày / giá giờ / phụ phí)
        var remove = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(busy);
        remove.Status.Should().BeFalse();
        remove.Message.Should().Be("Không thể xoá vì đã có 12 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"RoomType\" WHERE Id = {busy}").Should().Be(1, "giữ bản ghi khi còn tham chiếu");

        // Đếm theo lô: dòng có tổng > 0, kèm số phòng đang Sử dụng; «trống» vắng mặt
        var counts = await _rig.Request(RoomTypeServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [busy, quiet, empty] });
        counts.Data!.Select(x => (x.Code, x.Count, x.ActiveRoomCount)).Should().Equal(("HP01", 12, 2), ("HP02", 2, 0));

        // Hàng loạt Ngừng sử dụng: «bận» CHILD_ACTIVE, dòng khác vẫn đổi, Id không còn ⇒ NOT_FOUND
        var deactivate = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [busy, quiet, empty, 9999] });
        deactivate.Data!.SuccessIds.Should().BeEquivalentTo([quiet, empty]);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "CHILD_ACTIVE" && f.Message == "Loại phòng còn 2 phòng đang Sử dụng, không thể ngừng sử dụng");
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code, Status FROM \"RoomType\" ORDER BY Code").Should().Equal("HP01|1", "HP02|0", "HP03|0", "HP04|1");

        // Bật lại không điều kiện; chỉ còn tham chiếu KHÁC phòng ⇒ máy chủ không ép xác nhận khi ngừng
        var reactivate = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = quiet, Code = "HP02", Name = "Hang B", GuestNumber = 2, Order = 2, Status = true });
        reactivate.Status.Should().BeTrue("bật lại làm được ngay, không điều kiện");
        var stopQuiet = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = quiet, Code = "HP02", Name = "Hang B", GuestNumber = 2, Order = 2, Status = false });
        stopQuiet.Status.Should().BeTrue("chỉ còn tham chiếu không phải phòng đang Sử dụng ⇒ máy chủ không ép xác nhận (cảnh báo M4 là của giao diện)");

        // Hàng loạt Xoá: cùng luật — dòng còn tham chiếu bị loại IN_USE kèm đúng tổng, dòng «trống» xoá được
        var batch = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [busy, quiet, empty], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().Equal(empty);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 12 bản ghi khác sử dụng");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == quiet && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Rows("SELECT Code FROM \"RoomType\" ORDER BY Code").Should().Equal("HP01", "HP02", "HP04");
    }
}
