using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (b) CÔ LẬP KHÁCH SẠN của Phòng (R-02-05-1; A-83 / A-84): khách sạn A KHÔNG đọc / sửa / xoá / đếm / kiểm cổng được phòng của khách sạn B — <c>HotelAccessDeniedException</c> ghi vào <c>Violation</c> ⇒ 403; hàng của B nguyên vẹn;
/// danh sách + hàng chip chỉ thấy khách sạn đang làm việc; khoá ngoại khu vực / tầng / loại phòng của khách sạn B ⇒ 403 và KHÔNG ghi phòng nào; hàng loạt gặp Id khách sạn khác ⇒ NOT_FOUND từng dòng, hàng của B nguyên vẹn.
/// </summary>
public sealed class RoomHotelIsolationTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDemKiemCongDuocPhongKhachSanB_DanhSachVaChipChiThayPhongCuaMinh()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var roomB = await _rig.CreateRoomAsync(RoomServiceRig.Dept2, zoneB, floorB, typeB, "201", order: 3);
        await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");

        var read = _rig.Request(RoomServiceRig.Dept1);
        var got = await read.Service.GetById(roomB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id phòng khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(RoomServiceRig.Dept1);
        var edited = await edit.Service.Edit(RoomServiceRig.Edit(roomB, zoneB, floorB, typeB, "201", 4, status: false));
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa phòng khách sạn khác ⇒ 403");

        var remove = _rig.Request(RoomServiceRig.Dept1);
        (await remove.Service.Delete(roomB)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá phòng khách sạn khác ⇒ 403");

        var count = _rig.Request(RoomServiceRig.Dept1);
        (await count.Service.CountReferences(roomB)).Status.Should().BeFalse();
        count.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đếm tham chiếu phòng khách sạn khác ⇒ 403 (phạm vi TRƯỚC, đếm SAU)");

        var gate = _rig.Request(RoomServiceRig.Dept1);
        (await gate.Service.CheckGate(new RoomGateCheckCommand { RoomIds = [roomB], Kind = ERoomChangeKind.Deactivate })).Status.Should().BeFalse();
        gate.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xem trước cổng với phòng khách sạn khác ⇒ 403 cả lệnh");

        _rig.Rows($"SELECT Code, HotelId, ZoneId, FloorId, RoomTypeId, \"Order\", Status, IFNULL(UpdatedUser, '') FROM \"Room\" WHERE Id = {roomB}")
            .Should().Equal([$"201|2|{zoneB}|{floorB}|{typeB}|3|1|"], "hàng của khách sạn B không bị đổi / xoá");
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(2);

        var list = await _rig.Request(RoomServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("101");
        var chips = await _rig.Request(RoomServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm phòng của khách sạn đang làm việc");
    }

    [Fact]
    public async Task Them_KhuVucTangLoaiPhongCuaKhachSanKhac_403_KhongGhi_GetNextOrderTangKhachSanKhac403()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");

        foreach (var (zone, floor, type, what) in new[]
        {
            (zoneB, floorA, typeA, "khu vực"), (zoneA, floorB, typeA, "tầng"), (zoneA, floorA, typeB, "loại phòng"),
        })
        {
            var request = _rig.Request(RoomServiceRig.Dept1);
            var response = await request.Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "X-" + what));
            response.Status.Should().BeFalse($"khoá ngoại {what} của khách sạn khác bị từ chối");
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{what} khách sạn khác ⇒ 403 (RequireSameHotelAsync)");
        }

        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(0, "không ghi phòng nào");

        var next = _rig.Request(RoomServiceRig.Dept1);
        (await next.Service.GetNextOrder(new RoomNextOrderCommand { FloorId = floorB })).Status.Should().BeFalse();
        next.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Thứ tự điền sẵn của tầng khách sạn khác ⇒ 403");
    }

    [Fact]
    public async Task HangLoat_IdKhachSanKhac_TungDongNotFound_HangCuaKhachSanBNguyenVen()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var note = _rig.SeedNote("N1", "Ghi chu 1");
        var roomA = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var roomB = await _rig.CreateRoomAsync(RoomServiceRig.Dept2, zoneB, floorB, typeB, "201");

        var changeType = await _rig.Request(RoomServiceRig.Dept1).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [roomA, roomB], RoomTypeId = type2 });
        changeType.Data!.SuccessIds.Should().Equal(roomA);
        changeType.Data.Failed.Should().ContainSingle(f => f.Id == roomB && f.Code == "NOT_FOUND");

        var assign = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [roomA, roomB], AdvancedNoteId = note });
        assign.Data!.SuccessIds.Should().Equal(roomA);
        assign.Data.Failed.Should().ContainSingle(f => f.Id == roomB && f.Code == "NOT_FOUND");

        var deactivate = await _rig.Request(RoomServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [roomA, roomB] });
        deactivate.Data!.SuccessIds.Should().Equal(roomA);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == roomB && f.Code == "NOT_FOUND");

        _rig.Rows($"SELECT RoomTypeId, Status, IFNULL(UpdatedUser, '') FROM \"Room\" WHERE Id = {roomB}").Should().Equal([$"{typeB}|1|"], "phòng khách sạn B nguyên vẹn");
        _rig.Count($"SELECT COUNT(*) FROM \"RoomAdvancedNote\" WHERE RoomId = {roomB}").Should().Be(0, "không gắn ghi chú cho phòng khách sạn khác");
    }
}
