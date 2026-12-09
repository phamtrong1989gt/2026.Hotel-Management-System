using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// Vòng sửa sau review #30 (mục 2–7): lỗi bất ngờ của MỘT dòng ⇒ dòng Lỗi ERR-ROW, lô vẫn khép; lô kẹt «Đang chạy» quá hạn được Thử lại gỡ (Q2), lô đang chạy thật ⇒ BATCH_RUNNING; bảng lô DÙNG CHUNG — lô module khác
/// cùng RequestId không bị dùng lại / không lộ; dòng ngoài tập hiển thị ⇒ Bỏ qua NOT_FOUND; Thử lại thiếu giá trị đang hiện ⇒ ITEMS_INCOMPLETE; trần 1000 phòng ở máy chủ; Chọn tất cả cắt 1000 + cờ.
/// </summary>
public sealed class HousekeepingBatchRobustnessTests : IDisposable
{
    private readonly HousekeepingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private static HousekeepingBatchCommand Batch(string requestId, EHousekeepingStatus target, params (int Room, EHousekeepingStatus Expected)[] rooms) => new()
    {
        RequestId = requestId,
        TargetStatus = target,
        ExpectedDate = HousekeepingRig.Today,
        Items = rooms.Select(x => new HousekeepingBatchItemCommand { RoomId = x.Room, ExpectedHousekeepingStatus = x.Expected }).ToList(),
    };

    private int SeedBatch(string requestId, string operationType, byte status, string createdDate, string? updatedDate = null)
        => _rig.Base.SeedRaw("BatchOperation", ("HotelId", 1), ("OperationType", operationType), ("Status", status), ("RequestId", requestId),
            ("ExpectedDate", HousekeepingRig.Text(HousekeepingRig.Today)), ("CreatedDate", createdDate), ("CreatedUser", 0), ("UpdatedDate", updatedDate));

    private void SeedItem(int batchId, int itemNo, int roomId, byte result = 0, string? code = null)
        => _rig.Base.SeedRaw("BatchOperationItem", ("BatchId", batchId), ("ItemNo", itemNo), ("TargetId", roomId), ("Result", result), ("ResultCode", code));

    [Fact]
    public async Task LoiBatNgoMotDong_DongLoiErrRow_CacDongKhacVanChay_LoKhongKetDangChay()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var rowLock = new ScriptedHousekeepingRowLock();
        rowLock.Broken.Add(a);
        var res = await _rig.Request(HousekeepingRig.Dept1, rowLock).Service.BatchUpdate(Batch("rq-row", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue();
        res.Data.Items.Select(x => $"{x.RoomCode} {x.Result} {x.ResultCode}").Should().Equal("101 Error ERR-ROW", "102 Processed ");
        _rig.Base.Rows("SELECT Status FROM \"BatchOperation\"").Should().Equal(["3"], "lô KHÉP (Hoàn tất có lỗi), không kẹt Đang chạy");
        _rig.Status(b).Should().Be(2);
    }

    [Fact]
    public async Task LoKetDangChayQuaHan_ThuLaiGoDuoc_LoDangChayThat_BatchRunning()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var stale = SeedBatch("rq-stale", HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Clean), 1, "2026-01-01 00:00:00");
        SeedItem(stale, 1, a);
        var live = SeedBatch("rq-live", HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Clean), 1, "2099-01-01 00:00:00");
        SeedItem(live, 1, a);

        var busy = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand
        {
            RequestId = "rt-live", BatchRequestId = "rq-live",
            Items = [new HousekeepingBatchRowCommand { BatchId = live, ItemNo = 1, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }],
        });
        busy.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning, "lô còn nhịp ⇒ không chạy song song");

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand
        {
            RequestId = "rt-stale", BatchRequestId = "rq-stale",
            Items = [new HousekeepingBatchRowCommand { BatchId = stale, ItemNo = 1, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }],
        });
        res.Status.Should().BeTrue(res.Message);
        res.Data.Items.Should().ContainSingle().Which.Result.Should().Be(EBatchItemResult.Processed, "lô kẹt quá hạn được gỡ rồi chạy lại dòng (Q2)");
        _rig.Status(a).Should().Be(2);
    }

    [Fact]
    public async Task BangDungChung_LoModuleKhacCungRequestId_KhongDungLai_KhongLo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var foreign = SeedBatch("rq-x", "CustomerAnonymize", 2, "2026-01-01 00:00:00");
        SeedItem(foreign, 1, 999, 1);

        (await _rig.Request(HousekeepingRig.Dept1).Service.GetBatch(new HousekeepingBatchQueryCommand { RequestId = "rq-x" })).Status.Should().BeFalse("GetBatch không lộ lô của module khác");
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-x", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty)));
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict);
        _rig.Status(a).Should().Be(0);
        _rig.Base.Rows("SELECT OperationType, Status FROM \"BatchOperation\"").Should().Equal(["CustomerAnonymize|2"], "lô của module khác giữ nguyên, không lô mới");
    }

    [Fact]
    public async Task DongNgoaiTapHienThi_BoQuaNotFound()
    {
        var spaZone = _rig.Base.SeedZone(1, "SPA", "Khu Spa", type: 2);
        var spaRoom = _rig.Base.SeedRoom(1, spaZone, _rig.Base.SeedFloor(1, spaZone, "S1", "Tầng spa"), _rig.Base.SeedRoomType(1, "SPAT", "Phòng spa"), "S01");
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-spa", EHousekeepingStatus.Clean, (spaRoom, EHousekeepingStatus.Dirty)));

        res.Data.Items.Should().ContainSingle().Which.ResultCode.Should().Be(HousekeepingRules.CodeNotFound, "phòng khu vực không phải Hotel nằm ngoài tập hiển thị (R-05-03-6)");
        _rig.Status(spaRoom).Should().Be(0);
    }

    [Fact]
    public async Task ThuLaiThieuGiaTriDangHien_ItemsIncomplete_KhongGhi()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(a, 1);
        var first = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-inc", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty)));
        first.Data.ErrorCount.Should().Be(1);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand { RequestId = "rt-inc", BatchRequestId = "rq-inc" });
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeItemsIncomplete, "KHÔNG lấy giá trị đang lưu làm mong đợi");
        _rig.Status(a).Should().Be(1);
    }

    [Fact]
    public async Task TranNghinPhongOMayChu()
    {
        var command = Batch("rq-big", EHousekeepingStatus.Clean, Enumerable.Range(1, 1001).Select(i => (i, EHousekeepingStatus.Dirty)).ToArray());
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(command);
        res.Status.Should().BeFalse();
        res.Message.Should().Be(HousekeepingRules.MsgItemsTooMany);
        _rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
    }

    [Fact]
    public async Task ChonTatCa_Cat1000_CoCoBiCat()
    {
        var a = _rig.SeedRoom(1, "A", "0000");
        _rig.Base.Execute("WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 1000) "
            + "INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) "
            + $"SELECT HotelId, ZoneId, FloorId, RoomTypeId, printf('%04d', i), 0, 1, 1, CreatedDate, 0 FROM \"Room\", n WHERE Id = {a}");

        var all = await _rig.Request(HousekeepingRig.Dept1).Service.SelectAll(new HousekeepingSearchPagedCommand());
        all.Data.Truncated.Should().BeTrue("1001 phòng khớp ⇒ cắt 1000 và báo");
        all.Data.Rooms.Should().HaveCount(1000);
        all.Data.Rooms[0].Code.Should().Be("0000");

        var few = await _rig.Request(HousekeepingRig.Dept1).Service.SelectAll(new HousekeepingSearchPagedCommand { Code = "0999" });
        few.Data.Truncated.Should().BeFalse();
        few.Data.Rooms.Select(x => x.Code).Should().Equal("0999");
    }
}
