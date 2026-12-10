using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// Lô kẹt «Đang chạy» (tiến trình chạy lô đã chết) — dev «làm 4 điểm backlog» 2026-12-09, điểm 4; decisions #14, lessons #26: nút «Gỡ lô kẹt và chạy tiếp» của hộp lô gửi lại <c>BatchRetry</c> với mã gốc, nên máy chủ PHẢI: gỡ lô kẹt TRƯỚC khi kiểm
/// «có dòng Lỗi» (dòng chưa chạy thành Lỗi ERR-ROW rồi chạy lại), KHÔNG chạy lại dòng đã có kết quả, và lô còn chạy thật (nhịp mới — kể cả lô con chưa bắt đầu chạy khi lô trước nó vừa khép) ⇒ BATCH_RUNNING, không đụng gì.
/// </summary>
public sealed class HousekeepingBatchStuckTests : IDisposable
{
    private const string Stale = "2026-01-01 00:00:00";
    private const string Alive = "2099-01-01 00:00:00";   // nhịp «ở tương lai» = còn sống trong mọi đồng hồ thử

    private readonly HousekeepingRig _rig = new(batchSize: 1);
    private readonly string _clean = HousekeepingRules.OperationTypeFor(EHousekeepingStatus.Clean);

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private static HousekeepingBatchRetryCommand Retry(string root, params (int BatchId, int ItemNo, EHousekeepingStatus Shown)[] rows) => new()
    {
        RequestId = "rt-" + root,
        BatchRequestId = root,
        Items = rows.Select(x => new HousekeepingBatchRowCommand { BatchId = x.BatchId, ItemNo = x.ItemNo, ExpectedHousekeepingStatus = x.Shown }).ToList(),
    };

    [Fact]
    public async Task LoKet_GoRoiChayTiep_DongChuaChayDuocChay_DongDaXongKhongChayLai()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var batch = _rig.SeedBatch("rq-k", _clean, 1, Stale);
        _rig.SeedBatchItem(batch, 1, a, result: 1);   // đã xong trước khi tiến trình chết
        _rig.SeedBatchItem(batch, 2, b);
        _rig.SeedBatchItem(batch, 3, c);
        _rig.SetHousekeeping(a, 3);                   // sau đó người khác đổi phòng a: chạy lại dòng 1 sẽ ghi đè

        var req = _rig.Request(HousekeepingRig.Dept1);
        var res = await req.Service.BatchRetry(Retry("rq-k", (batch, 2, EHousekeepingStatus.Dirty), (batch, 3, EHousekeepingStatus.Dirty)));   // hộp chỉ gửi các dòng chưa chạy

        res.Status.Should().BeTrue(res.Message + req.Errors);
        res.Data.Items.Select(x => $"{x.RoomCode} {x.Result} {x.ResultCode}").Should().Equal("101 Processed ", "102 Processed ", "103 Processed ");
        res.Data.Batches.Should().ContainSingle().Which.Status.Should().Be(EBatchStatus.Completed);
        _rig.Status(a).Should().Be(3, "dòng đã có kết quả KHÔNG chạy lại (lessons #26)");
        _rig.Status(b).Should().Be(2);
        _rig.Status(c).Should().Be(2);
        req.Events.StatusChanges.Select(x => x.RoomId).Should().Equal([b, c]);
        _rig.Base.Rows("SELECT ItemNo, Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" ORDER BY ItemNo").Should().Equal("1|1|", "2|1|", "3|1|");
    }

    [Fact]
    public async Task LoKet_ThuLaiChiGuiDongLoi_ThieuDongChuaChay_ItemsIncomplete_LoDaDuocGo_KhongGhiPhong()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var batch = _rig.SeedBatch("rq-i", _clean, 1, Stale);
        _rig.SeedBatchItem(batch, 1, a);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-i"));   // lệnh không mang dòng nào: giá trị đang hiện của dòng vừa gỡ không có

        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeItemsIncomplete, "KHÔNG lấy giá trị đang lưu làm mong đợi");
        _rig.Status(a).Should().Be(0);
        _rig.Base.Rows("SELECT Status FROM \"BatchOperation\"").Should().Equal(["3"], "lô đã được gỡ khỏi «Đang chạy» (Hoàn tất có lỗi): hộp đọc lại sẽ thấy dòng Lỗi để Thử lại");
        _rig.Base.Rows("SELECT Result, ResultCode FROM \"BatchOperationItem\"").Should().Equal(["3|ERR-ROW"]);
    }

    [Fact]
    public async Task LoKet_GuiLaiXacNhanCungMa_KhongBiBatchRunningMai_ChayDongChuaChay_DongDaXongKhongChayLai()
    {
        // Người dùng bấm «Xác nhận» lại (hoặc đường gửi lại của hộp) khi tiến trình lần trước đã chết: không được kẹt ở BATCH_RUNNING mãi.
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var first = _rig.SeedBatch("rq-resend", _clean, 2, Stale);          // CF-10 = 1: lô 1 = {101} đã xong, lô 2 = {102} kẹt «Đang chạy»
        _rig.SeedBatchItem(first, 1, a, result: 1);
        var second = _rig.SeedBatch("rq-resend#2", _clean, 1, Stale);
        _rig.SeedBatchItem(second, 1, b);
        _rig.SetHousekeeping(a, 3);

        var req = _rig.Request(HousekeepingRig.Dept1);
        var res = await req.Service.BatchUpdate(new HousekeepingBatchCommand
        {
            RequestId = "rq-resend", TargetStatus = EHousekeepingStatus.Clean, ExpectedDate = HousekeepingRig.Today,
            Items =
            [
                new HousekeepingBatchItemCommand { RoomId = a, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty },
                new HousekeepingBatchItemCommand { RoomId = b, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty },
            ],
        });

        res.Data.ResultCode.Should().NotBe(HousekeepingRules.CodeBatchRunning, "tiến trình cũ đã chết: gửi lại phải chạy tiếp, không báo «đang chạy» mãi");
        res.Status.Should().BeTrue(res.Message + req.Errors);
        _rig.Status(a).Should().Be(3, "dòng đã có kết quả KHÔNG chạy lại (lessons #26)");
        _rig.Status(b).Should().Be(2);
        res.Data.Batches.Select(x => x.Status).Should().Equal(EBatchStatus.Completed, EBatchStatus.Completed);
    }

    [Fact]
    public async Task LoConChayThat_BatchRunning_KhongDungGiCa_CaThuLaiLanGuiLaiLo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var batch = _rig.SeedBatch("rq-live", _clean, 1, Alive);
        _rig.SeedBatchItem(batch, 1, a);
        var before = _rig.BatchSnapshot();

        var retry = _rig.Request(HousekeepingRig.Dept1);
        var busy = await retry.Service.BatchRetry(Retry("rq-live", (batch, 1, EHousekeepingStatus.Dirty)));
        busy.Status.Should().BeFalse();
        busy.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning);
        _rig.BatchSnapshot().Should().Equal(before, "lô còn chạy thật: không gỡ, không chạy, không ghi nhật ký");
        _rig.Status(a).Should().Be(0);
        retry.Events.Events.Should().BeEmpty();

        var resend = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(new HousekeepingBatchCommand
        {
            RequestId = "rq-live", TargetStatus = EHousekeepingStatus.Clean, ExpectedDate = HousekeepingRig.Today,
            Items = [new HousekeepingBatchItemCommand { RoomId = a, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }],
        });
        resend.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning, "gửi lại lệnh lô cũng không chạy song song");
        _rig.BatchSnapshot().Should().Equal(before);
    }

    [Fact]
    public async Task LoConPhan_LoTruocVuaKhep_LoSauChuaBatDau_LaChayThat_KhongGoLoSau()
    {
        // CF-10 = 1: lô 1 = {101}, lô 2 = {102}. Lô 1 vừa khép (nhịp mới), lô 2 chưa bắt đầu — chỉ có nhịp cũ của lúc tạo, nhưng tiến trình còn sống.
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var first = _rig.SeedBatch("rq-m", _clean, 2, Stale, updatedDate: Alive);
        _rig.SeedBatchItem(first, 1, a, result: 1);
        var second = _rig.SeedBatch("rq-m#2", _clean, 1, Stale);
        _rig.SeedBatchItem(second, 1, b);
        var before = _rig.BatchSnapshot();

        var retry = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-m", (second, 1, EHousekeepingStatus.Dirty)));
        retry.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning, "tiến trình còn sống ⇒ lô con chưa bắt đầu không bị gỡ");
        _rig.BatchSnapshot().Should().Equal(before);

        var resend = await _rig.Request(HousekeepingRig.Dept1).Service.BatchUpdate(new HousekeepingBatchCommand
        {
            RequestId = "rq-m", TargetStatus = EHousekeepingStatus.Clean, ExpectedDate = HousekeepingRig.Today,
            Items = [new HousekeepingBatchItemCommand { RoomId = a, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }, new HousekeepingBatchItemCommand { RoomId = b, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }],
        });
        resend.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning, "gửi lại lệnh lô không chạy dòng của lô con đang chờ lượt");
        _rig.BatchSnapshot().Should().Equal(before);
        _rig.Status(b).Should().Be(0);
    }

    [Fact]
    public async Task LoKetCuaNgayCu_GoRoiDungVaoErrDay_KhongGhiPhongTheoNgaySai()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var batch = _rig.SeedBatch("rq-d", _clean, 1, Stale, expectedDate: HousekeepingRig.Today.AddDays(-1));
        _rig.SeedBatchItem(batch, 1, a);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-d", (batch, 1, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(res.Message);
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrDay);
        res.Data.Batches.Should().ContainSingle().Which.Status.Should().Be(EBatchStatus.StoppedByDayError);
        res.Data.Items.Should().ContainSingle().Which.ResultCode.Should().Be(HousekeepingRules.CodeErrDay);
        _rig.Status(a).Should().Be(0, "ngày hệ thống đã khác ngày của lô: không ghi, đợi «Tiếp tục»");
    }

    /// <summary>Hàm làm gì: nhịp «cách đây n giây» theo đồng hồ thật (giờ ghi cột lô). Không đụng đồng hồ dùng chung của lõi — biên 2 × (CF-31 + 5 s) = 130 s ở giàn test (CF-31 = 60).</summary>
    private static string Ago(int seconds) => PTCore.Common.AppClock.Now.AddSeconds(-seconds).ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private static HousekeepingBatchResumeCommand Resume(string root, DateTime expectedDate, params (int BatchId, int ItemNo, EHousekeepingStatus Shown)[] rows) => new()
    {
        RequestId = "rs-" + root,
        BatchRequestId = root,
        ExpectedDate = expectedDate,
        Items = rows.Select(x => new HousekeepingBatchRowCommand { BatchId = x.BatchId, ItemNo = x.ItemNo, ExpectedHousekeepingStatus = x.Shown }).ToList(),
    };

    [Fact]
    public async Task HaiLoConDeuKet_ThuLai_GoCaHaiTrongMotLanGo_DongDaXongKhongChayLai()
    {
        // Trạng thái dựng tay: lô 1 đã chạy dòng 1 và chết ở dòng 2; lô 2 chưa bắt đầu — CẢ HAI «Đang chạy» và đều quá hạn.
        // Khép lô 1 ghi nhịp MỚI: nếu «kẹt» bị tính lại SAU khi khép lô đầu thì lô 2 trông còn sống và bị bỏ lại «Đang chạy» (đột biến dời IsIntentStale vào vòng lặp phải đỏ).
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var first = _rig.SeedBatch("rq-two", _clean, 1, Stale, updatedDate: "2026-01-01 00:01:00");
        _rig.SeedBatchItem(first, 1, a, result: 1);
        _rig.SeedBatchItem(first, 2, b);
        var second = _rig.SeedBatch("rq-two#2", _clean, 1, Stale);
        _rig.SeedBatchItem(second, 1, c);
        _rig.SetHousekeeping(a, 3);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-two", (first, 2, EHousekeepingStatus.Dirty), (second, 1, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(res.Message);
        res.Data.Batches.Select(x => x.Status).Should().Equal(EBatchStatus.Completed, EBatchStatus.Completed);
        _rig.Status(a).Should().Be(3, "dòng đã có kết quả KHÔNG chạy lại (lessons #26)");
        _rig.Status(b).Should().Be(2);
        _rig.Status(c).Should().Be(2);
        _rig.Base.Rows("SELECT BatchId, ItemNo, Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" ORDER BY BatchId, ItemNo")
            .Should().Equal($"{first}|1|1|", $"{first}|2|1|", $"{second}|1|1|");
    }

    [Theory]
    [InlineData(120, false)]   // nhịp lớn nhất của cả ý định cách đây 120 s < 130 s ⇒ còn sống
    [InlineData(140, true)]    // 140 s > 130 s ⇒ kẹt
    public async Task BienKet_NhipLonNhatCuaCaYDinh_NguongHaiLanCf31Cong5Giay(int beatSecondsAgo, bool stuck)
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var first = _rig.SeedBatch("rq-edge", _clean, 2, Ago(600), updatedDate: Ago(beatSecondsAgo));   // lô 1 vừa khép — nhịp MỚI NHẤT của ý định
        _rig.SeedBatchItem(first, 1, a, result: 1);
        var second = _rig.SeedBatch("rq-edge#2", _clean, 1, Ago(600));                                  // lô 2 chờ lượt, chỉ có nhịp cũ lúc tạo
        _rig.SeedBatchItem(second, 1, b);
        var before = _rig.BatchSnapshot();

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-edge", (second, 1, EHousekeepingStatus.Dirty)));

        if (stuck)
        {
            res.Status.Should().BeTrue(res.Message);
            _rig.Status(b).Should().Be(2, "kẹt: gỡ rồi chạy dòng chưa chạy");
        }
        else
        {
            res.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchRunning);
            _rig.BatchSnapshot().Should().Equal(before, "còn sống: không gỡ, không ghi");
            _rig.Status(b).Should().Be(0);
        }
    }

    [Fact]
    public async Task TiepTuc_LoKetSauLanTiepTruocChet_GoRoiBaoKhongCoLoDung_DongChuaChayThanhLoi()
    {
        // «Tiếp tục» đã mở lại lô (Đang chạy) rồi tiến trình chết: lần Tiếp tục sau gỡ lô kẹt (dòng chưa chạy ⇒ Lỗi ERR-ROW) rồi báo BATCH_STATE_INVALID (không còn lô Dừng) — bảng đọc lại cho «Thử lại».
        var a = _rig.SeedRoom(1, "A", "101");
        var batch = _rig.SeedBatch("rq-rs1", _clean, 1, Stale);
        _rig.SeedBatchItem(batch, 1, a);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchResume(Resume("rq-rs1", HousekeepingRig.Today));

        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeBatchStateInvalid);
        _rig.Base.Rows("SELECT Status FROM \"BatchOperation\"").Should().Equal(["3"], "lô đã khỏi «Đang chạy» (Hoàn tất có lỗi)");
        _rig.Base.Rows("SELECT Result, ResultCode FROM \"BatchOperationItem\"").Should().Equal(["3|ERR-ROW"]);
        _rig.Status(a).Should().Be(0);
    }

    [Fact]
    public async Task TiepTuc_LoDungDoNgayCungLoKet_GoLoKetRoiChayDongErrDay_LoKetKhongBiChay()
    {
        // Trạng thái dựng tay (luồng thường không sinh ra cùng lúc): lô 1 Dừng do ERR-DAY, lô 2 «Đang chạy» đã kẹt. Tiếp tục phải gỡ lô kẹt (không chạy dòng của nó) rồi chạy dòng ERR-DAY của lô 1 với ngày mới.
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var stopped = _rig.SeedBatch("rq-rs2", _clean, (byte)EBatchStatus.StoppedByDayError, Stale, expectedDate: HousekeepingRig.Today.AddDays(-1));
        _rig.SeedBatchItem(stopped, 1, a, code: HousekeepingRules.CodeErrDay);
        var stuck = _rig.SeedBatch("rq-rs2#2", _clean, (byte)EBatchStatus.Running, Stale, expectedDate: HousekeepingRig.Today.AddDays(-1));
        _rig.SeedBatchItem(stuck, 1, b);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchResume(Resume("rq-rs2", HousekeepingRig.Today, (stopped, 1, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(res.Message);
        _rig.Status(a).Should().Be(2, "dòng ERR-DAY của lô Dừng chạy với ngày mới");
        _rig.Status(b).Should().Be(0, "dòng của lô kẹt chỉ được gỡ thành Lỗi, KHÔNG chạy trong lần Tiếp tục");
        res.Data.Batches.Select(x => x.Status).Should().Equal(EBatchStatus.Completed, EBatchStatus.CompletedWithErrors);
        _rig.Base.Rows($"SELECT Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" WHERE BatchId = {stuck}").Should().Equal(["3|ERR-ROW"]);
    }

    [Fact]
    public async Task LoKet_DongChuaChayCuaPhongDaBiXoaCung_GoThanhBoQuaNotFound_KhongKetItemsIncompleteMai()
    {
        // Dòng lô Buồng phòng nay được đếm ⇒ phòng có dòng lô không xoá thật được; NOT_FOUND chỉ còn từ dữ liệu cũ đã lỡ xoá (ca này dựng lại bằng DELETE SQL thô) / phòng ngoài tập hiển thị / chạy đua tạo lô với xoá — dòng chưa chạy của phòng đó
        // không còn «giá trị đang hiện» để gửi; nếu gỡ kẹt ghi Lỗi ERR-ROW thì Thử lại sẽ bị ITEMS_INCOMPLETE mãi. Gỡ kẹt phải ghi Bỏ qua NOT_FOUND (như lúc chạy dòng).
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        var batch = _rig.SeedBatch("rq-gone", _clean, 1, Stale);
        _rig.SeedBatchItem(batch, 1, a, result: 1);
        _rig.SeedBatchItem(batch, 2, b);
        _rig.SeedBatchItem(batch, 3, c);
        _rig.SetHousekeeping(a, 3);
        _rig.Base.Execute($"DELETE FROM \"Room\" WHERE Id = {c}");

        var command = Retry("rq-gone", (batch, 2, EHousekeepingStatus.Dirty));
        command.Items.Add(new HousekeepingBatchRowCommand { BatchId = batch, ItemNo = 3, ExpectedHousekeepingStatus = null });   // giao diện không có «trạng thái hiện tại» của phòng đã mất
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(command);

        res.Status.Should().BeTrue(res.Message);
        res.Data.ResultCode.Should().NotBe(HousekeepingRules.CodeItemsIncomplete);
        _rig.Base.Rows("SELECT ItemNo, Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" ORDER BY ItemNo").Should().Equal("1|1|", "2|1|", "3|2|NOT_FOUND");
        res.Data.Batches.Should().ContainSingle().Which.Status.Should().Be(EBatchStatus.Completed);
        _rig.Status(a).Should().Be(3, "dòng đã có kết quả KHÔNG chạy lại");
        _rig.Status(b).Should().Be(2);
    }

    [Fact]
    public async Task LoKet_DongChuaChayCuaPhongNgoaiTapHienThi_GoThanhBoQuaNotFound_CungLuatVoiChayDong()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var spaZone = _rig.Base.SeedZone(1, "SPA", "Khu Spa", type: 2);
        var spaRoom = _rig.Base.SeedRoom(1, spaZone, _rig.Base.SeedFloor(1, spaZone, "S1", "Tầng spa"), _rig.Base.SeedRoomType(1, "SPAT", "Phòng spa"), "S01");
        var batch = _rig.SeedBatch("rq-spa", _clean, 1, Stale);
        _rig.SeedBatchItem(batch, 1, a);
        _rig.SeedBatchItem(batch, 2, spaRoom);

        var res = await _rig.Request(HousekeepingRig.Dept1).Service.BatchRetry(Retry("rq-spa", (batch, 1, EHousekeepingStatus.Dirty)));

        res.Status.Should().BeTrue(res.Message);
        _rig.Base.Rows("SELECT ItemNo, Result, IFNULL(ResultCode, '') FROM \"BatchOperationItem\" ORDER BY ItemNo").Should().Equal("1|1|", "2|2|NOT_FOUND");
        _rig.Status(a).Should().Be(2);
        _rig.Status(spaRoom).Should().Be(0);
    }
}
