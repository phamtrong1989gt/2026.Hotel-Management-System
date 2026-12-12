using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Shift;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Kiểm do module CHỦ dữ liệu cài và đăng ký vào GATE-05 (A-114 mục 2), chạy qua dịch vụ MOD-11 thật: NA-08 (MOD-10) luôn chặn khi còn ca của người khác (#47) và bỏ ca của chính người đóng; NA-03 / NA-04 (MOD-06);
/// NA-34 (MOD-08) niêm phong của D ghi vào dòng Close và lệch ⇒ Cảnh báo cao ở lần sau; đăng ký THẬT ở <c>AddPmsModule</c> có đủ kiểm của module chủ (bỏ một dòng ⇒ đỏ).
/// </summary>
public sealed class NightAuditOwnerChecksTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<List<App.Modules.PMS.Application.DTO.NightAuditIssueDTO>> IssuesAsync(int userId = NightAuditCloseRig.Owner)
        => (await _rig.Request(userId).Service.PreviewClose(new NightAuditIssueQuery { PageSize = 100 })).Data.Issues;

    [Fact]
    public async Task NA08_CaNguoiKhacConMo_LuonChan_KhongPhuThuocThamSo_CaCuaChinhMinhKhongVuong()
    {
        await _rig.Folio.Shift.OpenAsync(ShiftRig.Manager);
        await _rig.Folio.Shift.OpenAsync(NightAuditCloseRig.Owner);

        var issue = (await IssuesAsync()).Should().ContainSingle(x => x.IssueCode == "CA_CON_MO").Subject;

        issue.Level.Should().Be("BLOCK", "#47: còn ca đang mở thì luôn chặn Đóng ngày, không còn mức cảnh báo kéo qua ngày mới");
        issue.ActorUser.Should().Be(ShiftRig.Manager);
        issue.Message.Should().MatchRegex(@"^Còn ca đang mở của \S+ từ \d{2}/\d{2}/\d{4} \d{2}:\d{2}\. Hãy đóng ca đó trước khi đóng ngày\.$");

        _rig.Folio.Shift.SetSetting(1);   // có dòng tham số hay không cũng không đổi mức (CF-24 đã bỏ)
        (await IssuesAsync()).Single(x => x.IssueCode == "CA_CON_MO").Level.Should().Be("BLOCK");
    }

    [Fact]
    public async Task NA08_HienNgayHeThongCuaCa_ChoDuyetDongThiNoiRoDuyetHoacTuChoi()
    {
        var shiftId = await _rig.Folio.Shift.OpenAsync(ShiftRig.Manager);
        _rig.Base.Execute($"UPDATE \"Shift\" SET BusinessDate = '2026-11-20 00:00:00' WHERE Id = {shiftId}");

        var open = (await IssuesAsync()).Single(x => x.IssueCode == "CA_CON_MO");
        open.Message.Should().Contain("từ 20/11/2026 ", "giờ trong ngày giữ giờ thật, ngày lấy theo ngày hệ thống lúc mở ca (#43)");

        _rig.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");   // PendingClose
        var pending = (await IssuesAsync()).Single(x => x.IssueCode == "CA_CON_MO");
        pending.Level.Should().Be("BLOCK");
        pending.Message.Should().EndWith("đang chờ duyệt đóng. Hãy duyệt hoặc từ chối yêu cầu trước khi đóng ngày.");
        pending.FixLink.Should().Be($"/main/shift?closeRequestShiftId={shiftId}");
    }

    [Fact]
    public async Task NA03_KhachChuaDen_Chan_NA04_GiuPhongQuaHan_CanhBao()
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 1, CheckInTime = '2026-11-21 14:00:00' WHERE Id = {_rig.Folio.Room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 1, IsHold = 1, HoldUntil = '2026-11-21 18:00:00' WHERE Id = {_rig.Folio.Reservation}");

        var issues = await IssuesAsync();

        issues.Should().Contain(x => x.IssueCode == "KHACH_CHUA_DEN" && x.Level == "BLOCK" && x.Message.Contains("BK-1"));
        issues.Should().Contain(x => x.IssueCode == "GIU_PHONG_QUA_HAN" && x.Level == "WARN" && x.Message == "Đơn BK-1 quá hạn giữ phòng 21/11/2026 18:00");
    }

    [Fact]
    public async Task NA34_NiemPhongNgayD_GhiVaoDongClose_LechThiCanhBaoCao()
    {
        var tx = _rig.Folio.Shift.Transaction(0, -300_000m, isCash: true);
        // Dòng thu đúng như lệnh ghi thật (tiền trước thuế = tổng, không trỏ ca lạ) — NA-16 / NA-18 cũng soát dòng này.
        _rig.Base.Execute($"UPDATE \"Transaction\" SET DateSystem = '2026-11-21 00:00:00', Nature = 1, PaymentKind = 0, ShiftId = NULL, TotalFirstTax = '-300000.0' WHERE Id = {tx}");

        // Đơn đã đóng từ trước có giao dịch hôm nay ⇒ NA-20 Cảnh báo cần lý do.
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("seal-1", reasons: new() { ["NA-20"] = "Thu thêm cho đơn đã trả phòng" }));
        closed.Status.Should().BeTrue(closed.Message);
        _rig.Count("SELECT COUNT(*) FROM \"NightAuditLog\" WHERE SealTransactionCount = 1 AND CAST(SealPayment AS REAL) = -300000 AND CAST(SealCash AS REAL) = -300000 AND CAST(SealRevenue AS REAL) = 0").Should().Be(1);

        _rig.Base.Execute($"UPDATE \"Transaction\" SET Total = -1 WHERE Id = {tx}");   // sổ cái của ngày đã đóng bị sửa ngoài ứng dụng
        var issues = (await _rig.Request(now: new DateTime(2026, 11, 23, 2, 0, 0)).Service.PreviewClose(new NightAuditIssueQuery { PageSize = 100 })).Data.Issues;

        issues.Where(x => x.IssueCode == "NIEM_PHONG_LECH").Should().HaveCount(2).And.OnlyContain(x => x.Level == "HIGH");   // Thanh toán + Tiền mặt
    }

    [Fact]
    public void DangKyThat_PhuDuMoiCapBatBuocCuaNA32()
    {
        // Dựng từng kiểm đã đăng ký (hàm dựng chỉ gán trường) để đọc mô tả: thiếu MỘT cặp là Đóng ngày thật bị chặn ở NA-32.
        var covered = App.Modules.PMS.PmsModule.AddPmsModule(new Microsoft.Extensions.DependencyInjection.ServiceCollection())
            .Where(d => d.ServiceType == typeof(INightAuditCheck))
            .Select(d => d.ImplementationType!.GetConstructors().Single())
            .Select(ctor => ((INightAuditCheck)ctor.Invoke(new object?[ctor.GetParameters().Length])).Descriptor)
            .Select(x => (x.CheckCode, x.Module))
            .ToHashSet();

        NightAuditRules.RequiredClosePairs.Where(x => !covered.Contains(x)).Should().BeEmpty();
    }

    [Fact]
    public void DangKyThat_AddPmsModule_CoDuKiemCuaModuleChu()
    {
        var registered = App.Modules.PMS.PmsModule.AddPmsModule(new Microsoft.Extensions.DependencyInjection.ServiceCollection())
            .Where(d => d.ServiceType == typeof(INightAuditCheck)).Select(d => d.ImplementationType!.Name).ToList();

        registered.Should().Contain(new[] {   // review m8: «ít nhất các kiểm này» — chuỗi khác (Stock, Declaration, RoomPlan…) sẽ đăng ký thêm
            nameof(ReservationDueCheckoutNightAuditCheck), nameof(ReservationNotArrivedNightAuditCheck), nameof(ReservationHoldExpiredNightAuditCheck), nameof(ReservationNewDayReopenCheck),
            nameof(FolioRoomChargeNightAuditCheck), nameof(FolioClosedOrderBalanceNightAuditCheck), nameof(FolioSealNightAuditCheck), nameof(FolioNewDayReopenCheck), nameof(ShiftOpenNightAuditCheck),
            nameof(FolioDuplicateRoomChargeNightAuditCheck), nameof(FolioWrongAmountNightAuditCheck), nameof(FolioCancelPairNightAuditCheck), nameof(FolioCrossReferenceNightAuditCheck),
            nameof(FolioFinalRoomNightAuditCheck), nameof(FolioClosedOrderTransactionNightAuditCheck), nameof(FolioWrongDateNightAuditCheck), nameof(FolioRoomPriceMismatchNightAuditCheck),
            nameof(FolioPartnerDebtMismatchNightAuditCheck), nameof(FolioRoomDayBindingNightAuditCheck), nameof(ReservationRoomConflictNightAuditCheck), nameof(ReservationStatusMismatchNightAuditCheck) });

        // Mọi cặp (mã kiểm, module) bắt buộc của MOD-06 / MOD-08 đều có kiểm thật — rig dựng đúng tổ hợp đăng ký.
        var covered = _rig.Request(fullCoverage: false).Checks.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).ToHashSet();
        NightAuditRules.RequiredClosePairs.Where(x => (x.Module is "MOD-06" or "MOD-08") && !covered.Contains(x)).Should().BeEmpty();
    }
}
