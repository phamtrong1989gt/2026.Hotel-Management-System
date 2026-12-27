using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// HÀNG LOẠT khoá phòng (R-02-05-36 / 40 / 44; A-91 mục 1): hàng loạt CHUẨN của lõi — MỘT bộ giá trị kiểm theo ĐÚNG luật F-02-06 TRƯỚC khi chạm phòng nào; GATE-08 chạy MỘT lần cho cả tập (Chặn ⇒ dòng lỗi kèm thông điệp, Cảnh báo ⇒ vẫn ghi);
/// phòng đã có khoá cùng loại ⇒ dòng lỗi ERR-STATE; MỖI phòng một giao dịch (khoá + nhật ký «CreateRoomBlock» + EV-21 «đặt»), một phòng lỗi KHÔNG hoàn lại phòng khác; khoá idempotency ghép giá trị (lessons #12); phòng khách sạn khác ⇒ NOT_FOUND.
/// </summary>
public sealed class RoomBlockBatchTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;
    private static readonly DateTime Plus2 = new(2026, 11, 25);

    private readonly RoomBlockRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static RoomBlockBatchCreateRequest Batch(int[] rooms, ERoomBlockType? type = ERoomBlockType.OutOfOrder, string reason = "Sua chua", DateTime? start = null, DateTime? planned = null, string? key = null)
        => new() { SelectedIds = [.. rooms], Type = type, Reason = reason, StartDate = start ?? Today, PlannedEndDate = planned ?? (type == ERoomBlockType.OutOfOrder ? Plus2 : null), IdempotencyKey = key ?? string.Empty };

    [Fact]
    public async Task HangLoat_MoiPhongMotKhoa_CongChayMotLan_ChanLaDongLoi_DaCoKhoaCungLoaiLaErrState_CanhBaoVanGhi()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var r3 = _rig.SeedSiblingRoom(1, r1, "103");
        var r4 = _rig.SeedSiblingRoom(1, r1, "104");
        _rig.SeedBlock(1, r3, 0, Today, Plus2);   // r3 đã có khoá OutOfOrder đang hiệu lực
        var gate = new ScriptedBlockGate((ids, _, _) => new RoomBlockGateResult([
            new RoomBlockGateItem(r2, ERoomGateVerdict.Blocked, "Phòng 102 đang In-house"),
            new RoomBlockGateItem(r4, ERoomGateVerdict.Warning, "Đơn BK-9 giữ phòng", [new RoomBlockOrderWarning("BK-9", Today, Plus2)])]));

        var request = _rig.Request(RoomBlockRig.Dept1, gate);
        var result = await request.Service.BatchCreateAsync(Batch([r1, r2, r3, r4]));

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r4], "Cảnh báo vẫn ghi (xác nhận MỘT lần — R-02-05-37)");
        result.Data.Failed.Should().BeEquivalentTo([
            new BatchActionFailure { Id = r2, Code = "GATE_BLOCKED", Message = "Phòng 102 đang In-house" },
            new BatchActionFailure { Id = r3, Code = "ERR-STATE", Message = "Phòng đã có khoá loại này đang hiệu lực" }]);
        result.Data.Outcome.Should().Be(BatchOutcome.PartialSuccess);
        // GATE-08: MỘT lần cho cả tập (R-02-05-36) + chạy LẠI cho TỪNG phòng sắp ghi trong giao dịch của nó (R-02-06-13, đề bài «tồn phòng» 2026-12-26); r2 bị chặn và r3 ERR-STATE không còn vào giao dịch.
        gate.Calls.Should().HaveCount(3);
        var call = gate.Calls[0];
        (call.RoomIds.Order().SequenceEqual(new[] { r1, r2, r4 }.Order()), call.Start, call.End).Should().Be((true, Today, (DateTime?)Plus2), "chỉ phòng chưa bị loại bởi ERR-STATE");
        gate.Calls.Skip(1).Select(c => (c.RoomIds.Single(), c.Start, c.End)).Should().BeEquivalentTo([(r1, Today, (DateTime?)Plus2), (r4, Today, (DateTime?)Plus2)], "bước từng phòng chỉ cho phòng sắp ghi");
        _rig.Base.Rows($"SELECT RoomId, HotelId, Type, Reason, StartDate, PlannedEndDate, CreatedUser FROM \"RoomBlock\" WHERE Id > 1 ORDER BY RoomId").Should().Equal(
            $"{r1}|1|0|Sua chua|2026-11-23 00:00:00|2026-11-25 00:00:00|{RoomBlockRig.ActorId}",
            $"{r4}|1|0|Sua chua|2026-11-23 00:00:00|2026-11-25 00:00:00|{RoomBlockRig.ActorId}");
        (_rig.BlockCount(r2), _rig.BlockCount(r3)).Should().Be((0L, 1L));
        request.Events.Events.Select(e => (e.RoomId, e.ChangeType)).Should().BeEquivalentTo([(r1, "DAT"), (r4, "DAT")], "EV-21 «đặt» cho MỖI khoá đã ghi, không phát cho phòng lỗi");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%'").Should().Be(2, "mỗi RoomBlock của lô ghi nhật ký quy trình CreateRoomBlock (R-02-05-40 / 44)");
    }

    [Fact]
    public async Task HangLoat_GiaTriSai_TuChoiCaLo_KhongGoiCong_KhongChamPhong()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var gate = ScriptedBlockGate.Valid();

        foreach (var (type, reason, start, planned, field) in new (ERoomBlockType?, string, DateTime, DateTime?, string)[]
        {
            (null, "x", Today, null, "Type"),
            (ERoomBlockType.OutOfOrder, "", Today, Plus2, "Reason"),
            (ERoomBlockType.OutOfOrder, "x", Today.AddDays(-1), Plus2, "StartDate"),
            (ERoomBlockType.OutOfOrder, "x", Today, null, "PlannedEndDate"),
            (ERoomBlockType.OutOfService, "x", Today, Plus2, "PlannedEndDate"),
        })
        {
            var result = await _rig.Request(RoomBlockRig.Dept1, gate).Service.BatchCreateAsync(new RoomBlockBatchCreateRequest { SelectedIds = [r1], Type = type, Reason = reason, StartDate = start, PlannedEndDate = planned });
            (result.Status, result.Field).Should().Be((false, field));
        }

        gate.Calls.Should().BeEmpty("giá trị sai bị từ chối TRƯỚC khi chạm phòng / gọi cổng");
        _rig.BlockCount(r1).Should().Be(0);
    }

    [Fact]
    public async Task HangLoat_MotPhongLoiKhiGhi_KhongHoanLaiPhongKhac_MoiPhongMotGiaoDich()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var r3 = _rig.SeedSiblingRoom(1, r1, "103");
        // Sau bước kiểm gom, một request khác chèn khoá cùng loại vào r2: lúc GHI r2 vỡ chỉ mục duy nhất, r1 và r3 vẫn phải được ghi.
        var inserted = false;
        var gate = new ScriptedBlockGate((_, _, _) =>
        {
            if (!inserted)   // CHỈ ở bước kiểm gom (NGOÀI giao dịch từng phòng, đã commit); bước chạy lại cổng trong giao dịch từng phòng không chèn thêm
            {
                inserted = true;
                _rig.SeedBlock(1, r2, 0, Today, Plus2, reason: "Khoa song song");
            }

            return RoomBlockGateResult.AllValid();
        });

        var request = _rig.Request(RoomBlockRig.Dept1, gate);
        var result = await request.Service.BatchCreateAsync(Batch([r1, r2, r3]));

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3], "phòng lỗi không hoàn lại phòng khác");
        result.Data.Failed.Select(f => f.Id).Should().Equal(r2);
        (_rig.BlockCount(r1), _rig.BlockCount(r2), _rig.BlockCount(r3)).Should().Be((1L, 1L, 1L));
        _rig.Base.Rows($"SELECT Reason FROM \"RoomBlock\" WHERE RoomId = {r2}").Should().Equal(["Khoa song song"]);
        request.Events.Events.Select(e => e.RoomId).Should().BeEquivalentTo([r1, r3], "không phát EV-21 cho phòng lỗi");
    }

    [Fact]
    public async Task HangLoat_CongNullHoacNemLoi_MoiPhongBiChan_KhongGhi()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");

        foreach (var gate in new[] { new ScriptedBlockGate((_, _, _) => null), new ScriptedBlockGate((_, _, _) => throw new InvalidOperationException("MOD-06 timeout")) })
        {
            var result = await _rig.Request(RoomBlockRig.Dept1, gate).Service.BatchCreateAsync(Batch([r1, r2]));
            result.Data!.SuccessIds.Should().BeEmpty();
            result.Data.Failed.Should().OnlyContain(f => f.Code == "GATE_UNAVAILABLE" && f.Message == "Không kiểm tra được phòng này; hãy thử lại");
            result.Data.Failed.Select(f => f.Id).Should().BeEquivalentTo([r1, r2]);
        }

        (_rig.BlockCount(r1), _rig.BlockCount(r2)).Should().Be((0L, 0L));
    }

    [Fact]
    public async Task HangLoat_KhoaIdempotencyGhepGiaTri_CungKhoaGiaTriKhacGhiLanHai_CungGiaTriPhatLaiKhongGhiThem()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");

        var first = await _rig.Request(RoomBlockRig.Dept1).Service.BatchCreateAsync(Batch([r1], ERoomBlockType.OutOfService, "Dong cua", key: "K-1"));
        first.Data!.SuccessIds.Should().Equal(r1);
        var second = await _rig.Request(RoomBlockRig.Dept1).Service.BatchCreateAsync(Batch([r1], ERoomBlockType.OutOfOrder, "Sua chua", key: "K-1"));
        second.Data!.SuccessIds.Should().Equal([r1], "cùng khoá + bộ giá trị KHÁC ⇒ ghi lần hai (lessons #12)");
        _rig.BlockCount(r1).Should().Be(2);

        var replay = await _rig.Request(RoomBlockRig.Dept1).Service.BatchCreateAsync(Batch([r1], ERoomBlockType.OutOfOrder, "Sua chua", key: "K-1"));
        replay.Status.Should().BeTrue(replay.Message);
        _rig.BlockCount(r1).Should().Be(2, "cùng khoá + CÙNG giá trị ⇒ phát lại kết quả cũ, không ghi thêm");
    }

    [Fact]
    public async Task HangLoat_PhongKhachSanKhac_NotFoundTungDong_PhongCuaMinhVanGhi()
    {
        var mine = _rig.SeedRoom(1, "A", "101");
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var foreign = _rig.Base.SeedRoom(2, zone, floor, type, "201");

        var result = await _rig.Request(RoomBlockRig.Dept1).Service.BatchCreateAsync(Batch([mine, foreign]));

        result.Data!.SuccessIds.Should().Equal(mine);
        result.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");
        (_rig.BlockCount(mine), _rig.BlockCount(foreign)).Should().Be((1L, 0L));
    }


    [Fact]
    public async Task HangLoat_SuKienNemLoiSauLanLuuDau_KhongConKhoaMoCoi_DongKetQuaLaLoi_PhongKhacVanGhi()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var r3 = _rig.SeedSiblingRoom(1, r1, "103");

        var request = _rig.Request(RoomBlockRig.Dept1);
        request.Events.ThrowWhen = e => e.RoomId == r2;   // bộ phát EV-21 hỏng SAU lần lưu đầu (đã có Id khoá) của riêng phòng r2
        var result = await request.Service.BatchCreateAsync(Batch([r1, r2, r3]));

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3], "các phòng khác vẫn ghi");
        result.Data.Failed.Should().ContainSingle().Which.Should().Match<BatchActionFailure>(f => f.Id == r2 && f.Code == "EXECUTION_FAILED", "dòng của phòng lỗi = Lỗi");
        (_rig.BlockCount(r1), _rig.BlockCount(r2), _rig.BlockCount(r3)).Should().Be((1L, 0L, 1L), "MỘT giao dịch mỗi phòng: không còn RoomBlock mồ côi của phòng r2 (R-02-05-40 / 44)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%'").Should().Be(2, "nhật ký của phòng lỗi cũng bị huỷ cùng khoá");
        request.Events.Events.Select(e => e.RoomId).Should().BeEquivalentTo([r1, r3]);
    }

    [Fact]
    public async Task HangLoat_NhatKyNemLoiSauLanLuuDau_KhongConKhoaMoCoi_DongKetQuaLaLoi_PhongKhacVanGhi()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var r3 = _rig.SeedSiblingRoom(1, r1, "103");

        var request = _rig.Request(RoomBlockRig.Dept1, wrapLog: inner => new ThrowingLogService(inner, action => action.StartsWith("CreateRoomBlock: phòng 102,", StringComparison.Ordinal)));
        var result = await request.Service.BatchCreateAsync(Batch([r1, r2, r3]));

        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3]);
        result.Data.Failed.Should().ContainSingle().Which.Should().Match<BatchActionFailure>(f => f.Id == r2 && f.Code == "EXECUTION_FAILED");
        (_rig.BlockCount(r1), _rig.BlockCount(r2), _rig.BlockCount(r3)).Should().Be((1L, 0L, 1L), "nhật ký lỗi sau khi khoá đã lưu ⇒ khoá của phòng đó bị huỷ, không mồ côi");
        request.Events.Events.Select(e => e.RoomId).Should().BeEquivalentTo([r1, r3], "không phát EV-21 cho phòng lỗi");
    }
}
