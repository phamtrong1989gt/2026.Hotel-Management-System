using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// Bảng tham chiếu DC-12 thứ tám của Phòng — <c>BatchOperationItem</c> (R-02-05-14, phiếu 2026-12-09): dòng của lô BUỒNG PHÒNG (<c>BatchOperation.OperationType</c> bắt đầu «HousekeepingStatus.», <c>TargetId</c> = Id phòng) được đếm và chặn Xoá;
/// dòng của lô LOẠI KHÁC (Folio · Xoá khách · Nhập đặt phòng — <c>TargetId</c> là Id phòng-đơn / khách) mà Id TRÙNG Id phòng thì KHÔNG tính. Kiểm cả repository (<c>CountByRoomAsync</c>) lẫn đường dịch vụ (Xoá, CountReferences, CountReferencesBatch).
/// </summary>
public sealed class RoomBatchItemReferenceTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    /// <summary>Loại thao tác của lô KHÔNG phải Buồng phòng — lấy từ mã nguồn thật (Folio ghi theo phòng-đơn, Xoá khách theo khách, Nhập danh sách khách theo khách / phòng-đơn) + một chuỗi chỉ CHỨA (không BẮT ĐẦU bằng) tiền tố Buồng phòng.</summary>
    public static TheoryData<string> OtherBatchTypes => new()
    {
        FolioRules.OperationRoomCharge,
        FolioRules.OperationServiceByRoom,
        CustomerErasureRules.OperationAnonymize,
        ReservationBatchRules.TypeCode(EReservationBatchOperation.ImportGuests),
        ReservationBatchRules.TypeCode(EReservationBatchOperation.CheckIn),
        "OLD_" + HousekeepingRules.OperationTypePrefix + "2",
    };

    [Fact]
    public async Task PhongChiCoDongLoBuongPhong_DuocDem_XoaBiChan_ConPhongKhongCoDongLoVanXoaDuoc()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var used = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101");
        var free = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "102");
        _rig.SeedHousekeepingBatchRow(1, used);

        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(used)).Data!.Select(x => (x.TableName, x.Count))
            .Should().Equal([(RoomReferenceCounts.TableBatchOperationItem, 1)], "chỉ có dòng lô Buồng phòng ⇒ bảng BatchOperationItem được đếm");

        var blocked = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(used);
        (blocked.Status, blocked.Message).Should().Be((false, "Không thể xoá vì đã có 1 bản ghi khác sử dụng"), "R-02-05-14: dòng lô cập nhật buồng phòng chặn xoá thật");
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {used}").Should().Be(1, "giữ bản ghi");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperationItem\"").Should().Be(1, "dòng lô không bị đụng");

        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(free)).Data.Should().BeEmpty();
        var removed = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(free);
        removed.Status.Should().BeTrue(removed.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {free}").Should().Be(0, "phòng không có dòng lô vẫn xoá được");
    }

    [Theory]
    [MemberData(nameof(OtherBatchTypes))]
    public async Task VaChamId_DongLoLoaiKhacCoTargetIdTrungIdPhong_KhongTinh_PhongVanXoaDuoc(string otherOperationType)
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101");
        var otherBatch = _rig.SeedBatch(1, otherOperationType);
        _rig.SeedBatchItem(otherBatch, 1, room);   // TargetId = Id phòng nhưng là Id phòng-đơn / khách của lô loại khác

        var request = _rig.Request(RoomServiceRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        (await new BatchOperationItemRepository(request.Db, cache).CountByRoomAsync([room], HousekeepingRules.OperationTypePrefix)).Should().BeEmpty($"lô «{otherOperationType}» không phải Buồng phòng ⇒ không đếm theo TargetId trần");
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(room)).Data.Should().BeEmpty();

        var removed = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room);
        removed.Status.Should().BeTrue("Id trùng của lô khác loại KHÔNG được chặn nhầm: " + removed.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {room}").Should().Be(0);
    }

    [Fact]
    public async Task NhieuDongNhieuLoCungPhong_DemDung_HaiPhongMotLanGoiDemTach_BoQuaLoLoaiKhacTrungId_CungDuongLoBatThuong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "102");
        var r3 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "103");

        var batchClean = _rig.SeedBatch(1, HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Clean));   // hậu tố SỐ (bản hiện hành)
        var batchDirty = _rig.SeedBatch(1, HousekeepingRules.OperationTypePrefix + nameof(EHousekeepingStatus.Dirty));   // hậu tố TÊN (lô cũ đã lưu theo tên — decisions #3)
        var batchFolio = _rig.SeedBatch(1, FolioRules.OperationRoomCharge);
        _rig.SeedBatchItem(batchClean, 1, r1);
        _rig.SeedBatchItem(batchClean, 2, r1);
        _rig.SeedBatchItem(batchClean, 3, r1);
        _rig.SeedBatchItem(batchClean, 4, r2);
        _rig.SeedBatchItem(batchDirty, 1, r1);
        _rig.SeedBatchItem(batchFolio, 1, r1);   // nhiễu: lô Folio trùng Id r1 / r2 / r3
        _rig.SeedBatchItem(batchFolio, 2, r2);
        _rig.SeedBatchItem(batchFolio, 3, r3);

        var request = _rig.Request(RoomServiceRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new BatchOperationItemRepository(request.Db, cache);
        var prefix = HousekeepingRules.OperationTypePrefix;
        var counts = await repository.CountByRoomAsync([r1, r2, r3, r1], prefix);
        counts.Should().BeEquivalentTo(new Dictionary<int, int> { [r1] = 4, [r2] = 1 }, "r1: 3 dòng lô Clean + 1 dòng lô Dirty; r2: 1 dòng; r3 chỉ có dòng Folio ⇒ vắng mặt; đầu vào có Id lặp (r1 hai lần) vẫn cho số đếm đúng");
        (await repository.CountByRoomAsync([r1], prefix)).Should().BeEquivalentTo(new Dictionary<int, int> { [r1] = 4 }, "chỉ hỏi r1 ⇒ từ điển CHỈ có r1 dù r2 cũng có dòng lô Buồng phòng (điều kiện TargetId IN (…) của câu GROUP BY)");
        (await repository.CountByRoomAsync([r1, r2, r3], FolioRules.OperationRoomCharge)).Should().BeEquivalentTo(new Dictionary<int, int> { [r1] = 1, [r2] = 1, [r3] = 1 }, "tiền tố là THAM SỐ của nơi gọi: lô Folio đếm được khi hỏi đúng tiền tố Folio, lô Buồng phòng thì không lẫn vào");

        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r1)).Data!.Select(x => (x.TableName, x.Count)).Should().Equal([("BatchOperationItem", 4)]);
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r2)).Data!.Select(x => (x.TableName, x.Count)).Should().Equal([("BatchOperationItem", 1)]);
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r3)).Data.Should().BeEmpty();

        var batch = await _rig.Request(RoomServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [r1, r2, r3] });
        batch.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal([(r1, "101", 4), (r2, "102", 1)], "hộp xác nhận hàng loạt thấy bảng mới, phòng r3 không tham chiếu bị lược");
        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(r1)).Message.Should().Be("Không thể xoá vì đã có 4 bản ghi khác sử dụng");
        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(r3)).Status.Should().BeTrue("r3 chỉ có dòng lô Folio trùng Id ⇒ xoá được");
    }

    [Fact]
    public async Task TapPhongRong_TraTuDienRong_DuBangDangCoDongLoBuongPhong_ConDanhSachNullThiNem()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101");
        _rig.SeedHousekeepingBatchRow(1, room);   // bảng CÓ dòng lô Buồng phòng — tập phòng rỗng vẫn không được trả gì

        var request = _rig.Request(RoomServiceRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new BatchOperationItemRepository(request.Db, cache);
        var prefix = HousekeepingRules.OperationTypePrefix;

        (await repository.CountByRoomAsync([], prefix)).Should().BeEmpty("tập phòng rỗng ⇒ từ điển rỗng dù bảng có dòng lô");
        (await repository.CountByRoomAsync([room], prefix)).Should().BeEquivalentTo(new Dictionary<int, int> { [room] = 1 }, "đối chứng: cùng dữ liệu, hỏi đúng phòng thì có số đếm");
        var nullIds = async () => await repository.CountByRoomAsync(null!, prefix);
        await nullIds.Should().ThrowAsync<ArgumentNullException>("danh sách Id null là lỗi đối số");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TienToNullRongHoacKhoangTrang_NemArgumentException_KeCaKhiTapRong_KhongDeLikeDemHetMoiLo(string? prefix)
    {
        var request = _rig.Request(RoomServiceRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new BatchOperationItemRepository(request.Db, cache);

        var withRooms = async () => await repository.CountByRoomAsync([1, 2], prefix!);
        await withRooms.Should().ThrowAsync<ArgumentException>("tiền tố trống sẽ thành LIKE '%' đếm cả lô loại khác — phải bị từ chối");
        var emptyRooms = async () => await repository.CountByRoomAsync([], prefix!);
        await emptyRooms.Should().ThrowAsync<ArgumentException>("kiểm tiền tố TRƯỚC khi xét tập rỗng — đối số sai không được lọt qua chỉ vì tập phòng rỗng");
    }

    [Fact]
    public async Task LoBuongPhongCuaKhachSanKhac_CoTargetIdTrungIdPhong_KhongTinh_ChiLoCuaKhachSanCuaYeuCauDuocDem()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101");
        var housekeepingType = HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Clean);
        _rig.SeedBatchItem(_rig.SeedBatch(2, housekeepingType), 1, room);   // lô Buồng phòng CỦA KHÁCH SẠN 2 trỏ Id trùng phòng của khách sạn 1 (không thể có trong dữ liệu thật; bộ lọc khách sạn của DbContext vẫn phải loại)

        var request = _rig.Request(RoomServiceRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new BatchOperationItemRepository(request.Db, cache);
        (await repository.CountByRoomAsync([room], HousekeepingRules.OperationTypePrefix)).Should().BeEmpty("lô của khách sạn 2 ngoài phạm vi của yêu cầu khách sạn 1");
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(room)).Data.Should().BeEmpty();

        _rig.SeedHousekeepingBatchRow(1, room);   // thêm một dòng của lô khách sạn 1 ⇒ chỉ dòng này được tính
        var after = _rig.Request(RoomServiceRig.Dept1);
        (await new BatchOperationItemRepository(after.Db, cache).CountByRoomAsync([room], HousekeepingRules.OperationTypePrefix)).Should().BeEquivalentTo(new Dictionary<int, int> { [room] = 1 });
    }
}
