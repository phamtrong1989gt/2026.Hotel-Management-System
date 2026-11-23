using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (g) TẠO THEO DẢI (R-02-05-21…27): mã = tiền tố + (số bắt đầu + k × bước) đệm số 0; Xem trước KHÔNG ghi và phân loại Hợp lệ / Bỏ qua (mã đã có, không phân biệt hoa thường, kể cả Ngừng sử dụng) / Chặn (Order &gt; 9999, mã &gt; 50 ký tự, tầng không thuộc khu vực);
/// số lượng ≤ 1000; Tạo KIỂM LẠI ở máy chủ, có dòng Chặn ⇒ không tạo phòng nào; chỉ có Bỏ qua ⇒ tạo phần Hợp lệ, mỗi phòng một sự kiện <c>THEM_PHONG</c>, buồng phòng <c>Dirty</c>; gửi lại cùng dải an toàn.
/// </summary>
public sealed class RoomRangeTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static RoomRangeCommand Range(int zone, int floor, int type, string prefix = "A", int start = 1, int count = 5, int step = 1, int digits = 3)
        => new() { ZoneId = zone, FloorId = floor, RoomTypeId = type, Prefix = prefix, StartNumber = start, Count = count, Step = step, Digits = digits };

    [Fact]
    public async Task XemTruoc_MaTheoCongThuc_HopLeBoQuaChan_KhongGhi_OrderTuTangTuLonNhatCungTang()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "A001", order: 5);
        _rig.SeedRoom(1, zoneA, floorA, typeA, "a003", active: false, order: 2);   // phòng Ngừng sử dụng vẫn chiếm mã (không phân biệt hoa thường)

        var preview = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, start: 1, count: 5, step: 1));

        preview.Status.Should().BeTrue(preview.Message);
        preview.Data!.Items.Select(x => (x.Code, x.Order, x.Result, x.Reason)).Should().Equal(
            ("A001", 6, "SKIPPED", "Mã đã tồn tại"), ("A002", 7, "VALID", ""), ("A003", 8, "SKIPPED", "Mã đã tồn tại"), ("A004", 9, "VALID", ""), ("A005", 10, "VALID", ""));
        (preview.Data.ValidCount, preview.Data.SkippedCount, preview.Data.BlockedCount, preview.Data.CanCreate).Should().Be((3, 2, 0, true));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(2, "Xem trước KHÔNG ghi gì");

        var stepped = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, prefix: "P-", start: 8, count: 3, step: 5, digits: 2));
        stepped.Data!.Items.Select(x => x.Code).Should().Equal("P-08", "P-13", "P-18");
    }

    [Fact]
    public async Task XemTruoc_Chan_OrderVuot9999_MaQuaDai_TangKhongThuocKhuVuc_QuaTran1000()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "Z", order: 9998);
        var other = _rig.SeedZone(1, "KV2", "Khu 2");
        var otherFloor = _rig.SeedFloor(1, other, "T2", "Tang 2");

        var order = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, count: 4));
        order.Data!.Items.Select(x => (x.Order, x.Result)).Should().Equal([(9999, "VALID"), (10000, "BLOCKED"), (10001, "BLOCKED"), (10002, "BLOCKED")], "Order tự tăng vượt 9999 ⇒ dòng Chặn (R-02-05-23)");
        order.Data.Items[1].Reason.Should().Be("Thứ tự vượt 9999");
        order.Data.CanCreate.Should().BeFalse();

        var tooLong = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, prefix: new string('P', 40), count: 2, digits: 20));
        tooLong.Data!.Items.Should().OnlyContain(x => x.Result == "BLOCKED" && x.Reason.Contains("50"), "mã dài 60 ký tự ⇒ Chặn");

        var wrongFloor = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, otherFloor, typeA, count: 2));
        wrongFloor.Data!.Items.Should().OnlyContain(x => x.Result == "BLOCKED" && x.Reason == "Tầng không thuộc khu vực đã chọn");

        var big = await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, count: 1001));
        (big.Status, big.Field, big.Message).Should().Be((false, "Count", "Tối đa 1000 phòng mỗi lần"));
        (await _rig.Request(RoomServiceRig.Dept1).Service.PreviewRange(Range(zoneA, floorA, typeA, prefix: "R", start: 0, count: 1000, digits: 4))).Data!.Items.Should().HaveCount(1000, "1000 là mức tối đa cho phép");
    }

    [Fact]
    public async Task Tao_CoDongChan_KhongTaoPhongNao_ChiBoQua_TaoPhanHopLe_MoiPhongMotSuKien_DirtyVaSuDung_GuiLaiAnToan()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "Z", order: 9998);
        var blockedRequest = _rig.Request(RoomServiceRig.Dept1);
        var blocked = await blockedRequest.Service.CreateRange(Range(zoneA, floorA, typeA, count: 4));
        blocked.Status.Should().BeFalse("có dòng Chặn ⇒ chặn cả lệnh (R-02-05-26)");
        blocked.Message.Should().Be("Có 3 dòng bị chặn; không tạo phòng nào");
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1);
        blockedRequest.Events.Events.Should().BeEmpty();

        _rig.Execute("DELETE FROM \"Room\"");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "A002");
        var request = _rig.Request(RoomServiceRig.Dept1);
        var created = await request.Service.CreateRange(Range(zoneA, floorA, typeA, count: 3));
        created.Status.Should().BeTrue(created.Message + request.Errors);
        created.Data!.Items.Select(x => (x.Code, x.Result)).Should().Equal(("A001", "CREATED"), ("A002", "SKIPPED"), ("A003", "CREATED"));
        (created.Data.ValidCount, created.Data.SkippedCount, created.Data.BlockedCount).Should().Be((2, 1, 0));
        _rig.Rows("SELECT Code, HotelId, HousekeepingStatus, Status, \"Order\", CreatedUser FROM \"Room\" WHERE Code IN ('A001', 'A003') ORDER BY Code")
            .Should().Equal([$"A001|1|0|1|2|{RoomServiceRig.ActorId}", $"A003|1|0|1|4|{RoomServiceRig.ActorId}"], "buồng phòng Dirty (0), Sử dụng, Order tự tăng theo vị trí trong dải (lớn nhất cùng tầng + 1 + k)");
        request.Events.Events.Select(e => (e.ChangeType, e.BatchId)).Should().Equal([("THEM_PHONG", (int?)null), ("THEM_PHONG", (int?)null)], "mỗi phòng một EV-31, BatchId trống (R-02-05-27)");

        var again = await _rig.Request(RoomServiceRig.Dept1).Service.CreateRange(Range(zoneA, floorA, typeA, count: 3));
        again.Status.Should().BeTrue();
        again.Data!.Items.Should().OnlyContain(x => x.Result == "SKIPPED", "gửi lại cùng dải an toàn: mã đã có là Bỏ qua");
        (again.Data.ValidCount, again.Data.SkippedCount).Should().Be((0, 3));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(3);
    }

    [Fact]
    public async Task Tao_MotPhongVoRangBuocGiuaChung_KetQuaFAILED_PhongTruocVaSauVanCo_KhongPhongNaoBiHoanLai()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        // Mô phỏng «vỡ ràng buộc duy nhất giữa chừng» (một request khác chen mã): khi chèn A002, trigger chèn thêm một phòng mã A001 ĐÃ CÓ ⇒ SQLite ném UNIQUE (UX_Room_HotelId_Code)
        // ở đúng lần SaveChanges của phòng thứ 2 — phòng thứ nhất đã ghi xong, phòng thứ ba chưa ghi.
        _rig.Execute("""
            CREATE TRIGGER trg_race_a002 BEFORE INSERT ON "Room" WHEN NEW.Code = 'A002' BEGIN
              INSERT INTO "Room" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, "Order", Status, CreatedDate, CreatedUser)
              VALUES (NEW.HotelId, NEW.ZoneId, NEW.FloorId, NEW.RoomTypeId, 'A001', 0, 0, 1, NEW.CreatedDate, 0);
            END;
            """);

        var request = _rig.Request(RoomServiceRig.Dept1);
        var result = await request.Service.CreateRange(Range(zoneA, floorA, typeA, count: 3));

        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        result.Data!.Items.Select(x => (x.Code, x.Result, x.Reason)).Should().Equal(
            [("A001", "CREATED", ""), ("A002", "FAILED", "Mã đã tồn tại"), ("A003", "CREATED", "")],
            "phòng lỗi ghi ⇒ dòng Lỗi kèm lý do; phòng 1 và 3 vẫn được tạo (R-02-05-27) // " + request.Errors);
        (result.Data.ValidCount, result.Data.SkippedCount, result.Data.BlockedCount).Should().Be((2, 0, 1));
        _rig.Rows("SELECT Code FROM \"Room\" ORDER BY Code").Should().Equal("A001", "A003");
        request.Events.Events.Select(e => e.RoomId).Should().HaveCount(2, "chỉ hai phòng ghi thành công mới phát EV-31");
    }
}
