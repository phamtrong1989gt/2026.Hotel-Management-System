using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>Kiểu kết quả GIẢ của test lớp dùng chung <see cref="CommandRequestGuard"/> — chứng minh lớp KHÔNG phụ thuộc DTO của module nào.</summary>
public sealed class GuardProbeResult : ICommandRequestResult
{
    /// <summary>Trường nghiệp vụ mẫu.</summary>
    public string? Value { get; set; }

    /// <summary>Phần KHÔNG lưu (dữ liệu cá nhân) — dựng lại khi phát lại.</summary>
    public string? Personal { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}

/// <summary>
/// HỢP ĐỒNG của lớp DÙNG CHUNG <see cref="CommandRequestGuard"/> (trích từ cách làm đã review của RoomBlock #12; prep-prompt «DEV CHỐT 1»), kiểm ĐỘC LẬP với dịch vụ ca để #12 và các module sau chuyển sang dùng được:
/// tra (HotelId, RequestId) trước khi ghi · <c>OK</c> phát lại ⇒ Status true + <c>IsDuplicate</c> + <c>ERR-DUP</c> (dựng lại phần không lưu) · <c>ERR-STATE</c> lưu rồi phát lại đúng câu cũ, nuốt <c>IsUniqueViolation</c> · phạm vi theo khách sạn · chuẩn hoá / kiểm hình dạng <c>RequestId</c>.
/// </summary>
public sealed class CommandRequestGuardTests : IDisposable
{
    private readonly ShiftDefinitionRig _rig = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private (CommandRequestGuard Guard, TransactionExecutor Tx) Build(int departmentId)
    {
        var request = _rig.Request(departmentId);
        var tx = new TransactionExecutor(request.Db);
        return (new CommandRequestGuard(new CommandRequestRepository(request.Db, _cache, request.Hotel), tx, NullLogger.Instance), tx);
    }

    [Fact]
    public void Normalize_CatKhoangTrang_NullThanhRong_ValidateRequestId_RongVaQuaDaiBiTuChoi()
    {
        CommandRequestGuard.Normalize("  R-1 ").Should().Be("R-1");
        CommandRequestGuard.Normalize(null).Should().BeEmpty();

        CommandRequestGuard.ValidateRequestId<GuardProbeResult>("")!.Field.Should().Be("RequestId");
        CommandRequestGuard.ValidateRequestId<GuardProbeResult>("")!.Message.Should().Be("Mã yêu cầu không được để trống");
        CommandRequestGuard.ValidateRequestId<GuardProbeResult>(new string('r', 65))!.Message.Should().Be("Mã yêu cầu tối đa 64 ký tự");
        CommandRequestGuard.ValidateRequestId<GuardProbeResult>(new string('r', 64)).Should().BeNull();
        CommandRequestGuard.ValidateRequestId<GuardProbeResult>("R").Should().BeNull();
    }

    [Fact]
    public async Task Replay_ChuaCo_Null_DaOk_ErrDup_DungLaiPhanKhongLuu_PhamViKhachSan()
    {
        var (guard, tx) = Build(ShiftDefinitionRig.Dept1);
        (await guard.ReplayAsync<GuardProbeResult>("R-1", "mac dinh", null, default)).Should().BeNull("chưa có ⇒ chạy tiếp");

        var json = CommandRequestGuard.Serialize(new GuardProbeResult { Value = "ket qua lan dau", Personal = null });
        await tx.ExecuteInTransactionAsync(async () => await guard.StoreOkAsync("R-1", json, default));

        var rebuilt = 0;
        var replay = await guard.ReplayAsync<GuardProbeResult>("R-1", "mac dinh", r => { rebuilt++; r.Personal = "Nguyen Van A"; return Task.CompletedTask; }, default);

        replay.Should().NotBeNull();
        (replay!.Status, replay.Data!.IsDuplicate, replay.Data.ResultCode, replay.Data.Value, replay.Data.Personal).Should().Be((true, true, "ERR-DUP", "ket qua lan dau", "Nguyen Van A"));
        rebuilt.Should().Be(1);
        _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\"").Single().Should().NotContain("Nguyen Van A", "phần cá nhân không được lưu");

        var (otherGuard, _) = Build(ShiftDefinitionRig.Dept2);
        (await otherGuard.ReplayAsync<GuardProbeResult>("R-1", "mac dinh", null, default)).Should().BeNull("RequestId theo (HotelId, RequestId): khách sạn 2 không thấy dòng của khách sạn 1");
    }

    [Fact]
    public async Task RejectState_LuuErrState_PhatLaiDungCauCu_LanSongSongNuotIsUniqueViolation()
    {
        var (guard, _) = Build(ShiftDefinitionRig.Dept1);

        var first = await guard.RejectStateAsync<GuardProbeResult>("R-S", "REASON_X", "Cau loi cua dich vu", default);
        (first.Status, first.Message, first.Data!.ResultCode).Should().Be((false, "Cau loi cua dich vu", "ERR-STATE"));
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["R-S|ERR-STATE|REASON_X"]);

        // lần gửi song song cùng RequestId: dòng đã có ⇒ INSERT vỡ khoá chính ⇒ NUỐT, vẫn trả lỗi ERR-STATE, không thêm dòng
        var (second, _) = Build(ShiftDefinitionRig.Dept1);
        var raced = await second.RejectStateAsync<GuardProbeResult>("R-S", "REASON_X", "Cau loi cua dich vu", default);
        (raced.Status, raced.Data!.ResultCode).Should().Be((false, "ERR-STATE"));
        _rig.RequestCount().Should().Be(1);

        var replay = await guard.ReplayAsync<GuardProbeResult>("R-S", "mac dinh", null, default);
        (replay!.Status, replay.Message, replay.Data!.ResultCode).Should().Be((false, "Cau loi cua dich vu", "ERR-STATE"), "phát lại ERR-STATE trả ĐÚNG câu cũ");
    }

    [Fact]
    public async Task RejectState_KhiDongOkCuaLanGuiSongSongDaCo_PhatLaiErrDup_KhongDungErrStateMoiDeLenThanhCong()
    {
        var (guard, tx) = Build(ShiftDefinitionRig.Dept1);
        var okJson = CommandRequestGuard.Serialize(new GuardProbeResult { Value = "ket qua cua ben thang" });
        await tx.ExecuteInTransactionAsync(async () => await guard.StoreOkAsync("R-W", okJson, default));

        // Bên thua tới sau: lệch trạng thái ⇒ RejectState ⇒ INSERT ERR-STATE vỡ khoá chính (dòng OK đã có) ⇒ tra lại và phát lại kết quả ĐÃ LƯU.
        var (loser, _) = Build(ShiftDefinitionRig.Dept1);
        var rebuilt = 0;
        var response = await loser.RejectStateAsync<GuardProbeResult>("R-W", "STALE", "Cau loi cua ben thua", default, r => { rebuilt++; r.Personal = "Nguyen Van A"; return Task.CompletedTask; });

        (response.Status, response.Data!.IsDuplicate, response.Data.ResultCode, response.Data.Value, response.Data.Personal).Should().Be((true, true, "ERR-DUP", "ket qua cua ben thang", "Nguyen Van A"));
        rebuilt.Should().Be(1, "phần không lưu được dựng lại khi phát lại");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["R-W|OK"], "không dòng ERR-STATE nào đè lên dòng OK");
    }

    [Fact]
    public async Task Replay_ErrStateKhongDocDuocCau_DungCauDuPhong_OkHongJson_VanTraErrDup()
    {
        _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "R-E"), ("ResultCode", "ERR-STATE"), ("ResultJson", null), ("CreatedDate", "2026-01-01 00:00:00"));
        _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "R-J"), ("ResultCode", "OK"), ("ResultJson", "{khong phai json"), ("CreatedDate", "2026-01-01 00:00:00"));
        var (guard, _) = Build(ShiftDefinitionRig.Dept1);

        var state = await guard.ReplayAsync<GuardProbeResult>("R-E", "cau du phong", null, default);
        var broken = await guard.ReplayAsync<GuardProbeResult>("R-J", "cau du phong", null, default);

        (state!.Status, state.Message).Should().Be((false, "cau du phong"));
        (broken!.Status, broken.Data!.IsDuplicate, broken.Data.ResultCode).Should().Be((true, true, "ERR-DUP"), "JSON hỏng không làm sập — vẫn KHÔNG ghi lần hai");
    }
}
