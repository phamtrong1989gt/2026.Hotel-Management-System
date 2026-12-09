using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;
using PTCore.Modules.AuditLog.Domain;
using PTCore.Modules.AuditLog.Persistence;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// RequestId của lệnh lô đã dùng cho NỘI DUNG khác (F-05-03 R-05-03-20; dev «làm 4 điểm backlog» 2026-12-09, điểm 2): đích hoặc tập phòng khác lô đã lưu ⇒ REQUEST_ID_CONFLICT, không ghi gì, lô cũ nguyên vẹn (đọc lại ảnh chụp,
/// không chỉ nhìn mã trả về); cùng nội dung khác thứ tự / khác ngày / khác giá trị mong đợi ⇒ KHÔNG xung đột (phát lại như cũ). Cùng cách cho mã của lệnh Thử lại / Tiếp tục. Thêm điểm 1: dòng tóm tắt lô nằm trong phạm vi nút «Lịch sử» của màn.
/// </summary>
public sealed class HousekeepingBatchConflictTests : IDisposable
{
    private readonly HousekeepingRig _rig = new(batchSize: 2);

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private static HousekeepingBatchCommand Batch(string requestId, EHousekeepingStatus target, params (int Room, EHousekeepingStatus Expected)[] rooms) => new()
    {
        RequestId = requestId,
        TargetStatus = target,
        ExpectedDate = HousekeepingRig.Today,
        Items = rooms.Select(x => new HousekeepingBatchItemCommand { RoomId = x.Room, ExpectedHousekeepingStatus = x.Expected }).ToList(),
    };

    [Fact]
    public async Task CungMaKhacDich_Conflict_LoCuNguyenVen()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        (await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-c", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)))).Status.Should().BeTrue();
        var before = _rig.BatchSnapshot();
        var rooms = (_rig.Housekeeping(a), _rig.Housekeeping(b));

        var other = _rig.Request(HousekeepingRig.Dept1);
        var res = await other.Service.BatchUpdate(Batch("rq-c", EHousekeepingStatus.Inspected, (a, EHousekeepingStatus.Clean), (b, EHousekeepingStatus.Clean)));

        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict);
        res.Message.Should().Be(HousekeepingRules.MsgRequestIdConflict);
        _rig.BatchSnapshot().Should().Equal(before, "không ghi gì: lô, dòng, mã đã lưu, nhật ký đều nguyên");
        (_rig.Housekeeping(a), _rig.Housekeeping(b)).Should().Be(rooms, "phòng không bị đặt sang đích mới");
        other.Events.Events.Should().BeEmpty();
        var stored = await _rig.Request(HousekeepingRig.Dept1).Service.GetBatch(new HousekeepingBatchQueryCommand { RequestId = "rq-c" });
        stored.Data.Batches.Should().ContainSingle().Which.TargetStatus.Should().Be(EHousekeepingStatus.Clean, "lô cũ vẫn là đích cũ");
    }

    [Theory]
    [InlineData("them")]
    [InlineData("bot")]
    [InlineData("thay")]
    public async Task CungMaKhacTapPhong_ThemBotThayMotPhong_Conflict(string change)
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        (await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-s", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)))).Status.Should().BeTrue();
        var before = _rig.BatchSnapshot();

        var rooms = change switch
        {
            "them" => new[] { (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty) },
            "bot" => new[] { (a, EHousekeepingStatus.Dirty) },
            _ => new[] { (a, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty) },
        };
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-s", EHousekeepingStatus.Clean, rooms));

        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict);
        _rig.BatchSnapshot().Should().Equal(before, "không thêm / bớt dòng, không đụng lô cũ");
        _rig.Status(c).Should().Be(0, "phòng ngoài lô cũ không bị ghi");
    }

    [Fact]
    public async Task CungNoiDungKhacThuTuKhacNgayKhacGiaTriMongDoi_KhongConflict_PhatLaiNhuCu()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        (await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-r", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)))).Status.Should().BeTrue();
        _rig.SetHousekeeping(a, 3);   // sau đó người khác đổi: phát lại KHÔNG được chạy lại

        var replay = Batch("rq-r", EHousekeepingStatus.Clean, (b, EHousekeepingStatus.Cleaning), (a, EHousekeepingStatus.Inspected));   // đảo thứ tự, giá trị mong đợi khác
        replay.ExpectedDate = HousekeepingRig.Today.AddDays(1);                                                                          // ngày khác
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(replay);

        res.Status.Should().BeTrue(res.Message);
        res.Data.ResultCode.Should().Be(CommandRequestGuard.CodeDuplicate);
        res.Data.IsDuplicate.Should().BeTrue();
        _rig.Status(a).Should().Be(3, "phát lại hợp lệ không chạy lại dòng đã có kết quả");
        _rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(1);
    }

    [Fact]
    public async Task LoNhieuPhan_PhatLaiHopLe_KhongConflict_KhacTapPhongOPhanSau_Conflict()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");   // CF-10 = 2 ⇒ lô 1 = {101, 102}, lô 2 = {103}
        var d = _rig.SeedSibling(1, a, "104");
        var first = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-m", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty)));
        first.Data.Batches.Should().HaveCount(2);
        var before = _rig.BatchSnapshot();

        var again = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-m", EHousekeepingStatus.Clean, (c, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (a, EHousekeepingStatus.Dirty)));
        again.Status.Should().BeTrue(again.Message);
        again.Data.ResultCode.Should().Be(CommandRequestGuard.CodeDuplicate, "cùng tập phòng trải trên hai lô, khác thứ tự ⇒ phát lại");

        foreach (var rooms in new[]
        {
            new[] { (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty) },                                                        // thiếu phòng của lô 2
            new[] { (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (d, EHousekeepingStatus.Dirty) },                        // thay phòng của lô 2
            new[] { (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty), (d, EHousekeepingStatus.Dirty) },   // thêm một phòng
        })
        {
            var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-m", EHousekeepingStatus.Clean, rooms));
            res.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict, string.Join(",", rooms.Select(x => x.Item1)));
        }
        _rig.BatchSnapshot().Should().Equal(before);
        _rig.Status(d).Should().Be(0);
    }

    [Fact]
    public async Task SauTiepTuc_NgayCuaLoDoi_PhatLaiCungNoiDung_KhongConflict()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var next = HousekeepingRig.Today.AddDays(1);
        var first = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(n => n == 0 ? HousekeepingRig.Today : next)).Service
            .BatchUpdate(Batch("rq-t", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty)));
        first.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrDay);
        var shown = first.Data.Items.Where(x => x.ResultCode == HousekeepingRules.CodeErrDay)
            .Select(x => new HousekeepingBatchRowCommand { BatchId = x.BatchId, ItemNo = x.ItemNo, ExpectedHousekeepingStatus = x.CurrentStatus }).ToList();
        var resumed = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-t", BatchRequestId = "rq-t", ExpectedDate = next, Items = shown });
        resumed.Status.Should().BeTrue(resumed.Message);
        resumed.Data.Batches.Should().OnlyContain(x => x.ExpectedDate == next, "«Tiếp tục» đã đổi ngày của lô");
        var before = _rig.BatchSnapshot();

        var res = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchUpdate(Batch("rq-t", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty)));   // ngày của lệnh = ngày ban đầu, ngày của lô = ngày mới

        res.Status.Should().BeTrue(res.Message);
        res.Data.ResultCode.Should().NotBe(HousekeepingRules.CodeRequestIdConflict, "ngày KHÔNG nằm trong thứ được so");
        res.Data.Items.Select(x => x.Result).Should().OnlyContain(x => x == EBatchItemResult.Processed);
        static IEnumerable<string> BatchesAndItems(IEnumerable<string> snapshot) => snapshot.Where(x => x.StartsWith("B|", StringComparison.Ordinal) || x.StartsWith("I|", StringComparison.Ordinal));
        BatchesAndItems(_rig.BatchSnapshot()).Should().Equal(BatchesAndItems(before), "không lô mới, lô và dòng nguyên (ngày của lô vẫn là ngày «Tiếp tục»)");
    }

    [Fact]
    public async Task MaCuaThuLai_DaDungChoLoKhac_Conflict_LoKiaNguyenVen()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var d = _rig.SeedSibling(1, a, "104");
        _rig.SetHousekeeping(b, 1);
        _rig.SetHousekeeping(d, 1);   // mỗi lô có một dòng ERR-STATE
        var one = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-1", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)));
        var two = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-2", EHousekeepingStatus.Clean, (c, EHousekeepingStatus.Dirty), (d, EHousekeepingStatus.Dirty)));
        var retryOne = new HousekeepingBatchRetryCommand
        {
            RequestId = "rt-x", BatchRequestId = "rq-1",
            Items = [new HousekeepingBatchRowCommand { BatchId = one.Data.Batches.Single().BatchId, ItemNo = 2, ExpectedHousekeepingStatus = EHousekeepingStatus.Cleaning }],
        };
        (await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(retryOne)).Status.Should().BeTrue();
        var before = _rig.BatchSnapshot();

        var sameAgain = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(retryOne);
        sameAgain.Data.ResultCode.Should().Be(CommandRequestGuard.CodeDuplicate, "cùng mã, cùng lô gốc ⇒ phát lại hợp lệ");

        var other = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand
        {
            RequestId = "rt-x", BatchRequestId = "rq-2",
            Items = [new HousekeepingBatchRowCommand { BatchId = two.Data.Batches.Single().BatchId, ItemNo = 2, ExpectedHousekeepingStatus = EHousekeepingStatus.Cleaning }],
        });
        other.Status.Should().BeFalse();
        other.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict, "mã Thử lại đã dùng cho lô gốc khác");
        _rig.Status(d).Should().Be(1, "dòng lỗi của lô kia KHÔNG chạy");
        _rig.BatchSnapshot().Should().Equal(before);

        var asBatch = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rt-x", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty)));
        asBatch.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict, "mã đã lưu cho lệnh khác không được nhận làm mã lô mới");
        _rig.BatchSnapshot().Should().Equal(before);
    }

    [Fact]
    public async Task MaCuaTiepTuc_DaDungChoLoKhac_Conflict_LoKiaNguyenVen()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var d = _rig.SeedSibling(1, a, "104");
        var next = HousekeepingRig.Today.AddDays(1);
        ScriptedTimeSystemView StopsAfterFirst() => new(n => n == 0 ? HousekeepingRig.Today : next);   // dòng 1 cùng ngày, từ dòng 2 ngày đã đổi
        var one = await _rig.Request(HousekeepingRig.Dept1, timeSystem: StopsAfterFirst()).Service.BatchUpdate(Batch("rq-1", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)));
        var two = await _rig.Request(HousekeepingRig.Dept1, timeSystem: StopsAfterFirst()).Service.BatchUpdate(Batch("rq-2", EHousekeepingStatus.Clean, (c, EHousekeepingStatus.Dirty), (d, EHousekeepingStatus.Dirty)));
        static List<HousekeepingBatchRowCommand> Shown(App.Modules.PMS.Application.DTO.HousekeepingBatchResultDTO table) => table.Items.Where(x => x.ResultCode == HousekeepingRules.CodeErrDay)
            .Select(x => new HousekeepingBatchRowCommand { BatchId = x.BatchId, ItemNo = x.ItemNo, ExpectedHousekeepingStatus = x.CurrentStatus }).ToList();
        (await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-x", BatchRequestId = "rq-1", ExpectedDate = next, Items = Shown(one.Data) })).Status.Should().BeTrue();
        var before = _rig.BatchSnapshot();

        var other = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-x", BatchRequestId = "rq-2", ExpectedDate = next, Items = Shown(two.Data) });

        other.Status.Should().BeFalse();
        other.Data.ResultCode.Should().Be(HousekeepingRules.CodeRequestIdConflict);
        _rig.Status(d).Should().Be(0, "dòng «Chưa xử lý (ERR-DAY)» của lô kia KHÔNG chạy");
        _rig.BatchSnapshot().Should().Equal(before);
    }

    [Fact]
    public async Task DongTomTatLo_NamTrongPhamViLichSuCuaMan_KhongLanVaoLichSuMotPhong_VaKhongPhaDongCu()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var req = _rig.Request(HousekeepingRig.Dept1);
        var res = await req.Service.BatchUpdate(Batch("rq-h", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty)));
        var batchIds = res.Data.Batches.Select(x => x.BatchId).ToList();
        batchIds.Should().HaveCount(2);

        // Phạm vi «Lịch sử» của màn = [moduleName] = ["Housekeeping"] (base-main-module.historyObjectNames) — lọc bằng ĐÚNG bộ lọc của lõi.
        var inScope = req.Db.Set<Log>().Where(LogObjectScope.Build(LogObjectScope.Parse("Housekeeping"))!).ToList();
        var summaries = inScope.Where(x => x.Action.Contains(": lô rq-h", StringComparison.Ordinal)).ToList();
        summaries.Should().HaveCount(2, "mỗi lô một dòng tóm tắt hiện trong «Lịch sử» của màn (UI-05-03-9)");
        summaries.Select(x => x.ObjectId).Should().BeEquivalentTo(batchIds.Select(HousekeepingRules.BatchLogId));
        summaries.Should().OnlyContain(x => x.Object == "Housekeeping" && x.Action.Contains("Đã xử lý", StringComparison.Ordinal));
        inScope.Count(x => x.Action.StartsWith("UpdateHousekeeping: phòng", StringComparison.Ordinal)).Should().Be(3, "dòng đổi giá trị theo phòng vẫn nguyên (R-05-03-35)");

        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Object = 'BatchOperation'").Should().Be(0, "đối tượng BatchOperation là của mọi module dùng bảng lô — không ghi nữa, không đưa vào phạm vi Lịch sử");
        foreach (var id in batchIds.Concat([a, b, c]))
            _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Object = 'Housekeeping' AND ObjectId = '{id}' AND Action LIKE '%: lô %'").Should().Be(0, "lịch sử MỘT phòng (Housekeeping + Id phòng) không lẫn dòng tóm tắt của lô có Id trùng");
    }
}
