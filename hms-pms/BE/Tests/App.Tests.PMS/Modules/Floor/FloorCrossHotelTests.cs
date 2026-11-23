using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Các hàm THEO ID / THEO LÔ / KHOÁ NGOẠI đọc chéo khách sạn (A-84 mục 2 + 3 — «hàm theo Id ⇒ 403 cho bản ghi khách sạn khác»; điều phối chốt 2026-11-22, đồng bộ với Zone và RoomType): <c>CountReferences</c> / <c>CountReferencesBatch</c> gặp Id tầng của khách sạn khác ⇒
/// <c>HotelAccessDeniedException</c> (⇒ 403 qua <c>HotelScopeViolationFilter</c>), KHÔNG đếm gì; <c>GetNextOrder</c> / <c>Create</c> với <c>ZoneId</c> của khách sạn khác ⇒ 403, không ghi; <c>ZoneId</c> không còn ⇒ lỗi dưới ô Khu vực (không phải lỗi hệ thống).
/// </summary>
public sealed class FloorCrossHotelTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// CountReferences / CountReferencesBatch gặp Id tầng của khách sạn KHÁC ⇒ thất bại + 403, không trả số đếm; Id không còn ⇒ rỗng / bỏ qua; Id của mình đếm bình thường (tổng + đang Sử dụng);
    /// phòng của khách sạn khác trỏ cùng <c>FloorId</c> không tính.
    /// </summary>
    [Fact]
    public async Task CountReferences_CountReferencesBatch_IdTangKhachSanKhac_403_IdLaRong_DemDungCuaMinh()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(2, "KV-B", "Khu B");
        var own = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "T01", "Tang 1", order: 1);
        var foreign = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneB, "T02", "Tang 2", order: 1);
        _rig.SeedRoom(1, zoneA, own, "101", active: true);
        _rig.SeedRoom(1, zoneA, own, "102", active: false);
        _rig.SeedRoom(2, zoneB, foreign, "201", active: true);
        _rig.SeedRoom(2, zoneB, own, "X99", active: true);   // phòng khách sạn 2 trỏ nhầm FloorId của khách sạn 1 — không được tính cho khách sạn 1

        var single = _rig.Request(FloorServiceRig.Dept1);
        var singleResult = await single.Service.CountReferences(foreign);
        singleResult.Status.Should().BeFalse();
        singleResult.Data.Should().BeNull("không trả số đếm của khách sạn khác");
        single.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Id tầng khách sạn khác ⇒ 403 trước khi đếm");

        var batch = _rig.Request(FloorServiceRig.Dept1);
        var batchResult = await batch.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] });
        batchResult.Status.Should().BeFalse();
        batchResult.Data.Should().BeNull("không trả một phần");
        batch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var gone = await _rig.Request(FloorServiceRig.Dept1).Service.CountReferences(9999);
        gone.Status.Should().BeTrue();
        gone.Data.Should().BeEmpty("Id không còn ⇒ không có gì để đếm");
        var own1 = await _rig.Request(FloorServiceRig.Dept1).Service.CountReferences(own);
        own1.Data!.Should().ContainSingle().Which.Should().BeEquivalentTo(new FloorReferenceCountDTO { TableName = "Room", Count = 2, ActiveCount = 1 });
        var ok = await _rig.Request(FloorServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, 9999] });
        ok.Data!.Select(x => (x.Code, x.Count, x.ActiveRoomCount)).Should().Equal(("T01", 2, 1));
    }

    /// <summary>
    /// GetNextOrder / Create với <c>ZoneId</c> của khách sạn KHÁC ⇒ thất bại + 403 (không có số trả, không ghi tầng); với <c>ZoneId</c> không còn ⇒ lỗi dưới ô Khu vực, KHÔNG phải vi phạm phạm vi; thiếu khu vực ⇒ lỗi bắt buộc;
    /// đơn vị chưa gán khách sạn ⇒ fail-closed (<c>HotelContextRequiredException</c>).
    /// </summary>
    [Fact]
    public async Task GetNextOrder_Create_ZoneIdKhachSanKhac_403_KhongGhi_ZoneIdKhongCon_LoiDuoiOKhuVuc()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(2, "KV-B", "Khu B");

        var next = _rig.Request(FloorServiceRig.Dept1);
        var nextResult = await next.Service.GetNextOrder(new FloorNextOrderCommand { ZoneId = zoneB });
        nextResult.Status.Should().BeFalse();
        nextResult.Data.Should().BeNull("không có số trả cho khu vực khách sạn khác");
        next.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("khu vực khách sạn khác ⇒ 403 trước khi tính");

        var create = _rig.Request(FloorServiceRig.Dept1);
        var created = await create.Service.Create(FloorServiceRig.NewFloor(zoneB, "T01"));
        created.Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("ZoneId khách sạn khác ⇒ 403 (RequireSameHotelAsync), không ghi");
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(0);

        var missingNext = _rig.Request(FloorServiceRig.Dept1);
        var missingNextResult = await missingNext.Service.GetNextOrder(new FloorNextOrderCommand { ZoneId = 9999 });
        missingNextResult.Status.Should().BeFalse();
        missingNextResult.Message.Should().Be("Dữ liệu không tồn tại");
        missingNext.Hotel.Violation.Should().BeNull("khu vực không còn không phải vi phạm phạm vi");

        var missing = _rig.Request(FloorServiceRig.Dept1);
        var missingResult = await missing.Service.Create(FloorServiceRig.NewFloor(9999, "T01"));
        missingResult.Status.Should().BeFalse();
        missingResult.Field.Should().Be("ZoneId");
        missingResult.Message.Should().Be("Khu vực không tồn tại");
        missing.Hotel.Violation.Should().BeNull("khu vực không còn ⇒ lỗi dưới ô Khu vực, không phải 403");
        missing.Errors.Should().BeEmpty("không phải lỗi hệ thống");

        var noZone = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new CreateFloorCommand { Code = "T01", Name = "Tang 1", Order = 1 });
        noZone.Status.Should().BeFalse();
        noZone.Field.Should().Be("ZoneId");
        noZone.Message.Should().Be("Khu vực không được để trống");

        var unmapped = _rig.Request(999);   // đơn vị chưa gán khách sạn
        var unmappedResult = await unmapped.Service.Create(FloorServiceRig.NewFloor(zoneA, "T01"));
        unmappedResult.Status.Should().BeFalse("fail-closed: không có khách sạn ⇒ không ghi");
        unmapped.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(0);
    }
}
