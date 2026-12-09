using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// NA-35 «KHOA_PHONG_QUA_HAN» (F-05-02 R-05-02-34…38): chỉ OutOfOrder chưa đóng có ngày cuối dự kiến &lt; D của phòng thuộc tập hiển thị; OutOfService không bao giờ vướng; PlannedEndDate = D chưa quá hạn;
/// mức Cảnh báo (không chặn); khoá của khách sạn khác không đọc; ngữ cảnh khác khách sạn ⇒ từ chối.
/// </summary>
public sealed class RoomPlanNightAuditTests : IDisposable
{
    private readonly RoomPlanRig _rig = new();
    private ReservationRig R => _rig.Booking;
    private static DateTime D => RoomPlanRig.Today;

    private static NightAuditCheckContext Context(int hotelId = 1) => new() { HotelId = hotelId, Gate = NightAuditGate.Close, BusinessDate = D, Now = D.AddHours(23) };

    [Fact]
    public async Task KhongCoKhoaQuaHan_Dat_MotDongKetQua()
    {
        _rig.SeedBlock(R.Room101, start: D.AddDays(-3), plannedEnd: D);                 // ngày cuối = D ⇒ CHƯA quá hạn
        _rig.SeedBlock(R.Room102, start: D.AddDays(-30), plannedEnd: D.AddDays(-3), type: 1);   // OutOfService (kể cả có ngày cuối đã qua) ⇒ không bao giờ vướng
        var (_, _, probe) = _rig.Request();
        var result = await probe.Check.RunAsync(Context(), CancellationToken.None);
        result.Total.Should().Be(0);
        probe.Check.Descriptor.Should().Be(new NightAuditCheckDescriptor("NA-35", "MOD-05", NightAuditGate.Close), "khớp cặp bắt buộc của GATE-05 (NightAuditRules.RequiredClosePairs)");
    }

    [Fact]
    public async Task KhoaQuaHan_CanhBao_KemNguoiTaoVaDuongSua_KhongDocKhachSanKhac()
    {
        var block = _rig.SeedBlock(R.Room101, start: D.AddDays(-5), plannedEnd: D.AddDays(-2), createdUser: 42);
        _rig.SeedBlock(R.Room102, start: D.AddDays(-5), plannedEnd: D.AddDays(-1), actualEnd: D.AddDays(-1));   // đã đóng ⇒ không vướng
        _rig.SeedBlock(R.OtherRoom, start: D.AddDays(-5), plannedEnd: D.AddDays(-2), hotelId: 2);               // khách sạn 2
        var (_, _, probe) = _rig.Request();

        var result = await probe.Check.RunAsync(Context(), CancellationToken.None);
        result.Total.Should().Be(1);
        result.CountOf(NightAuditIssueLevel.Warning).Should().Be(1, "mức Cảnh báo — KHÔNG chặn đóng ngày (R-05-02-34)");
        var issue = result.Issues.Should().ContainSingle().Subject;
        issue.IssueCode.Should().Be(RoomPlanBlockOverdueNightAuditCheck.IssueCode);
        issue.ActorUser.Should().Be(42, "ActorUser = CreatedUser của khoá (R-05-02-36)");
        issue.FixLink.Should().Be("/main/room-plan?filter=outOfOrder", "R-05-02-37: Bảng phòng chỉ bật ô Hỏng");
        block.Should().BeGreaterThan(0);
        issue.Message.Should().Contain("Phòng 101").And.Contain("quá 2 ngày");
    }

    [Fact]
    public async Task QuaHaiTramKhoa_CatDongChiTiet_GiuTongThat()
    {
        const int count = NightAuditCheckResult.MaxDetailRows + 5;
        for (var i = 0; i < count; i++)   // mỗi phòng tối đa một khoá cùng loại (UNIQUE RoomId + Type) ⇒ gieo 205 phòng
            _rig.SeedBlock(R.Base.SeedRoom(1, R.Zone, R.Floor, R.Type, $"9{i:D3}"), start: D.AddDays(-10), plannedEnd: D.AddDays(-1));
        var (_, _, probe) = _rig.Request();
        var result = await probe.Check.RunAsync(Context(), CancellationToken.None);
        result.Issues.Should().HaveCount(NightAuditCheckResult.MaxDetailRows, "R-11-02-8: tối đa 200 dòng chi tiết mỗi kiểm");
        result.Total.Should().Be(count, "tổng giữ đúng số khoá quá hạn thật");
        result.Issues.Should().OnlyContain(x => x.FixLink == RoomPlanBlockOverdueNightAuditCheck.FixLink);
    }

    [Fact]
    public async Task PhongNgungSuDung_KhongVuong()
    {
        _rig.SeedBlock(R.Room101, start: D.AddDays(-5), plannedEnd: D.AddDays(-2));
        R.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {R.Room101}");
        var (_, _, probe) = _rig.Request();
        (await probe.Check.RunAsync(Context(), CancellationToken.None)).Total.Should().Be(0, "chỉ phòng thuộc tập hiển thị (R-05-02-35)");
    }

    [Fact]
    public async Task NguCanhKhacKhachSan_TuChoi()
    {
        var (_, _, probe) = _rig.Request();
        var run = () => probe.Check.RunAsync(Context(hotelId: 2), CancellationToken.None);
        await run.Should().ThrowAsync<HotelAccessDeniedException>("R-05-02-38: ngữ cảnh khác khách sạn đang làm việc bị từ chối");
    }

    public void Dispose() => _rig.Dispose();
}
