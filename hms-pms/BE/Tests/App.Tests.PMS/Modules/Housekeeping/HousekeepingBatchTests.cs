using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HÀNH VI lô buồng phòng (BatchUpdate / BatchRetry / BatchResume / GetBatch — F-05-03 R-05-03-15…23; SM-09, DC-13; A-117 mục 6): một dòng lỗi không phá lô, chia lô CF-10 theo mã tăng dần,
/// RequestId lô (gửi lại ⇒ ERR-DUP, không ghi lần hai), ERR-DAY dừng lô rồi Tiếp tục, Thử lại chỉ dòng Lỗi trong CHÍNH lô, ERR-BUSY không dừng lô, IDOR khách sạn khác không tạo lô.
/// </summary>
public sealed class HousekeepingBatchTests : IDisposable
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
    public async Task MotDongLoiKhongPhaLo_KetQuaTungDong_TrangThaiCuoi_EV16CoBatchId_EV26_NhatKyTomTat()
    {
        var a = _rig.SeedRoom(1, "A", "103");
        var b = _rig.SeedSibling(1, a, "101");                 // ERR-STATE (người khác đã đổi sang Cleaning)
        var c = _rig.SeedSibling(1, a, "102", active: false);  // ngừng sử dụng ⇒ Bỏ qua
        var d = _rig.SeedSibling(1, a, "104");                 // đã ở đích ⇒ Bỏ qua NO_CHANGE
        _rig.SetHousekeeping(b, 1);
        _rig.SetHousekeeping(d, 2, "giữ");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var res = await req.Service.BatchUpdate(Batch("rq-1", EHousekeepingStatus.Clean,
            (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty), (d, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(req.Errors);
        res.Data.Items.Select(x => $"{x.BatchNo}.{x.ItemNo} {x.RoomCode} {x.Result} {x.ResultCode}").Should().Equal(
            "1.1 101 Error ERR-STATE",
            "1.2 102 Skipped ROOM_INACTIVE",
            "2.1 103 Processed ",
            "2.2 104 Skipped NO_CHANGE");
        res.Data.Items.Single(x => x.RoomCode == "101").CurrentStatus.Should().Be(EHousekeepingStatus.Cleaning, "cột «Trạng thái hiện tại» cho dòng ERR-STATE (UI-05-03-7)");
        (res.Data.ProcessedCount, res.Data.SkippedCount, res.Data.ErrorCount, res.Data.NotProcessedCount).Should().Be((1, 2, 1, 0));
        res.Data.Batches.Select(x => x.Status).Should().Equal(EBatchStatus.CompletedWithErrors, EBatchStatus.Completed);
        _rig.Status(a).Should().Be(2);
        _rig.Status(b).Should().Be(1, "dòng ERR-STATE không ghi");
        _rig.Housekeeping(d).Should().StartWith("2|giữ|", "lô KHÔNG đổi ghi chú (R-05-03-16)");
        _rig.Base.Rows("SELECT RequestId, OperationType, Status FROM \"BatchOperation\" ORDER BY BatchId").Should().Equal("rq-1|HousekeepingStatus.2|3", "rq-1#2|HousekeepingStatus.2|2");
        req.Events.StatusChanges.Should().ContainSingle().Which.BatchId.Should().Be(res.Data.Batches[1].BatchId, "EV-16 mang BatchId (R-05-03-11)");
        req.Events.BatchFinishes.Should().HaveCount(2, "mỗi lô sang trạng thái cuối phát MỘT EV-26 (R-05-03-19)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Object = 'Housekeeping' AND ObjectId LIKE 'BatchOperation:%'").Should().Be(2, "mỗi lô một dòng tóm tắt (R-05-03-35) dưới đối tượng của màn Buồng phòng để «Lịch sử» thấy (UI-05-03-9)");
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ErrDup_KhongTaoLoMoi_KhongGhiLanHai()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var first = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-dup", EHousekeepingStatus.Inspected, (a, EHousekeepingStatus.Dirty)));
        first.Status.Should().BeTrue();
        _rig.SetHousekeeping(a, 1);   // sau đó người khác đổi

        var again = _rig.Request(HousekeepingRig.Dept1);
        var res = await again.Service.BatchUpdate(Batch("rq-dup", EHousekeepingStatus.Inspected, (a, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue();
        res.Data.IsDuplicate.Should().BeTrue();
        res.Data.ResultCode.Should().Be(CommandRequestGuard.CodeDuplicate);
        res.Data.Items.Should().ContainSingle().Which.Result.Should().Be(EBatchItemResult.Processed, "trả bảng kết quả hiện có");
        _rig.Status(a).Should().Be(1, "KHÔNG chạy lại (R-05-03-20)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(1);
        again.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task DongNgayGiuaChung_ErrDay_DungLo_KhongLuuRequestId_TiepTuc_ChayChiDongChuaXuLy()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var next = HousekeepingRig.Today.AddDays(1);
        var view = new ScriptedTimeSystemView(n => n == 0 ? HousekeepingRig.Today : next);   // dòng 1 cùng ngày, từ dòng 2 ngày đã đổi
        var req = _rig.Request(HousekeepingRig.Dept1, timeSystem: view);

        var res = await req.Service.BatchUpdate(Batch("rq-day", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty), (c, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(req.Errors);
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrDay);
        res.Data.Items.Select(x => $"{x.RoomCode} {x.Result} {x.ResultCode}").Should().Equal("101 Processed ", "102 NotProcessed ERR-DAY", "103 NotProcessed ERR-DAY");
        res.Data.Batches.Should().OnlyContain(x => x.Status == EBatchStatus.StoppedByDayError, "kể cả lô con chưa chạy (R-05-03-21)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0, "ERR-DAY không lưu theo RequestId (R-05-03-18)");
        _rig.Status(b).Should().Be(0);

        // Tiếp tục với ngày CŨ ⇒ từ chối ERR-DAY, không đổi gì.
        var stale = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-0", BatchRequestId = "rq-day", ExpectedDate = HousekeepingRig.Today });
        stale.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrDay);
        _rig.Status(b).Should().Be(0);

        var resume = _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next));
        var incomplete = await _rig.Request(HousekeepingRig.Dept1, timeSystem: new ScriptedTimeSystemView(_ => next)).Service
            .BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-x", BatchRequestId = "rq-day", ExpectedDate = next });
        incomplete.Data.ResultCode.Should().Be(HousekeepingRules.CodeItemsIncomplete, "Tiếp tục phải mang giá trị đang hiện của MỌI dòng ERR-DAY (review #30 mục 5)");
        _rig.Status(b).Should().Be(0);

        var shown = res.Data.Items.Where(x => x.ResultCode == HousekeepingRules.CodeErrDay)
            .Select(x => new HousekeepingBatchRowCommand { BatchId = x.BatchId, ItemNo = x.ItemNo, ExpectedHousekeepingStatus = x.CurrentStatus }).ToList();
        var done = await resume.Service.BatchResume(new HousekeepingBatchResumeCommand { RequestId = "rs-1", BatchRequestId = "rq-day", ExpectedDate = next, Items = shown });

        done.Status.Should().BeTrue(resume.Errors);
        done.Data.Items.Select(x => $"{x.RoomCode} {x.Result}").Should().Equal("101 Processed", "102 Processed", "103 Processed");
        done.Data.Batches.Should().OnlyContain(x => x.Status == EBatchStatus.Completed && x.ExpectedDate == next);
        resume.Events.StatusChanges.Select(x => x.RoomId).Should().Equal([b, c], "dòng đã có kết quả KHÔNG chạy lại");
    }

    [Fact]
    public async Task ThuLai_ChiDongLoi_TrongChinhLo_GiaTriDangHien_KhongTaoLoMoi()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        _rig.SetHousekeeping(b, 1);
        var first = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-retry", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)));
        first.Data.ErrorCount.Should().Be(1);
        var batchId = first.Data.Batches.Single().BatchId;

        var noError = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand { RequestId = "rt-0", BatchRequestId = "rq-nope" });
        noError.Status.Should().BeFalse();

        var req = _rig.Request(HousekeepingRig.Dept1);
        var res = await req.Service.BatchRetry(new HousekeepingBatchRetryCommand
        {
            RequestId = "rt-1",
            BatchRequestId = "rq-retry",
            Items = [new HousekeepingBatchRowCommand { BatchId = batchId, ItemNo = 2, ExpectedHousekeepingStatus = EHousekeepingStatus.Cleaning }],
        });

        res.Status.Should().BeTrue(req.Errors);
        res.Data.Items.Select(x => $"{x.RoomCode} {x.Result}").Should().Equal("101 Processed", "102 Processed");
        res.Data.Batches.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.HousekeepingBatchInfoDTO>(x => x.BatchId == batchId && x.Status == EBatchStatus.Completed);
        req.Events.StatusChanges.Select(x => x.RoomId).Should().Equal([b], "chỉ dòng Lỗi chạy lại");
        req.Events.BatchFinishes.Should().ContainSingle("lô tính lại trạng thái cuối và phát EV-26 mới");
        _rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(1, "Thử lại KHÔNG tạo lô mới");

        var noMore = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(new HousekeepingBatchRetryCommand { RequestId = "rt-2", BatchRequestId = "rq-retry" });
        noMore.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchStateInvalid, "không còn dòng Lỗi");
    }

    [Fact]
    public async Task ErrBusy_DongLoi_ThuLaiDuoc_KhongDungLo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var rowLock = new ScriptedHousekeepingRowLock();
        rowLock.Busy.Add(a);
        var res = await _rig.Request(HousekeepingRig.Dept1, rowLock).Service.BatchUpdate(Batch("rq-busy", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (b, EHousekeepingStatus.Dirty)));

        res.Data.Items.Select(x => $"{x.RoomCode} {x.Result} {x.ResultCode}").Should().Equal("101 Error ERR-BUSY", "102 Processed ");
        res.Data.Batches.Single().Status.Should().Be(EBatchStatus.CompletedWithErrors);
        _rig.Status(a).Should().Be(0);
    }

    [Fact]
    public async Task IDOR_PhongKhachSanKhac_403_KhongTaoLo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var foreign = _rig.SeedRoom(2, "B", "201");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var res = await req.Service.BatchUpdate(Batch("rq-idor", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty), (foreign, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeFalse();
        req.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lệnh lô có phòng khách sạn khác ⇒ từ chối, không tạo lô (R-05-03-2)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
        _rig.Status(a).Should().Be(0);
        _rig.Status(foreign).Should().Be(0);
    }

    [Fact]
    public async Task LoKhachSanKhac_KhongThay()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(Batch("rq-mine", EHousekeepingStatus.Clean, (a, EHousekeepingStatus.Dirty)));

        (await _rig.Request(HousekeepingRig.Dept2).Service.GetBatch(new HousekeepingBatchQueryCommand { RequestId = "rq-mine" })).Status.Should().BeFalse("lô khách sạn khác không thấy");
        (await _rig.Request(HousekeepingRig.Dept1).Service.GetBatch(new HousekeepingBatchQueryCommand { RequestId = "rq-mine" })).Data.Items.Should().ContainSingle();
    }
}
