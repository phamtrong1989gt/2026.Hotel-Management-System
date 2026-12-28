using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// KHOÁ LẠC QUAN + XÁC NHẬN + TRẠNG THÁI của lệnh ghi (R-10-09-13 / 16 / 10 / 11 / 14): <c>ExpectedUpdatedDate</c> lệch ⇒ <c>ERR-STATE</c> LƯU theo <c>RequestId</c> (kể cả khi người khác ghi GIỮA lúc nạp và lúc lưu); Ngừng dùng ca đã ngừng / Dùng lại ca đang dùng ⇒ <c>ERR-STATE</c>;
/// <c>ConfirmUsed</c> thiếu khi đổi Tên / Giờ của ca có <c>UsedCount</c> &gt; 0 ⇒ từ chối KHÔNG lưu; chỉ đổi Thứ tự không cần xác nhận; <c>UsedCount</c> chỉ đếm ca làm việc CÙNG khách sạn (kể cả ca đã đóng); Ngừng dùng KHÔNG đổi ca làm việc.
/// </summary>
public sealed class ShiftDefinitionLockAndConfirmTests : IDisposable
{
    private const string StaleMessage = "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.";

    private static readonly DateTime Seeded = new(2026, 1, 1);

    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static EditShiftDefinitionCommand Edit(int id, string requestId, string name = "Ca Sang", string start = "06:00", string end = "14:00", int order = 1, bool confirm = false, DateTime? expected = null)
        => new() { Id = id, Name = name, StartTime = start, EndTime = end, Order = order, ExpectedUpdatedDate = expected ?? Seeded, ConfirmUsed = confirm, RequestId = requestId };

    private static SetShiftDefinitionActiveCommand Set(int id, string requestId, DateTime? expected = null) => new() { Id = id, ExpectedUpdatedDate = expected ?? Seeded, RequestId = requestId };

    [Fact]
    public async Task Sua_MocLech_ErrState_KhongGhi_LuuTheoRequestId_GuiLaiDungCauCu_RequestIdMoiChayDuoc()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");

        var stale = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-S", "Ca Moi", expected: Seeded.AddDays(-1)));

        (stale.Status, stale.Message, stale.Data!.ResultCode).Should().Be((false, StaleMessage, "ERR-STATE"));
        _rig.Row(id).Should().StartWith("Ca Sang|", "không ghi gì");
        _rig.LogLines(id).Should().BeEmpty();
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal(["REQ-S|ERR-STATE|STALE"], "ERR-STATE được LƯU theo RequestId (R-10-09-15)");

        var again = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-S", "Ca Moi", expected: Seeded));
        (again.Status, again.Message, again.Data!.ResultCode).Should().Be((false, StaleMessage, "ERR-STATE"), "gửi lại cùng RequestId ⇒ đúng câu cũ dù mốc lần này đúng — giao diện phải sinh RequestId MỚI");
        _rig.RequestCount().Should().Be(1);

        var fresh = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-S2", "Ca Moi", expected: Seeded));
        fresh.Status.Should().BeTrue(fresh.Message + " — RequestId mới + mốc đúng chạy bình thường");
    }

    [Fact]
    public async Task Sua_MocLechMotTick_VanErrState()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");

        var stale = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-T", "Ca Moi", expected: Seeded.AddTicks(1)));

        (stale.Status, stale.Data!.ResultCode).Should().Be((false, "ERR-STATE"), "so ĐÚNG tick (datetime2 chính xác 100 ns)");
    }

    [Fact]
    public async Task Sua_NguoiKhacGhiGiuaLucNapVaLuu_ErrState_KhongDeBanGhiCuaNguoiKhac()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        // «Người khác» COMMIT đổi UpdatedDate (và tên) GIỮA bước nạp và bước ghi (NGOÀI giao dịch của bên đang thử) ⇒ UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng.
        // Không có concurrency token thì UPDATE theo Id vẫn khớp và ĐÈ lên thay đổi của người khác ⇒ test này bắt được việc bỏ token.
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () => _rig.Base.Execute($"UPDATE \"ShiftDefinition\" SET UpdatedDate = '2026-06-06 06:06:06', Name = 'Ca cua nguoi khac' WHERE Id = {id}"));

        var response = await request.Service.Edit(Edit(id, "REQ-R", "Ca Moi"));

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, StaleMessage, "ERR-STATE"), "mất cuộc đua ⇒ ERR-STATE, không phải lỗi hệ thống" + request.Errors);
        _rig.Row(id).Should().StartWith("Ca cua nguoi khac|", "không đè lên thay đổi của người khác");
        _rig.UpdatedText(id).Should().Be("2026-06-06 06:06:06");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-R|ERR-STATE"], "ERR-STATE lưu theo RequestId");
        _rig.LogLines(id).Should().BeEmpty("giao dịch huỷ không để lại nhật ký");
    }

    [Fact]
    public async Task NgungDung_NguoiKhacGhiGiuaLucNapVaLuu_ErrState_KhongDeBanGhiCuaNguoiKhac()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () => _rig.TouchUpdated(id, "2026-06-06 06:06:06"));

        var response = await request.Service.DeactivateShiftDefinition(Set(id, "REQ-R2"));

        (response.Status, response.Data!.ResultCode).Should().Be((false, "ERR-STATE"), request.Errors);
        _rig.Row(id).Should().Be("Ca Sang|06:00:00|14:00:00|1|1|1", "cờ IsActive không bị đổi");
    }

    [Fact]
    public async Task Them_HaiCaCungTenDongThoi_ChiMucDuyNhatBat_NameDuplicate_KhongLuuRequestId()
    {
        // Giữa bước «kiểm trùng Tên» và bước GHI, request khác commit ca cùng tên: UX_ShiftDefinition_HotelId_Name là chốt cuối (R-10-09-5) ⇒ cùng NAME_DUPLICATE, không phải lỗi hệ thống.
        var request = _rig.Request(ShiftDefinitionRig.Dept1, beforeTransaction: () => _rig.SeedDefinition(1, "Ca Sang"));

        var response = await request.Service.CreateShiftDefinition(new CreateShiftDefinitionCommand { Name = "Ca Sang", StartTime = "06:00", EndTime = "14:00", RequestId = "REQ-N" });

        (response.Status, response.Message, response.Field).Should().Be((false, "Đã có ca tên Ca Sang ở khách sạn này.", "Name"), request.Errors);
        _rig.DefinitionCount().Should().Be(1, "chỉ còn ca của request thắng");
        _rig.RequestCount().Should().Be(0, "NAME_DUPLICATE KHÔNG lưu theo RequestId");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "giao dịch huỷ không để lại nhật ký");
    }

    [Fact]
    public async Task NgungDungVaDungLai_MocLech_ErrState()
    {
        var active = _rig.SeedDefinition(1, "A");
        var inactive = _rig.SeedDefinition(1, "B", active: false);

        var off = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(Set(active, "REQ-1", Seeded.AddSeconds(5)));
        var on = await _rig.Request(ShiftDefinitionRig.Dept1).Service.ReactivateShiftDefinition(Set(inactive, "REQ-2", Seeded.AddSeconds(5)));

        (off.Status, off.Message, off.Data!.ResultCode).Should().Be((false, StaleMessage, "ERR-STATE"));
        (on.Status, on.Message, on.Data!.ResultCode).Should().Be((false, StaleMessage, "ERR-STATE"));
        (_rig.Row(active), _rig.Row(inactive)).Should().Be(("A|06:00:00|14:00:00|1|1|1", "B|06:00:00|14:00:00|0|1|1"), "không đổi cờ");
    }

    [Fact]
    public async Task NgungDung_DoiIsActive_NhatKyMotDong_UpdatedDoi_KhongDoiCaLamViec()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        var shift = _rig.SeedShift(1, id, status: 1);   // ca làm việc ĐÃ ĐÓNG ⇒ ngừng ngay, không hỏi

        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var response = await request.Service.DeactivateShiftDefinition(Set(id, "REQ-OFF"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        (response.Data!.Item!.IsActive, response.Data.Item.UsedCount).Should().Be((false, 1));
        _rig.Row(id).Should().Be("Ca Sang|06:00:00|14:00:00|0|1|1", "chỉ đổi IsActive");
        _rig.LogLines(id).Should().Equal(["Trạng thái: Đang dùng → Ngừng dùng"]);
        response.Data.Item.UpdatedDate.Should().BeAfter(Seeded);
        _rig.Base.Rows($"SELECT UpdatedUser FROM \"ShiftDefinition\" WHERE Id = {id}").Should().Equal([$"{ShiftDefinitionRig.ActorId}"]);
        _rig.Base.Rows($"SELECT ShiftDefinitionId FROM \"Shift\" WHERE Id = {shift}").Should().Equal([$"{id}"], "ca làm việc đã chọn ca này giữ nguyên ShiftDefinitionId (R-10-09-11 / 14)");
    }

    [Theory]
    [InlineData(0)]   // Đang mở
    [InlineData(2)]   // Chờ duyệt đóng
    public async Task NgungDung_ConCaChuaDong_PhaiXacNhan_KhongLuuTheoRequestId_GuiLaiCungMaChayDuoc(int openStatus)
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        _rig.SeedShift(1, id, openStatus);
        _rig.SeedShift(1, id, openStatus);
        _rig.SeedShift(1, id, status: 1);

        var blocked = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(Set(id, "REQ-OFF"));

        (blocked.Status, blocked.Field, blocked.Message).Should().Be((false, "ConfirmUsed", "Ca này đang được 2 ca làm việc chưa đóng dùng, hãy xác nhận lại."));
        (blocked.Data!.ResultCode, blocked.Data.OpenShiftCount, blocked.Data.Item!.UsedCount).Should().Be(("USED_CONFIRM_REQUIRED", 2, 3));
        _rig.Row(id).Should().Be("Ca Sang|06:00:00|14:00:00|1|1|1", "chưa xác nhận thì không ghi");
        _rig.LogLines(id).Should().BeEmpty();
        _rig.RequestCount().Should().Be(0, "từ chối vì thiếu xác nhận không được gắn vào mã yêu cầu — nếu gắn, lần gửi lại sẽ nhận câu cũ");

        var command = Set(id, "REQ-OFF");
        command.ConfirmUsed = true;
        var done = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(command);

        (done.Status, done.Data!.Item!.IsActive, done.Data.OpenShiftCount).Should().Be((true, false, 0));
        _rig.LogLines(id).Should().Equal(["Trạng thái: Đang dùng → Ngừng dùng"]);
    }

    [Fact]
    public async Task DungLai_ConCaChuaDong_KhongHoi()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", active: false);
        _rig.SeedShift(1, id);

        (await _rig.Request(ShiftDefinitionRig.Dept1).Service.ReactivateShiftDefinition(Set(id, "REQ-ON"))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task DungLai_BatLaiIsActive_NhatKyMotDong()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", active: false);

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.ReactivateShiftDefinition(Set(id, "REQ-ON"));

        response.Status.Should().BeTrue(response.Message);
        _rig.Row(id).Should().Be("Ca Sang|06:00:00|14:00:00|1|1|1");
        _rig.LogLines(id).Should().Equal(["Trạng thái: Ngừng dùng → Đang dùng"]);
    }

    [Fact]
    public async Task NgungDungCaDaNgung_VaDungLaiCaDangDung_ErrState_LuuTheoRequestId_KhongGhi()
    {
        var active = _rig.SeedDefinition(1, "A");
        var inactive = _rig.SeedDefinition(1, "B", active: false);

        var off = await _rig.Request(ShiftDefinitionRig.Dept1).Service.DeactivateShiftDefinition(Set(inactive, "REQ-1"));
        var on = await _rig.Request(ShiftDefinitionRig.Dept1).Service.ReactivateShiftDefinition(Set(active, "REQ-2"));

        (off.Status, off.Message, off.Data!.ResultCode).Should().Be((false, "Ca này đã ngừng dùng.", "ERR-STATE"));
        (on.Status, on.Message, on.Data!.ResultCode).Should().Be((false, "Ca này đang dùng.", "ERR-STATE"));
        _rig.Base.Rows("SELECT RequestId, ResultCode, ReasonCode FROM \"CommandRequest\" ORDER BY RequestId")
            .Should().Equal(["REQ-1|ERR-STATE|ALREADY_INACTIVE", "REQ-2|ERR-STATE|ALREADY_ACTIVE"], "ERR-STATE lưu theo RequestId (R-10-09-15)");
        _rig.UpdatedText(active).Should().Be("2026-01-01 00:00:00");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    [Fact]
    public async Task ConfirmUsed_ThieuKhiDoiTenHoacGioCuaCaDaDung_TuChoi_KhongGhi_KhongLuuRequestId_ConfirmThiChay()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        _rig.SeedShift(1, id);
        _rig.SeedShift(1, id);

        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var blocked = await request.Service.Edit(Edit(id, "REQ-C", "Ca Moi"));

        (blocked.Status, blocked.Message, blocked.Field).Should().Be((false, "Ca đã được dùng, hãy xác nhận lại.", "ConfirmUsed"));
        (blocked.Data!.ResultCode, blocked.Data.Item!.UsedCount).Should().Be(("USED_CONFIRM_REQUIRED", 2), "trả UsedCount MỚI NHẤT để giao diện hiện hộp xác nhận");
        _rig.Row(id).Should().StartWith("Ca Sang|", "không ghi");
        _rig.RequestCount().Should().Be(0, "thiếu xác nhận KHÔNG lưu theo RequestId (R-10-09-15)");
        _rig.LogLines(id).Should().BeEmpty();

        var hours = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-C", start: "07:00"));
        hours.Data!.ResultCode.Should().Be("USED_CONFIRM_REQUIRED", "đổi giờ cũng cần xác nhận");
        var endOnly = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-C", end: "15:00"));
        endOnly.Data!.ResultCode.Should().Be("USED_CONFIRM_REQUIRED");

        var confirmed = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-C", "Ca Moi", confirm: true));
        confirmed.Status.Should().BeTrue(confirmed.Message + " — gửi lại CÙNG RequestId kèm ConfirmUsed vẫn chạy (lần trước không lưu)");
        (confirmed.Data!.IsDuplicate, confirmed.Data.Item!.UsedCount).Should().Be((false, 2));
        _rig.Row(id).Should().StartWith("Ca Moi|");
    }

    [Fact]
    public async Task ConfirmUsed_ChiDoiThuTu_KhongCanXacNhan_DuCaDaDung()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", order: 1);
        _rig.SeedShift(1, id);

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-O", order: 9));

        response.Status.Should().BeTrue(response.Message);
        _rig.Row(id).Should().EndWith("|9|1");
    }

    [Fact]
    public async Task ConfirmUsed_CaChuaDung_KhongCan_CaDungOKhachSanKhacKhongTinh_CaDaDongVanTinh()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        _rig.SeedShift(2, id);   // ca làm việc của KHÁCH SẠN KHÁC trỏ cùng Id: không tính vào UsedCount của khách sạn 1
        _rig.SeedShift(1, null);   // mở ca không chọn ca: không tính

        var unused = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-1", "Ca Moi"));
        unused.Status.Should().BeTrue(unused.Message + " — UsedCount = 0 ⇒ không cần ConfirmUsed");
        unused.Data!.Item!.UsedCount.Should().Be(0);

        var expected = unused.Data.Item.UpdatedDate;
        _rig.SeedShift(1, id);   // ca làm việc đã ĐÓNG vẫn tính (R-10-09-12): bảng nhận mọi trạng thái
        var used = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-2", "Ca Moi 2", expected: expected));
        used.Data!.ResultCode.Should().Be("USED_CONFIRM_REQUIRED");
    }

    [Fact]
    public async Task UsedCount_CotTinhRa_TheoTungCa_ChiKhachSanCuaVaiTro()
    {
        var a = _rig.SeedDefinition(1, "A", order: 1);
        var b = _rig.SeedDefinition(1, "B", order: 2);
        _rig.SeedDefinition(2, "C", order: 3);
        _rig.SeedShift(1, a);
        _rig.SeedShift(1, a);
        _rig.SeedShift(2, a);   // khách sạn khác — không tính
        _rig.SeedShift(1, null);

        var list = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new());

        list.Data!.Select(x => (x.Name, x.UsedCount)).Should().Equal(("A", 2), ("B", 0));
        (await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetById(b)).Data!.UsedCount.Should().Be(0);
        (await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetById(a)).Data!.UsedCount.Should().Be(2);
    }
}
