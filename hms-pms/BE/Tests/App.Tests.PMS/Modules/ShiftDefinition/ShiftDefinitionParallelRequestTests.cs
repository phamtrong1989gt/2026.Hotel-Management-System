using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// HAI YÊU CẦU ĐỒNG THỜI CÙNG <c>RequestId</c> ở Sửa · Ngừng dùng · Dùng lại (R-10-09-15; <c>CommandRequestGuard</c> mục 6): bên THUA — dù mất cuộc đua cập nhật (<c>UPDATE … WHERE UpdatedDate = mốc</c> chạm 0 dòng ⇒ <c>DbUpdateConcurrencyException</c>)
/// hay thấy mốc đã đổi ngay lúc nạp (lệch <c>ExpectedUpdatedDate</c>) — phải nhận KẾT QUẢ ĐÃ LƯU của bên thắng (<c>OK</c> ⇒ <c>ERR-DUP</c>, Status true, dữ liệu cũ), KHÔNG được báo «Ca đã được người khác đổi…» dù lần đầu ĐÃ thành công.
/// «Bên thắng» được mô phỏng bằng <see cref="HookTransactionExecutor"/>: một commit NGOÀI giao dịch của bên đang thử, chèn dòng <c>CommandRequest</c> <c>OK</c> cùng <c>RequestId</c> (kèm đổi <c>UpdatedDate</c> của ca ở ca cuộc-đua-cập-nhật).
/// ERR-STATE THẬT (không có dòng nào của bên thắng) vẫn là ERR-STATE; dòng ERR-STATE đã lưu bởi lần gửi song song ⇒ giữ đúng câu đã lưu.
/// </summary>
public sealed class ShiftDefinitionParallelRequestTests : IDisposable
{
    private const string Winner = "2026-06-06 06:06:06";

    private static readonly DateTime Seeded = new(2026, 1, 1);

    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    /// <summary>Gieo ca (Đang dùng trừ Dùng lại) rồi chạy MỘT lệnh với RequestId «REQ-P» và mốc <paramref name="expected"/>. Trả về: phản hồi của dịch vụ.</summary>
    private static Task<APIResponse<ShiftDefinitionSaveResultDTO>> Run(ShiftDefinitionRequest request, string command, int id, DateTime expected)
        => command switch
        {
            "edit" => request.Service.Edit(new EditShiftDefinitionCommand { Id = id, Name = "Ca Moi", StartTime = "06:00", EndTime = "14:00", Order = 1, ExpectedUpdatedDate = expected, RequestId = "REQ-P" }),
            "deactivate" => request.Service.DeactivateShiftDefinition(new SetShiftDefinitionActiveCommand { Id = id, ExpectedUpdatedDate = expected, RequestId = "REQ-P" }),
            "reactivate" => request.Service.ReactivateShiftDefinition(new SetShiftDefinitionActiveCommand { Id = id, ExpectedUpdatedDate = expected, RequestId = "REQ-P" }),
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };

    /// <summary>JSON kết quả của «bên thắng» (đúng khuôn ResultJson do <c>SerializeForStore</c> dựng: Id + trường nghiệp vụ, KHÔNG dữ liệu cá nhân).</summary>
    private static string WinnerJson(int id, bool active)
        => JsonSerializer.Serialize(new { item = new { id, name = "Ca cua ben thang", startTime = "06:00", endTime = "14:00", isActive = active, order = 1, isOvernight = false, usedCount = 0, createdUser = 7, updatedDate = "2026-06-06T06:06:06" }, isDuplicate = false, resultCode = "OK" });

    private int SeedFor(string command) => _rig.SeedDefinition(1, "Ca Sang", active: command != "reactivate");

    private void InsertStored(string resultCode, string json)
        => _rig.Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", "REQ-P"), ("ResultCode", resultCode), ("ResultJson", json), ("CreatedDate", "2026-01-01 00:00:00"));

    [Theory]
    [InlineData("edit")]
    [InlineData("deactivate")]
    [InlineData("reactivate")]
    public async Task MatCuocDuaCapNhat_BenThuaPhatLaiKetQuaBenThang_KhongBaoErrState(string command)
    {
        var id = SeedFor(command);
        var active = command == "deactivate" ? false : command == "reactivate" || command == "edit";
        // «Bên thắng» commit NGAY TRƯỚC giao dịch ghi của bên thua: đổi UpdatedDate của ca + lưu CommandRequest OK. Bên thua UPDATE … WHERE UpdatedDate = mốc cũ chạm 0 dòng ⇒ DbUpdateConcurrencyException.
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () =>
        {
            _rig.TouchUpdated(id, Winner);
            InsertStored("OK", WinnerJson(id, active));
        });

        var loser = await Run(request, command, id, Seeded);

        loser.Status.Should().BeTrue(loser.Message + " " + request.Errors);
        (loser.Data!.IsDuplicate, loser.Data.ResultCode, loser.Data.Item!.Id, loser.Data.Item.Name).Should().Be((true, "ERR-DUP", id, "Ca cua ben thang"), "phát lại kết quả ĐÃ LƯU của bên thắng, KHÔNG phải «Ca đã được người khác đổi…»");
        _rig.RequestCount().Should().Be(1, "không thêm dòng ERR-STATE đè lên dòng OK");
        _rig.Row(id).Should().StartWith("Ca Sang|", "bên thua không ghi gì");
        _rig.UpdatedText(id).Should().Be(Winner);
    }

    [Theory]
    [InlineData("edit")]
    [InlineData("deactivate")]
    [InlineData("reactivate")]
    public async Task ThayMocDaDoiLucNap_BenThuaPhatLaiKetQuaBenThang_KhongBaoErrState(string command)
    {
        // Ca đã mang mốc MỚI (bên thắng đã ghi) còn bên thua gửi mốc cũ ⇒ lệch ngay lúc nạp ⇒ đi RejectStateAsync; dòng OK của bên thắng xuất hiện ngay trước lần lưu ERR-STATE của bên thua.
        var id = _rig.SeedDefinition(1, "Ca Sang", active: command != "reactivate", updatedDate: Winner);
        var active = command == "deactivate" ? false : command == "reactivate" || command == "edit";
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () => InsertStored("OK", WinnerJson(id, active)));

        var loser = await Run(request, command, id, Seeded);

        loser.Status.Should().BeTrue(loser.Message + " " + request.Errors);
        (loser.Data!.IsDuplicate, loser.Data.ResultCode, loser.Data.Item!.Name).Should().Be((true, "ERR-DUP", "Ca cua ben thang"));
        _rig.RequestCount().Should().Be(1);
    }

    [Theory]
    [InlineData("edit")]
    [InlineData("deactivate")]
    [InlineData("reactivate")]
    public async Task ErrStateThat_KhongCoDongNaoCuaBenThang_VanLaErrState_VaDuocLuu(string command)
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", active: command != "reactivate", updatedDate: Winner);

        var response = await Run(_rig.Request(ShiftDefinitionRig.Dept1), command, id, Seeded);

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.", "ERR-STATE"));
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["REQ-P|ERR-STATE|STALE"]);
    }

    [Theory]
    [InlineData("edit")]
    [InlineData("deactivate")]
    [InlineData("reactivate")]
    public async Task ErrStateDaLuuBoiLanGuiSongSong_GiuNguyenCauDaLuu_KhongDeBangCauMoi(string command)
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", active: command != "reactivate", updatedDate: Winner);
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () => InsertStored("ERR-STATE", """{"Message":"Cau da luu boi lan gui song song"}"""));

        var response = await Run(request, command, id, Seeded);

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, "Cau da luu boi lan gui song song", "ERR-STATE"), "đã có dòng ERR-STATE của lần gửi song song ⇒ trả ĐÚNG câu đã lưu");
        _rig.RequestCount().Should().Be(1);
    }
}
